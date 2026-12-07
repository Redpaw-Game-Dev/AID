using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class ClassNameValidator
	{
		public static void Validate(ValidationContext context)
		{
			List<ClassNameOccurrence> occurrences = Collect(context);
			var groups = new Dictionary<string, Dictionary<string, List<ClassNameOccurrence>>>(StringComparer.Ordinal);
			foreach (ClassNameOccurrence occurrence in occurrences)
			{
				AddToGroup(groups, occurrence);
			}

			foreach (ClassNameOccurrence subject in occurrences)
			{
				if (subject.Kind == ClassNameKind.Reservation)
				{
					continue;
				}

				foreach (ClassNameOccurrence other in groups[subject.Namespace][subject.Name])
				{
					if (other != subject && !context.AreCopies(subject.Registry, other.Registry))
					{
						ReportConflict(context, subject, other);
					}
				}
			}
		}

		private static List<ClassNameOccurrence> Collect(ValidationContext context)
		{
			var occurrences = new List<ClassNameOccurrence>();
			foreach (RegistryModel registry in context.Registries)
			{
				foreach (CategoryModel category in registry.Categories)
				{
					if (!context.IsPartialExtension(category))
					{
						ClassNameKind kind = category.IsExtension && category.IsDeleted
							? ClassNameKind.Obsolete
							: ClassNameKind.Live;
						Add(occurrences, kind, category.ClassName, category.Namespace, registry, category.ID);
					}

					foreach (ObsoleteClassModel obsoleteClass in category.ObsoleteClasses)
					{
						Add(occurrences, ClassNameKind.Obsolete, obsoleteClass.ClassName, obsoleteClass.Namespace,
							registry, category.ID);
					}
				}

				foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
				{
					if (tombstone.HasObsoleteClass)
					{
						Add(occurrences, ClassNameKind.Obsolete, tombstone.ClassName, tombstone.Namespace, registry,
							tombstone.ID);
					}
					else if (tombstone.IsClassNameReserved)
					{
						Add(occurrences, ClassNameKind.Reservation, tombstone.ClassName, tombstone.Namespace, registry,
							tombstone.ID);
					}
				}

				foreach (ReservedClassNameModel reserved in registry.ReservedClassNames)
				{
					Add(occurrences, ClassNameKind.Reservation, reserved.ClassName, reserved.Namespace, registry,
						reserved.CategoryID);
				}
			}

			return occurrences;
		}

		private static void Add(List<ClassNameOccurrence> occurrences, ClassNameKind kind, string name,
			string namespaceName, RegistryModel registry, ulong categoryID)
		{
			if (name.Length > 0)
			{
				occurrences.Add(new ClassNameOccurrence(kind, name, namespaceName, registry, categoryID));
			}
		}

		private static void AddToGroup(Dictionary<string, Dictionary<string, List<ClassNameOccurrence>>> groups,
			ClassNameOccurrence occurrence)
		{
			if (!groups.TryGetValue(occurrence.Namespace, out Dictionary<string, List<ClassNameOccurrence>> byName))
			{
				byName = new(StringComparer.OrdinalIgnoreCase);
				groups.Add(occurrence.Namespace, byName);
			}

			if (!byName.TryGetValue(occurrence.Name, out List<ClassNameOccurrence> sameName))
			{
				sameName = new();
				byName.Add(occurrence.Name, sameName);
			}

			sameName.Add(occurrence);
		}

		private static void ReportConflict(ValidationContext context, ClassNameOccurrence subject,
			ClassNameOccurrence other)
		{
			bool isSameOwner = subject.Registry == other.Registry && subject.CategoryID == other.CategoryID;
			if (other.Kind == ClassNameKind.Reservation)
			{
				if (!isSameOwner)
				{
					ReportReserved(context, subject, other);
				}

				return;
			}

			if (isSameOwner)
			{
				ReportDuplicate(context, subject, other);
				return;
			}

			if (subject.Kind == ClassNameKind.Live)
			{
				if (other.Kind == ClassNameKind.Live)
				{
					ReportDuplicate(context, subject, other);
				}
				else
				{
					ReportReserved(context, subject, other);
				}

				return;
			}

			if (other.Kind == ClassNameKind.Obsolete)
			{
				ReportDuplicate(context, subject, other);
			}
		}

		private static void ReportDuplicate(ValidationContext context, ClassNameOccurrence subject,
			ClassNameOccurrence other)
		{
			var format = "Class name '{0}' in namespace '{1}' conflicts with '{2}' of category {3}. Class names must "
				+ "be unique in a namespace, ignoring case.";
			context.Report(DiagnosticSeverity.Error, DiagnosticCode.DuplicateClassName, subject.Registry,
				subject.CategoryID, 0, format, subject.Name, subject.Namespace, other.Name, other.CategoryID);
		}

		private static void ReportReserved(ValidationContext context, ClassNameOccurrence subject,
			ClassNameOccurrence other)
		{
			var format = "Class name '{0}' in namespace '{1}' is reserved by category {2}.";
			context.Report(DiagnosticSeverity.Error, DiagnosticCode.ReservedClassName, subject.Registry,
				subject.CategoryID, 0, format, subject.Name, subject.Namespace, other.CategoryID);
		}

		private enum ClassNameKind
		{
			Live,
			Obsolete,
			Reservation
		}

		private sealed class ClassNameOccurrence
		{
			public ClassNameKind Kind { get; }
			public string Name { get; }
			public string Namespace { get; }
			public RegistryModel Registry { get; }
			public ulong CategoryID { get; }

			public ClassNameOccurrence(ClassNameKind kind, string name, string namespaceName, RegistryModel registry,
				ulong categoryID)
			{
				Kind = kind;
				Name = name;
				Namespace = namespaceName;
				Registry = registry;
				CategoryID = categoryID;
			}
		}
	}
}
