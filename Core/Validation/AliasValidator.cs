using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class AliasValidator
	{
		public static void Validate(ValidationContext context)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			ValidateUniqueness(context, CollectAll(context, true));
		}

		public static void ValidateGivenAliases(ValidationContext context, Func<RegistryModel, ulong, bool> isGiven,
			Func<RegistryModel, ulong, bool> isNewConstant, Func<RegistryModel, bool> isReadOnly)
		{
			if (context == null)
			{
				throw new ArgumentNullException(nameof(context));
			}

			if (isGiven == null)
			{
				throw new ArgumentNullException(nameof(isGiven));
			}

			if (isNewConstant == null)
			{
				throw new ArgumentNullException(nameof(isNewConstant));
			}

			if (isReadOnly == null)
			{
				throw new ArgumentNullException(nameof(isReadOnly));
			}

			List<AliasOccurrence> occurrences = CollectAll(context, false);
			Dictionary<ulong, Dictionary<string, List<AliasOccurrence>>> groups = Group(occurrences);
			foreach (AliasOccurrence subject in occurrences)
			{
				if (subject.Kind != AliasKind.Live)
				{
					continue;
				}

				bool isGivenAlias = isGiven(subject.Registry, subject.OwnerID);
				bool isNew = isNewConstant(subject.Registry, subject.OwnerID);
				if (!isGivenAlias && !isNew)
				{
					continue;
				}

				foreach (AliasOccurrence other in groups[subject.CategoryID][subject.Alias])
				{
					if (other.Kind == AliasKind.Live || other.OwnerID == subject.OwnerID
						|| context.AreCopies(subject.Registry, other.Registry))
					{
						continue;
					}

					if (isGivenAlias && AliasScope.IsInheritedOldName(subject.Scope, other.Scope))
					{
						ReportReserved(context, subject, other);
					}
					else if (isNew && IsUnwrittenShield(subject, other, isReadOnly))
					{
						ReportUnwrittenShield(context, subject, other);
					}
				}
			}
		}

		private static List<AliasOccurrence> CollectAll(ValidationContext context, bool isValidatingNames)
		{
			var occurrences = new List<AliasOccurrence>();
			foreach (RegistryModel registry in context.Registries)
			{
				Dictionary<ulong, AliasScope> scopes = AliasScope.BuildAll(context, registry);
				Collect(isValidatingNames ? context : null, registry, scopes, occurrences);
			}

			return occurrences;
		}

		private static void Collect(ValidationContext context, RegistryModel registry,
			Dictionary<ulong, AliasScope> scopes, List<AliasOccurrence> occurrences)
		{
			foreach (CategoryModel category in registry.Categories)
			{
				AliasScope scope = scopes[category.ID];
				if (context != null)
				{
					ValidateShieldNames(context, registry, category, scope);
				}

				foreach (EntryModel entry in category.Entries)
				{
					AddMember(context, occurrences, AliasKind.Live, entry.Alias, registry, category.ID, entry.ID,
						scope);
					foreach (string obsoleteAlias in entry.ObsoleteAliases)
					{
						AddMember(context, occurrences, AliasKind.Obsolete, obsoleteAlias, registry, category.ID,
							entry.ID, scope);
					}
				}
			}

			foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
			{
				if (tombstone.Alias.Length == 0)
				{
					continue;
				}

				AliasScope scope = FindScope(scopes, tombstone.CategoryID);
				if (tombstone.HasObsoleteConstant)
				{
					AddMember(context, occurrences, AliasKind.Deleted, tombstone.Alias, registry, tombstone.CategoryID,
						tombstone.ID, scope);
				}
				else if (tombstone.IsAliasReserved)
				{
					AddReservation(occurrences, tombstone.Alias, registry, tombstone.CategoryID, tombstone.ID, scope,
						true);
				}
			}

			foreach (ReservedAliasModel reserved in registry.ReservedAliases)
			{
				AliasScope scope = FindScope(scopes, reserved.CategoryID);
				AddReservation(occurrences, reserved.Alias, registry, reserved.CategoryID, reserved.EntryID, scope,
					scope.IsDeletedOwner(registry, reserved.EntryID));
			}
		}

		private static AliasScope FindScope(Dictionary<ulong, AliasScope> scopes, ulong categoryID)
		{
			return scopes.TryGetValue(categoryID, out AliasScope scope) ? scope : AliasScope.None;
		}

		private static void AddMember(ValidationContext context, List<AliasOccurrence> occurrences, AliasKind kind,
			string alias, RegistryModel registry, ulong categoryID, ulong ownerID, AliasScope scope)
		{
			if (context != null)
			{
				ValidateMemberName(context, alias, registry, categoryID, ownerID, scope);
			}

			if (alias.Length > 0)
			{
				occurrences.Add(new AliasOccurrence(kind, alias, registry, categoryID, ownerID, scope,
					kind == AliasKind.Deleted));
			}
		}

		private static void AddReservation(List<AliasOccurrence> occurrences, string alias, RegistryModel registry,
			ulong categoryID, ulong ownerID, AliasScope scope, bool isOwnerDeleted)
		{
			if (alias.Length > 0)
			{
				occurrences.Add(new AliasOccurrence(AliasKind.Reservation, alias, registry, categoryID, ownerID,
					scope, isOwnerDeleted));
			}
		}

		private static void ValidateMemberName(ValidationContext context, string alias, RegistryModel registry,
			ulong categoryID, ulong ownerID, AliasScope scope)
		{
			NameRuleViolation violation = NameRules.CheckMemberName(alias, scope.ClassNames);
			if (violation != null)
			{
				context.Report(DiagnosticSeverity.Error, violation.Code, registry, categoryID, ownerID, "{0}",
					violation.Message);
			}
		}

		private static void ValidateShieldNames(ValidationContext context, RegistryModel registry,
			CategoryModel category, AliasScope scope)
		{
			foreach (KeyValuePair<ulong, string> shield in InheritedNameShields.For(context, registry, category).Names)
			{
				if (scope.ClassNames.Contains(shield.Value))
				{
					var format = "Constant '{0}', generated so that old code {1}.{0} keeps ID {2}, equals the name "
						+ "of a class it is generated into.";
					context.Report(DiagnosticSeverity.Error, DiagnosticCode.MemberNameEqualsClassName, registry,
						category.ID, shield.Key, format, shield.Value, category.ClassName, shield.Key);
				}
			}
		}

		private static void ValidateUniqueness(ValidationContext context, List<AliasOccurrence> occurrences)
		{
			Dictionary<ulong, Dictionary<string, List<AliasOccurrence>>> groups = Group(occurrences);
			foreach (AliasOccurrence subject in occurrences)
			{
				if (subject.Kind == AliasKind.Reservation)
				{
					continue;
				}

				foreach (AliasOccurrence other in groups[subject.CategoryID][subject.Alias])
				{
					if (other != subject && !context.AreCopies(subject.Registry, other.Registry))
					{
						ReportConflict(context, subject, other);
					}
				}
			}
		}

		private static Dictionary<ulong, Dictionary<string, List<AliasOccurrence>>> Group(
			List<AliasOccurrence> occurrences)
		{
			var groups = new Dictionary<ulong, Dictionary<string, List<AliasOccurrence>>>();
			foreach (AliasOccurrence occurrence in occurrences)
			{
				AddToGroup(groups, occurrence);
			}

			return groups;
		}

		private static void AddToGroup(Dictionary<ulong, Dictionary<string, List<AliasOccurrence>>> groups,
			AliasOccurrence occurrence)
		{
			if (!groups.TryGetValue(occurrence.CategoryID, out Dictionary<string, List<AliasOccurrence>> byAlias))
			{
				byAlias = new(StringComparer.OrdinalIgnoreCase);
				groups.Add(occurrence.CategoryID, byAlias);
			}

			if (!byAlias.TryGetValue(occurrence.Alias, out List<AliasOccurrence> sameAlias))
			{
				sameAlias = new();
				byAlias.Add(occurrence.Alias, sameAlias);
			}

			sameAlias.Add(occurrence);
		}

		private static void ReportConflict(ValidationContext context, AliasOccurrence subject, AliasOccurrence other)
		{
			if (subject.OwnerID == other.OwnerID)
			{
				if (other.Kind != AliasKind.Reservation
					&& string.Equals(subject.Alias, other.Alias, StringComparison.Ordinal))
				{
					ReportDuplicate(context, subject, other);
				}

				return;
			}

			bool isSameClass = subject.ClassName.Length > 0
				&& string.Equals(subject.ClassName, other.ClassName, StringComparison.Ordinal);
			if (subject.Kind == AliasKind.Live)
			{
				if (other.Kind == AliasKind.Live)
				{
					ReportLiveConflict(context, subject, other, isSameClass);
				}
				else if (AliasScope.IsStateError(subject.Scope, other.Scope, other.Kind == AliasKind.Reservation,
					other.IsOwnerDeleted))
				{
					ReportReserved(context, subject, other);
				}
				else
				{
					ReportOldNameAcrossClasses(context, subject, other);
				}

				return;
			}

			if (other.Kind == AliasKind.Live)
			{
				return;
			}

			if (!isSameClass)
			{
				ReportAcrossClasses(context, subject, other);
			}
			else if (other.Kind == AliasKind.Reservation)
			{
				ReportReserved(context, subject, other);
			}
			else
			{
				ReportDuplicate(context, subject, other);
			}
		}

		private static void ReportLiveConflict(ValidationContext context, AliasOccurrence subject,
			AliasOccurrence other, bool isSameClass)
		{
			if (isSameClass)
			{
				ReportDuplicate(context, subject, other);
			}
			else
			{
				ReportAcrossClasses(context, subject, other);
			}
		}

		private static void ReportDuplicate(ValidationContext context, AliasOccurrence subject, AliasOccurrence other)
		{
			var format = "Alias '{0}' conflicts with '{1}' of ID {2} in the same class. Aliases must be unique in a "
				+ "category, ignoring case.";
			context.Report(DiagnosticSeverity.Error, DiagnosticCode.DuplicateAlias, subject.Registry,
				subject.CategoryID, subject.OwnerID, format, subject.Alias, other.Alias, other.OwnerID);
		}

		private static void ReportAcrossClasses(ValidationContext context, AliasOccurrence subject,
			AliasOccurrence other)
		{
			var format = "Alias '{0}' in class {1} conflicts with '{2}' of ID {3} in class {4}. Each constant stays "
				+ "reachable through its own class.";
			context.Report(DiagnosticSeverity.Warning, DiagnosticCode.AliasConflictAcrossClasses, subject.Registry,
				subject.CategoryID, subject.OwnerID, format, subject.Alias, subject.ClassName, other.Alias,
				other.OwnerID, other.ClassName);
		}

		private static void ReportOldNameAcrossClasses(ValidationContext context, AliasOccurrence subject,
			AliasOccurrence other)
		{
			var format = "Alias '{0}' in class {1} matches the old name '{2}' of ID {3} in class {4}. Old code that "
				+ "names class {4} is not redirected to this entry.";
			context.Report(DiagnosticSeverity.Warning, DiagnosticCode.AliasConflictAcrossClasses, subject.Registry,
				subject.CategoryID, subject.OwnerID, format, subject.Alias, subject.ClassName, other.Alias,
				other.OwnerID, other.ClassName);
		}

		private static bool IsUnwrittenShield(AliasOccurrence subject, AliasOccurrence other,
			Func<RegistryModel, bool> isReadOnly)
		{
			return other.Kind == AliasKind.Reservation && other.IsOwnerDeleted
				&& string.Equals(subject.Alias, other.Alias, StringComparison.Ordinal)
				&& AliasScope.IsDerivedFrom(other.Scope, subject.Scope)
				&& other.Registry.Settings.IsCodeGenerationEnabled && isReadOnly(other.Registry);
		}

		private static void ReportUnwrittenShield(ValidationContext context, AliasOccurrence subject,
			AliasOccurrence other)
		{
			var format = "Alias '{0}' is reserved by deleted entry {1} of class {2} in a read-only registry. Its "
				+ "generated code cannot get the constant that keeps old code {2}.{0} on ID {1}, so that code would "
				+ "silently refer to this entry.";
			context.Report(DiagnosticSeverity.Error, DiagnosticCode.ReservedAlias, subject.Registry, subject.CategoryID,
				subject.OwnerID, format, subject.Alias, other.OwnerID, other.ClassName);
		}

		private static void ReportReserved(ValidationContext context, AliasOccurrence subject, AliasOccurrence other)
		{
			var format = "Alias '{0}' is reserved in this category by ID {1}, so old code cannot silently point at "
				+ "another entry.";
			context.Report(DiagnosticSeverity.Error, DiagnosticCode.ReservedAlias, subject.Registry, subject.CategoryID,
				subject.OwnerID, format, subject.Alias, other.OwnerID);
		}

		private enum AliasKind
		{
			Live,
			Obsolete,
			Deleted,
			Reservation
		}

		private sealed class AliasOccurrence
		{
			public AliasKind Kind { get; }
			public string Alias { get; }
			public RegistryModel Registry { get; }
			public ulong CategoryID { get; }
			public ulong OwnerID { get; }
			public AliasScope Scope { get; }
			public bool IsOwnerDeleted { get; }
			public string ClassName => Scope.ClassName;

			public AliasOccurrence(AliasKind kind, string alias, RegistryModel registry, ulong categoryID,
				ulong ownerID, AliasScope scope, bool isOwnerDeleted)
			{
				Kind = kind;
				Alias = alias;
				Registry = registry;
				CategoryID = categoryID;
				OwnerID = ownerID;
				Scope = scope;
				IsOwnerDeleted = isOwnerDeleted;
			}
		}
	}
}
