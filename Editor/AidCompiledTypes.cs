using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LazyRedpaw.AID.Core;
using UnityEngine.Assemblies;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCompiledTypes
	{
		public static IReadOnlyList<CompiledTypeName> Find(IEnumerable<string> names)
		{
			return Find(names, Array.Empty<string>());
		}

		public static IReadOnlyList<CompiledTypeName> Find(IEnumerable<string> names,
			IEnumerable<string> namespaceSegments)
		{
			if (names == null)
			{
				throw new ArgumentNullException(nameof(names));
			}

			if (namespaceSegments == null)
			{
				throw new ArgumentNullException(nameof(namespaceSegments));
			}

			var nameSet = new HashSet<string>(names, StringComparer.Ordinal);
			var segmentSet = new HashSet<string>(namespaceSegments, StringComparer.Ordinal);
			var fullNames = new HashSet<string>(StringComparer.Ordinal);
			var namespaceMatches = new Dictionary<string, bool>(StringComparer.Ordinal);
			var types = new List<CompiledTypeName>();
			if (nameSet.Count == 0 && segmentSet.Count == 0)
			{
				return types;
			}

			foreach (Assembly assembly in CurrentAssemblies.GetLoadedAssemblies())
			{
				foreach (Type type in GetTypes(assembly))
				{
					if (type.IsNested)
					{
						continue;
					}

					string namespaceName = type.Namespace ?? string.Empty;
					bool isNamed = !type.IsGenericType && nameSet.Contains(type.Name);
					if (!isNamed && !IsNewMatchingNamespace(namespaceName, segmentSet, namespaceMatches))
					{
						continue;
					}

					var typeName = new CompiledTypeName(namespaceName, type.Name);
					if (fullNames.Add(typeName.FullName))
					{
						types.Add(typeName);
					}
				}
			}

			return types.OrderBy(t => t.FullName, StringComparer.Ordinal).ToList();
		}

		private static bool IsNewMatchingNamespace(string namespaceName, HashSet<string> segments,
			Dictionary<string, bool> seen)
		{
			if (segments.Count == 0 || namespaceName.Length == 0 || seen.ContainsKey(namespaceName))
			{
				return false;
			}

			bool isMatch = namespaceName.Split('.').Any(segments.Contains);
			seen.Add(namespaceName, isMatch);
			return isMatch;
		}

		private static IEnumerable<Type> GetTypes(Assembly assembly)
		{
			if (assembly.IsDynamic)
			{
				return Array.Empty<Type>();
			}

			try
			{
				return assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException exception)
			{
				return exception.Types.Where(t => t != null);
			}
		}
	}
}
