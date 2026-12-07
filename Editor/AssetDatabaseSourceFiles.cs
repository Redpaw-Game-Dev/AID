using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AssetDatabaseSourceFiles : IAidSourceFiles
	{
		private const string SourceFileSuffix = ".cs";
		private const double ProgressInterval = 0.1;

		private readonly bool _showsProgress;
		private double _lastProgressTime = double.MinValue;

		public AssetDatabaseSourceFiles()
			: this(true)
		{
		}

		public AssetDatabaseSourceFiles(bool showsProgress)
		{
			_showsProgress = showsProgress;
		}

		public IReadOnlyList<string> FindPaths()
		{
			return AidGeneratedFileScanner.FindPaths(SourceFileSuffix, AidGeneratedFileScanner.GetWritableRoots());
		}

		public IReadOnlyList<string> FindAllPaths()
		{
			return AidGeneratedFileScanner.FindPaths(SourceFileSuffix, AidGeneratedFileScanner.GetAllRoots());
		}

		public string GetAssemblyName(string assetPath)
		{
			return AidAssemblyCollector.GetScriptAssembly(assetPath);
		}

		public IReadOnlyDictionary<string, IReadOnlyList<string>> FindCompiledAssemblies()
		{
			var assemblies = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
			foreach (Assembly assembly in CompilationPipeline.GetAssemblies(AssembliesType.Editor))
			{
				assemblies[assembly.name] = assembly.assemblyReferences.Select(r => r.name).ToList();
			}

			return assemblies;
		}

		public byte[] ReadBytes(string assetPath)
		{
			return File.ReadAllBytes(Path.GetFullPath(assetPath));
		}

		public void Write(string assetPath, byte[] bytes)
		{
			File.WriteAllBytes(Path.GetFullPath(assetPath), bytes);
			AssetDatabase.ImportAsset(assetPath);
		}

		public bool ShowProgress(string title, string info, float progress)
		{
			if (!_showsProgress)
			{
				return false;
			}

			double time = EditorApplication.timeSinceStartup;
			if (time - _lastProgressTime < ProgressInterval)
			{
				return false;
			}

			_lastProgressTime = time;
			return AidDialogs.Current.ShowCancelableProgress(title, info, progress);
		}

		public void ClearProgress()
		{
			_lastProgressTime = double.MinValue;
			if (_showsProgress)
			{
				AidDialogs.Current.ClearProgress();
			}
		}
	}
}
