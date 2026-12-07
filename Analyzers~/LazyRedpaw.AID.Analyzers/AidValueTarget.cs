using Microsoft.CodeAnalysis;

namespace LazyRedpaw.AID.Analyzers
{
	internal sealed class AidValueTarget
	{
		public static readonly AidValueTarget AnyValue = new(false, null, 0);
		public static readonly AidValueTarget CategoryValue = new(true, null, 0);

		public bool IsCategory { get; }
		public INamedTypeSymbol EntryCategory { get; }
		public ulong EntryCategoryID { get; }

		private AidValueTarget(bool isCategory, INamedTypeSymbol entryCategory, ulong entryCategoryID)
		{
			IsCategory = isCategory;
			EntryCategory = entryCategory;
			EntryCategoryID = entryCategoryID;
		}

		public static AidValueTarget EntryOf(INamedTypeSymbol category, ulong categoryID)
		{
			return new AidValueTarget(false, category, categoryID);
		}
	}
}
