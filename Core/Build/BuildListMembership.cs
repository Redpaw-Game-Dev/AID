using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal static class BuildListMembership
	{
		public static IReadOnlyList<string> Compute(IEnumerable<BuildListRegistry> registries,
			IEnumerable<string> currentMembers)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (currentMembers == null)
			{
				throw new ArgumentNullException(nameof(currentMembers));
			}

			var current = new HashSet<string>(StringComparer.Ordinal);
			foreach (string member in currentMembers)
			{
				if (member == null)
				{
					throw new ArgumentException("Current members contain null.", nameof(currentMembers));
				}

				current.Add(member);
			}

			var members = new HashSet<string>(StringComparer.Ordinal);
			foreach (BuildListRegistry registry in registries)
			{
				if (registry == null)
				{
					throw new ArgumentException("Registries contain null.", nameof(registries));
				}

				bool isMember = registry.IsParsed ? registry.IsIncludedInBuild : current.Contains(registry.AssetGuid);
				if (isMember)
				{
					members.Add(registry.AssetGuid);
				}
			}

			var result = new List<string>(members);
			result.Sort(StringComparer.Ordinal);
			return result;
		}
	}
}
