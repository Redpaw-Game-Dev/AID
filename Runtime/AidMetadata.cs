using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace LazyRedpaw.AID
{
	public static class AidMetadata
	{
		private const string NoneDisplayName = "None";

		private static readonly object WarnedIDsLock = new();
		private static readonly HashSet<ulong> WarnedIDs = new();
		private static readonly List<Registration> Registrations = new();

		private static AidRegistry[] _editorRegistries = Array.Empty<AidRegistry>();
		private static volatile AidMetadataSnapshot _snapshot = AidMetadataSnapshot.Empty;
		private static volatile bool _isUnknownIDWarningEnabled;

		public static IReadOnlyList<AidRegistry> Registries
		{
			get { return _snapshot.Registries; }
		}

		internal static bool IsUnknownIDWarningEnabled
		{
			get { return _isUnknownIDWarningEnabled; }
			set { _isUnknownIDWarningEnabled = value; }
		}

		internal static Func<IReadOnlyList<AidRegistry>> EditorRegistryProvider { get; set; }

		public static event Action Changed;

		public static bool TryGetAlias(Aid id, out string alias)
		{
			alias = GetAlias(_snapshot, id.Value);
			return alias != null;
		}

		public static bool TryGetCategory(Aid id, out AidCategory category)
		{
			if (_snapshot.TryGetEntry(id.Value, out AidMetadataEntry entry))
			{
				category = entry.CategoryID;
				return true;
			}

			category = default;
			return false;
		}

		public static IReadOnlyList<Aid> GetEntries(AidCategory category)
		{
			return _snapshot.GetEntries(category.Value);
		}

		public static bool TryGetID<TCategory>(string alias, out Aid<TCategory> id) where TCategory : class
		{
			if (alias == null)
			{
				throw new ArgumentNullException(nameof(alias));
			}

			AidCategory category = AidCategory.Of<TCategory>();
			if (!category.IsNone && _snapshot.TryGetID(category.Value, alias, out ulong value))
			{
				id = value;
				return true;
			}

			id = default;
			return false;
		}

		public static bool TryGetID(string qualifiedName, out Aid id)
		{
			if (qualifiedName == null)
			{
				throw new ArgumentNullException(nameof(qualifiedName));
			}

			if (_snapshot.TryGetID(qualifiedName, out ulong value))
			{
				id = value;
				return true;
			}

			id = default;
			return false;
		}

		internal static void Register(AidRegistry registry)
		{
			if (registry is null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			int index = FindRegistration(registry);
			if (index >= 0)
			{
				Registrations[index].Count++;
				return;
			}

			Registrations.Add(new Registration(registry, 1));
			Publish(registry);
		}

		internal static void Unregister(AidRegistry registry)
		{
			if (registry is null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			int index = FindRegistration(registry);
			if (index < 0)
			{
				return;
			}

			Registration registration = Registrations[index];
			registration.Count--;
			if (registration.Count > 0)
			{
				return;
			}

			Registrations.RemoveAt(index);
			Publish(null);
		}

		internal static void SetEditorRegistries(IReadOnlyList<AidRegistry> registries)
		{
			if (registries == null)
			{
				throw new ArgumentNullException(nameof(registries));
			}

			_editorRegistries = CopyLiveRegistries(registries);
			Publish(null);
		}

		internal static AidMetadataState CaptureState()
		{
			var registered = new AidRegistry[Registrations.Count];
			var counts = new int[Registrations.Count];
			for (int i = 0; i < Registrations.Count; i++)
			{
				registered[i] = Registrations[i].Registry;
				counts[i] = Registrations[i].Count;
			}

			ulong[] warnedIDs;
			lock (WarnedIDsLock)
			{
				warnedIDs = new ulong[WarnedIDs.Count];
				WarnedIDs.CopyTo(warnedIDs);
			}

			return new AidMetadataState(_editorRegistries, registered, counts, warnedIDs, _isUnknownIDWarningEnabled,
				EditorRegistryProvider);
		}

		internal static void RestoreState(AidMetadataState state)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}

			_editorRegistries = CopyLiveRegistries(state.EditorRegistries);
			Registrations.Clear();
			for (int i = 0; i < state.RegisteredRegistries.Count; i++)
			{
				Registrations.Add(new Registration(state.RegisteredRegistries[i], state.RegistrationCounts[i]));
			}

			lock (WarnedIDsLock)
			{
				WarnedIDs.Clear();
				WarnedIDs.UnionWith(state.WarnedIDs);
			}

			_isUnknownIDWarningEnabled = state.IsUnknownIDWarningEnabled;
			EditorRegistryProvider = state.EditorRegistryProvider;
			Publish(null);
		}

		internal static void ResetForEditMode()
		{
			var isChanged = false;
			for (int i = Registrations.Count - 1; i >= 0; i--)
			{
				Registration registration = Registrations[i];
				if (!registration.Registry.IsRegistered)
				{
					continue;
				}

				registration.Registry.ForgetRegistration();
				registration.Count--;
				if (registration.Count == 0)
				{
					Registrations.RemoveAt(i);
					isChanged = true;
				}
			}

			if (isChanged)
			{
				Publish(null);
			}
		}

		internal static void ResetForPlayMode()
		{
			_editorRegistries = Array.Empty<AidRegistry>();
			foreach (Registration registration in Registrations)
			{
				registration.Registry.ForgetRegistration();
			}

			Registrations.Clear();
			lock (WarnedIDsLock)
			{
				WarnedIDs.Clear();
			}

			_isUnknownIDWarningEnabled = true;
			Func<IReadOnlyList<AidRegistry>> provider = EditorRegistryProvider;
			if (provider != null)
			{
				_editorRegistries = CopyLiveRegistries(provider() ?? Array.Empty<AidRegistry>());
			}

			Publish(null);
		}

		internal static bool IsEntryOf(ulong id, AidCategory category)
		{
			return !category.IsNone && _snapshot.TryGetEntry(id, out AidMetadataEntry entry)
				&& entry.CategoryID == category.Value;
		}

		internal static bool IsCategory(ulong id)
		{
			return _snapshot.TryGetCategory(id, out _);
		}

		internal static string GetDisplayName(ulong id)
		{
			if (id == 0)
			{
				return NoneDisplayName;
			}

			return _snapshot.GetDisplayName(id) ?? id.ToString(CultureInfo.InvariantCulture);
		}

		internal static void WarnIfUnknown(ulong id, AidCategory expectedCategory)
		{
			if (!_isUnknownIDWarningEnabled || id == 0 || expectedCategory.IsNone)
			{
				return;
			}

			AidMetadataSnapshot snapshot = _snapshot;
			if (snapshot.Contains(id)
				|| !snapshot.TryGetCategory(expectedCategory.Value, out AidMetadataCategory category))
			{
				return;
			}

			lock (WarnedIDsLock)
			{
				if (!WarnedIDs.Add(id))
				{
					return;
				}
			}

			var format = "AID: ID {0} is unknown, but its category {1} is registered. "
				+ "A registry that contains the ID may not be loaded, or the entry was deleted.";
			Debug.LogWarning(string.Format(CultureInfo.InvariantCulture, format, id, category.ClassName));
		}

#if UNITY_EDITOR
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetOnPlayModeEntry()
		{
			ResetForPlayMode();
		}
#endif

		private static string GetAlias(AidMetadataSnapshot snapshot, ulong id)
		{
			if (snapshot.TryGetEntry(id, out AidMetadataEntry entry))
			{
				return entry.Alias;
			}

			return snapshot.TryGetCategory(id, out AidMetadataCategory category) ? category.ClassName : null;
		}

		private static int FindRegistration(AidRegistry registry)
		{
			for (int i = 0; i < Registrations.Count; i++)
			{
				if (ReferenceEquals(Registrations[i].Registry, registry))
				{
					return i;
				}
			}

			return -1;
		}

		private static AidRegistry[] CopyLiveRegistries(IReadOnlyList<AidRegistry> registries)
		{
			var copy = new List<AidRegistry>(registries.Count);
			foreach (AidRegistry registry in registries)
			{
				if (registry != null)
				{
					copy.Add(registry);
				}
			}

			return copy.ToArray();
		}

		private static void Publish(AidRegistry reportedRegistry)
		{
#if !UNITY_EDITOR
			_isUnknownIDWarningEnabled = Debug.isDebugBuild;
#endif
			var builder = new AidMetadataBuilder();
			foreach (AidRegistry registry in _editorRegistries)
			{
				builder.Add(registry, false);
			}

			foreach (Registration registration in Registrations)
			{
				builder.Add(registration.Registry, ReferenceEquals(registration.Registry, reportedRegistry));
			}

			_snapshot = builder.Build();
			LogConflicts(builder.Conflicts, reportedRegistry);
			Changed?.Invoke();
		}

		private static void LogConflicts(IReadOnlyList<AidMetadataConflict> conflicts, AidRegistry registry)
		{
			if (conflicts.Count == 0)
			{
				return;
			}

			var errorFormat = "AID: registry {0} defines IDs differently from registries registered before it. "
				+ "The earlier data is kept.";
			var warningFormat = "AID: registry {0} defines IDs differently from another version of the same registry "
				+ "registered before it. The earlier data is kept.";
			LogConflicts(conflicts, registry, true, errorFormat);
			LogConflicts(conflicts, registry, false, warningFormat);
		}

		private static void LogConflicts(IReadOnlyList<AidMetadataConflict> conflicts, AidRegistry registry,
			bool isError, string format)
		{
			StringBuilder message = null;
			foreach (AidMetadataConflict conflict in conflicts)
			{
				if (conflict.IsError != isError)
				{
					continue;
				}

				message ??= new StringBuilder(string.Format(CultureInfo.InvariantCulture, format, NameOf(registry)));
				var lineFormat = "\nID {0}: {1} in {2}, {3} in {4}";
				message.AppendFormat(CultureInfo.InvariantCulture, lineFormat, conflict.ID, conflict.ExistingData,
					NameOf(conflict.ExistingSource), conflict.NewData, NameOf(conflict.NewSource));
			}

			if (message == null)
			{
				return;
			}

			if (isError)
			{
				Debug.LogError(message.ToString(), registry);
			}
			else
			{
				Debug.LogWarning(message.ToString(), registry);
			}
		}

		private static string NameOf(AidRegistry registry)
		{
			string name = registry != null ? registry.name : string.Empty;
			return string.Format(CultureInfo.InvariantCulture, "'{0}' ({1})", name, registry.DataGuid);
		}

		private sealed class Registration
		{
			public AidRegistry Registry { get; }
			public int Count { get; set; }

			public Registration(AidRegistry registry, int count)
			{
				Registry = registry;
				Count = count;
			}
		}
	}
}
