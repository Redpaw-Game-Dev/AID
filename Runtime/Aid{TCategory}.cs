using System;
using UnityEngine;

namespace LazyRedpaw.AID
{
	[Serializable]
	public struct Aid<TCategory> : IEquatable<Aid<TCategory>> where TCategory : class
	{
		[SerializeField] private ulong _value;

		public static Aid<TCategory> None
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

		private Aid(ulong value)
		{
			_value = value;
		}

		public static implicit operator Aid<TCategory>(ulong value)
		{
			return new Aid<TCategory>(value);
		}

		public static implicit operator Aid(Aid<TCategory> value)
		{
			return value._value;
		}

		public static explicit operator Aid<TCategory>(Aid value)
		{
			return new Aid<TCategory>(value.Value);
		}

		public static bool operator ==(Aid<TCategory> left, Aid<TCategory> right)
		{
			return left._value == right._value;
		}

		public static bool operator !=(Aid<TCategory> left, Aid<TCategory> right)
		{
			return left._value != right._value;
		}

		public bool Equals(Aid<TCategory> other)
		{
			return _value == other._value;
		}

		public override bool Equals(object obj)
		{
			return obj is Aid<TCategory> other && _value == other._value;
		}

		public override int GetHashCode()
		{
			return _value.GetHashCode();
		}

		public override string ToString()
		{
			AidMetadata.WarnIfUnknown(_value, AidCategory.Of<TCategory>());
			return AidMetadata.GetDisplayName(_value);
		}
	}
}
