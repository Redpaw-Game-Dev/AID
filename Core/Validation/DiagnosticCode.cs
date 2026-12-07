namespace LazyRedpaw.AID.Core
{
	internal enum DiagnosticCode
	{
		EmptyRegistryGuid,
		DuplicateRegistryGuid,
		MissingNamespace,
		InvalidNamespace,
		ZeroID,
		DuplicateID,
		DuplicateCategoryContribution,
		DeletedBaseCategory,
		DeletedContributionNotEmpty,
		BaseCategoryNotFound,
		ExtensionNamespaceMismatch,
		InvalidTombstone,
		InvalidIdentifier,
		KeywordIdentifier,
		ReservedMemberName,
		MemberNameEqualsClassName,
		DuplicateAlias,
		AliasConflictAcrossClasses,
		ReservedAlias,
		DuplicateClassName,
		ReservedClassName
	}
}
