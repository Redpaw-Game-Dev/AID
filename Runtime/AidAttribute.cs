using System;
using UnityEngine;

namespace LazyRedpaw.AID
{
	[AttributeUsage(AttributeTargets.Field)]
	public sealed class AidAttribute : PropertyAttribute
	{
		public Type Category { get; }

		internal bool IsCategorySpecified { get; }

		public AidAttribute()
		{
		}

		public AidAttribute(Type category)
		{
			Category = category;
			IsCategorySpecified = true;
		}
	}
}
