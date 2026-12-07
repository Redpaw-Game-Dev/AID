using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	[InitializeOnLoad]
	internal static class AidBuildListSync
	{
		static AidBuildListSync()
		{
			AidRegistryDatabase.Shared.Changed += OnSharedDatabaseChanged;
		}

		public static AidBuildListSyncResult Sync(AidRegistrySnapshot snapshot, string listPath)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (listPath == null)
			{
				throw new ArgumentNullException(nameof(listPath));
			}

			var list = AssetDatabase.LoadAssetAtPath<AidBuildRegistries>(listPath);
			IReadOnlyList<AidRegistry> current = GetRegistries(list);
			IReadOnlyList<string> members = ComputeMembers(snapshot, current);
			AidRegistry[] registries = LoadRegistries(snapshot, members);
			if (list != null ? current.SequenceEqual(registries) : registries.Length == 0)
			{
				return new AidBuildListSyncResult(members, false);
			}

			if (list == null && File.Exists(Path.GetFullPath(listPath)))
			{
				var format = "AID could not update the build registry list: {0} exists but is not an AID build list.";
				Debug.LogErrorFormat(format, listPath);
				return new AidBuildListSyncResult(members, false);
			}

			Write(list, registries, listPath);
			return new AidBuildListSyncResult(members, true);
		}

		public static IReadOnlyList<string> ComputeMembers(AidRegistrySnapshot snapshot, string listPath)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (listPath == null)
			{
				throw new ArgumentNullException(nameof(listPath));
			}

			var list = AssetDatabase.LoadAssetAtPath<AidBuildRegistries>(listPath);
			return ComputeMembers(snapshot, GetRegistries(list));
		}

		private static IReadOnlyList<string> ComputeMembers(AidRegistrySnapshot snapshot,
			IReadOnlyList<AidRegistry> current)
		{
			return BuildListMembership.Compute(CreateRegistries(snapshot), GetAssetGuids(current));
		}

		private static IReadOnlyList<AidRegistry> GetRegistries(AidBuildRegistries list)
		{
			return list != null ? list.Registries : Array.Empty<AidRegistry>();
		}

		private static void OnSharedDatabaseChanged(AidRegistrySnapshot snapshot)
		{
			if (AidCodeGeneration.IsSuppressed)
			{
				return;
			}

			Sync(snapshot, AidBuildRegistries.AssetPath);
		}

		private static IEnumerable<BuildListRegistry> CreateRegistries(AidRegistrySnapshot snapshot)
		{
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				AidFileParseResult parseResult = record.ParseResult;
				yield return parseResult.IsValid
					? BuildListRegistry.Parsed(record.AssetGuid, parseResult.Registry.Settings.IsIncludedInBuild)
					: BuildListRegistry.Unparsed(record.AssetGuid);
			}
		}

		private static IReadOnlyList<string> GetAssetGuids(IReadOnlyList<AidRegistry> registries)
		{
			var guids = new List<string>(registries.Count);
			foreach (AidRegistry registry in registries)
			{
				if (registry != null
					&& AssetDatabase.TryGetGUIDAndLocalFileIdentifier(registry, out string guid, out long _))
				{
					guids.Add(guid);
				}
			}

			return guids;
		}

		private static AidRegistry[] LoadRegistries(AidRegistrySnapshot snapshot, IReadOnlyList<string> members)
		{
			var registries = new List<AidRegistry>(members.Count);
			foreach (string member in members)
			{
				AidRegistryRecord record = snapshot.Records
					.FirstOrDefault(r => string.Equals(r.AssetGuid, member, StringComparison.Ordinal));
				if (record != null && AssetDatabase.LoadMainAssetAtPath(record.AssetPath) is AidRegistry registry)
				{
					registries.Add(registry);
				}
			}

			return registries.ToArray();
		}

		private static void Write(AidBuildRegistries list, AidRegistry[] registries, string listPath)
		{
			if (list != null)
			{
				list.SetRegistries(registries);
				EditorUtility.SetDirty(list);
				AssetDatabase.SaveAssetIfDirty(list);
				return;
			}

			list = ScriptableObject.CreateInstance<AidBuildRegistries>();
			list.SetRegistries(registries);
			CreateFolder(AidAssemblyCollector.GetFolder(listPath));
			AssetDatabase.CreateAsset(list, listPath);
		}

		private static void CreateFolder(string folder)
		{
			if (folder.Length == 0 || AssetDatabase.IsValidFolder(folder))
			{
				return;
			}

			string parent = AidAssemblyCollector.GetFolder(folder);
			CreateFolder(parent);
			AssetDatabase.CreateFolder(parent, folder.Substring(parent.Length + 1));
		}
	}
}
