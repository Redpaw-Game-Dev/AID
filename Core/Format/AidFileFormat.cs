namespace LazyRedpaw.AID.Core
{
	internal static class AidFileFormat
	{
		public const int CurrentVersion = 1;

		public const string FormatVersionKey = "formatVersion";
		public const string DataGuidKey = "dataGuid";
		public const string SettingsKey = "settings";
		public const string CategoriesKey = "categories";
		public const string EntryTombstonesKey = "entryTombstones";
		public const string CategoryTombstonesKey = "categoryTombstones";
		public const string ReservedAliasesKey = "reservedAliases";
		public const string ReservedClassNamesKey = "reservedClassNames";

		public const string NamespaceKey = "namespace";
		public const string TargetAssemblyKey = "targetAssembly";
		public const string GenerateCodeKey = "generateCode";
		public const string IncludeInBuildKey = "includeInBuild";

		public const string IDKey = "id";
		public const string ClassKey = "class";
		public const string ExtensionKey = "extension";
		public const string DeletedKey = "deleted";
		public const string ObsoleteClassesKey = "obsoleteClasses";
		public const string EntriesKey = "entries";
		public const string AliasKey = "alias";
		public const string ObsoleteAliasesKey = "obsoleteAliases";

		public const string CategoryKey = "category";
		public const string EntryKey = "entry";
		public const string AliasReservedKey = "aliasReserved";
		public const string ObsoleteConstantKey = "obsoleteConstant";
		public const string ClassReservedKey = "classReserved";
		public const string ObsoleteClassKey = "obsoleteClass";
	}
}
