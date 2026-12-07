using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class IDValidator
	{
		public static void Validate(ValidationContext context)
		{
			List<IDOccurrence> occurrences = Collect(context);
			var occurrencesByID = new Dictionary<ulong, List<IDOccurrence>>();
			foreach (IDOccurrence occurrence in occurrences)
			{
				if (!occurrencesByID.TryGetValue(occurrence.ID, out List<IDOccurrence> sameID))
				{
					sameID = new();
					occurrencesByID.Add(occurrence.ID, sameID);
				}

				sameID.Add(occurrence);
			}

			foreach (IDOccurrence occurrence in occurrences)
			{
				if (HasConflict(context, occurrence, occurrencesByID[occurrence.ID]))
				{
					var format = "ID {0} is used more than once. Every category, entry and tombstone needs its own ID.";
					context.Report(DiagnosticSeverity.Error, DiagnosticCode.DuplicateID, occurrence.Registry,
						occurrence.CategoryID, occurrence.EntryID, format, occurrence.ID);
				}
			}
		}

		private static List<IDOccurrence> Collect(ValidationContext context)
		{
			var occurrences = new List<IDOccurrence>();
			foreach (RegistryModel registry in context.Registries)
			{
				foreach (CategoryModel category in registry.Categories)
				{
					if (!category.IsExtension)
					{
						Add(context, occurrences, registry, category.ID, category.ID, 0);
					}

					foreach (EntryModel entry in category.Entries)
					{
						Add(context, occurrences, registry, entry.ID, category.ID, entry.ID);
					}
				}

				foreach (EntryTombstoneModel tombstone in registry.EntryTombstones)
				{
					Add(context, occurrences, registry, tombstone.ID, tombstone.CategoryID, tombstone.ID);
				}

				foreach (CategoryTombstoneModel tombstone in registry.CategoryTombstones)
				{
					Add(context, occurrences, registry, tombstone.ID, tombstone.ID, 0);
				}
			}

			return occurrences;
		}

		private static void Add(ValidationContext context, List<IDOccurrence> occurrences, RegistryModel registry,
			ulong id, ulong categoryID, ulong entryID)
		{
			if (id == 0)
			{
				context.Report(DiagnosticSeverity.Error, DiagnosticCode.ZeroID, registry, categoryID, entryID,
					"ID 0 means None and is never issued.");
				return;
			}

			occurrences.Add(new IDOccurrence(id, registry, categoryID, entryID));
		}

		private static bool HasConflict(ValidationContext context, IDOccurrence occurrence, List<IDOccurrence> sameID)
		{
			foreach (IDOccurrence other in sameID)
			{
				if (other != occurrence && !context.AreCopies(occurrence.Registry, other.Registry))
				{
					return true;
				}
			}

			return false;
		}

		private sealed class IDOccurrence
		{
			public ulong ID { get; }
			public RegistryModel Registry { get; }
			public ulong CategoryID { get; }
			public ulong EntryID { get; }

			public IDOccurrence(ulong id, RegistryModel registry, ulong categoryID, ulong entryID)
			{
				ID = id;
				Registry = registry;
				CategoryID = categoryID;
				EntryID = entryID;
			}
		}
	}
}
