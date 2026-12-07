using System;
using UnityEngine;

namespace LazyRedpaw.AID
{
	[Serializable]
	public struct Aid : IEquatable<Aid>
	{
		[SerializeField] private ulong _value;

		public static Aid None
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

		public static implicit operator Aid(ulong value)
		{
			return new Aid(value);
		}

		public static bool operator ==(Aid left, Aid right)
		{
			return left._value == right._value;
		}

		public static bool operator !=(Aid left, Aid right)
		{
			return left._value != right._value;
		}

		public bool TryAs<TCategory>(out Aid<TCategory> result) where TCategory : class
		{
			if (_value == 0)
			{
				result = default;
				return true;
			}

			AidCategory category = AidCategory.Of<TCategory>();
			if (AidMetadata.IsEntryOf(_value, category))
			{
				result = _value;
				return true;
			}

			AidMetadata.WarnIfUnknown(_value, category);
			result = default;
			return false;
		}

		public bool TryAsCategory(out AidCategory result)
		{
			if (_value == 0 || AidMetadata.IsCategory(_value))
			{
				result = _value;
				return true;
			}

			result = default;
			return false;
		}

		public bool Equals(Aid other)
		{
			return _value == other._value;
		}

		public override bool Equals(object obj)
		{
			return obj is Aid other && _value == other._value;
		}

		public override int GetHashCode()
		{
			return _value.GetHashCode();
		}

		public override string ToString()
		{
			return AidMetadata.GetDisplayName(_value);
		}
	}
}
