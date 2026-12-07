using System;

namespace LazyRedpaw.AID
{
	internal readonly struct AidAliasKey : IEquatable<AidAliasKey>
	{
		private readonly ulong _categoryID;
		private readonly string _alias;

		public AidAliasKey(ulong categoryID, string alias)
		{
			_categoryID = categoryID;
			_alias = alias ?? throw new ArgumentNullException(nameof(alias));
		}

		public bool Equals(AidAliasKey other)
		{
			return _categoryID == other._categoryID
				&& string.Equals(_alias, other._alias, StringComparison.OrdinalIgnoreCase);
		}

		public override bool Equals(object obj)
		{
			return obj is AidAliasKey other && Equals(other);
		}

		public override int GetHashCode()
		{
			unchecked
			{
				return (_categoryID.GetHashCode() * 397) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(_alias);
			}
		}
	}
}
