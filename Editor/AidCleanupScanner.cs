using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidCleanupScanner
	{
		private const string FindingInfo = "Finding C# files…";
		private const string SearchingInfo = "Searching for references…";

		public static bool TryScan(IAidSourceFiles files, string title, IReadOnlyList<GenerationRegistry> registries,
			GeneratedCategories generated, IReadOnlyList<CleanupItem> items, out CleanupScan scan)
		{
			if (files == null)
			{
				throw new ArgumentNullException(nameof(files));
			}

			if (title == null)
			{
				throw new ArgumentNullException(nameof(title));
			}

			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			if (generated == null)
			{
				throw new ArgumentNullException(nameof(generated));
			}

			if (items == null)
			{
				throw new ArgumentNullException(nameof(items));
			}

			scan = null;
			if (items.Count == 0)
			{
				scan = CleanupScanner.Scan(new CleanupScanInput(registries, generated, items,
					Array.Empty<CleanupSourceFile>(), Array.Empty<CompiledTypeName>()));
				return true;
			}

			try
			{
				CleanupSearchScope scope = CleanupSearchScope.Create(registries, generated, items);
				if (!TryCollect(files, "AID: " + title, scope, out IReadOnlyList<CleanupSourceFile> sources))
				{
					return false;
				}

				var input = new CleanupScanInput(registries, generated, items, sources,
					AidCompiledTypes.Find(scope.SearchNames));
				scan = CleanupScanner.Scan(input);
				return true;
			}
			finally
			{
				files.ClearProgress();
			}
		}

		public static bool TryCollect(IAidSourceFiles files, string title, CleanupSearchScope scope,
			out IReadOnlyList<CleanupSourceFile> sources)
		{
			if (files == null)
			{
				throw new ArgumentNullException(nameof(files));
			}

			if (title == null)
			{
				throw new ArgumentNullException(nameof(title));
			}

			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			sources = null;
			if (files.ShowProgress(title, FindingInfo, 0f))
			{
				return false;
			}

			IReadOnlyList<string> paths = files.FindAllPaths();
			IReadOnlyDictionary<string, IReadOnlyList<string>> compiled = files.FindCompiledAssemblies();
			var targets = new HashSet<string>(scope.TargetAssemblies, StringComparer.Ordinal);
			var collected = new List<CleanupSourceFile>();
			for (int i = 0; i < paths.Count; i++)
			{
				string path = paths[i];
				if (files.ShowProgress(title, "Reading " + path, (float)i / paths.Count))
				{
					return false;
				}

				string assemblyName = files.GetAssemblyName(path) ?? string.Empty;
				if (IsPruned(assemblyName, compiled, targets))
				{
					continue;
				}

				byte[] bytes = files.ReadBytes(path);
				collected.Add(AidSourceText.TryDecode(bytes, out AidSourceText source)
					? new CleanupSourceFile(path, source.Text, assemblyName, true)
					: new CleanupSourceFile(path, AidSourceText.DecodeLatin1(bytes), assemblyName, false));
			}

			if (files.ShowProgress(title, SearchingInfo, 1f))
			{
				return false;
			}

			sources = collected;
			return true;
		}

		private static bool IsPruned(string assemblyName, IReadOnlyDictionary<string, IReadOnlyList<string>> compiled,
			HashSet<string> targets)
		{
			if (targets.Count == 0 || assemblyName.Length == 0
				|| !compiled.TryGetValue(assemblyName, out IReadOnlyList<string> references))
			{
				return false;
			}

			if (targets.Contains(assemblyName))
			{
				return false;
			}

			foreach (string reference in references)
			{
				if (targets.Contains(reference))
				{
					return false;
				}
			}

			return true;
		}
	}
}
