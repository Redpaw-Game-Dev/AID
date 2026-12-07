using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace LazyRedpaw.AID
{
	[Serializable]
	public struct AidCategory : IEquatable<AidCategory>
	{
		private static readonly ConcurrentDictionary<Type, AidCategory> TypeCategories = new();
		private static readonly Func<Type, AidCategory> ResolveType = Resolve;

		[SerializeField] private ulong _value;

		public static AidCategory None
		{
			get { return default; }
		}

		public ulong Value
		{
			get { return _value; }
		}

		public bool IsNone
		{
			get { return _value == 0; }
		}

		private AidCategory(ulong value)
		{
			_value = value;
		}

		public static AidCategory Of<TCategory>() where TCategory : class
		{
			return CategoryCache<TCategory>.Category;
		}

		public static implicit operator AidCategory(ulong value)
		{
			return new AidCategory(value);
		}

		public static implicit operator Aid(AidCategory value)
		{
			return value._value;
		}

		public static explicit operator AidCategory(Aid value)
		{
			return new AidCategory(value.Value);
		}

		public static bool operator ==(AidCategory left, AidCategory right)
		{
			return left._value == right._value;
		}

		public static bool operator !=(AidCategory left, AidCategory right)
		{
			return left._value != right._value;
		}

		public bool Equals(AidCategory other)
		{
			return _value == other._value;
		}

		public override bool Equals(object obj)
		{
			return obj is AidCategory other && _value == other._value;
		}

		public override int GetHashCode()
		{
			return _value.GetHashCode();
		}

		public override string ToString()
		{
			return AidMetadata.GetDisplayName(_value);
		}

		internal static AidCategory Of(Type type)
		{
			if (type == null)
			{
				throw new ArgumentNullException(nameof(type));
			}

			return TypeCategories.GetOrAdd(type, ResolveType);
		}

		private static AidCategory Resolve(Type type)
		{
			var attribute = (AidCategoryIDAttribute)Attribute.GetCustomAttribute(type,
				typeof(AidCategoryIDAttribute), true);
			return attribute == null ? None : new AidCategory(attribute.ID);
		}

		private static class CategoryCache<TCategory> where TCategory : class
		{
			public static readonly AidCategory Category = Resolve(typeof(TCategory));
		}
	}
}
