using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LazyRedpaw.AID.Core
{
	internal static class ModelCollections
	{
		public static IReadOnlyList<T> Copy<T>(IEnumerable<T> items, string parameterName) where T : class
		{
			if (items == null)
			{
				throw new ArgumentNullException(parameterName);
			}

			var copy = new List<T>(items);
			for (int i = 0; i < copy.Count; i++)
			{
				if (copy[i] == null)
				{
					throw new ArgumentException("The collection contains null.", parameterName);
				}
			}

			return new ReadOnlyCollection<T>(copy);
		}
	}
}
