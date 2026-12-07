using System;
using LazyRedpaw.AID.Core;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidFieldPresentation
	{
		public const string MixedValueTooltip = "The selected objects hold different values.";

		public static ValueDescription Describe(AidFieldScopeResolution resolution, IdentityIndex index,
			bool hasValue, ulong value)
		{
			if (resolution == null)
			{
				throw new ArgumentNullException(nameof(resolution));
			}

			if (index == null)
			{
				throw new ArgumentNullException(nameof(index));
			}

			if (!resolution.IsValid)
			{
				return ValueDescriber.DescribeInvalidField(resolution.Problem, hasValue, value);
			}

			if (!hasValue)
			{
				return ValueDescriber.DescribeInvalidField("This field has no ulong value to edit.", false, 0);
			}

			return ValueDescriber.Describe(index, resolution.Scope, value);
		}

		public static Texture GetIcon(ValueDescription description)
		{
			if (description == null)
			{
				throw new ArgumentNullException(nameof(description));
			}

			if (description.HasError)
			{
				return AidIcons.Error;
			}

			return description.HasWarning ? AidIcons.Warning : null;
		}
	}
}
