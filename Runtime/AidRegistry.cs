using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LazyRedpaw.AID
{
	public sealed class AidRegistry : ScriptableObject
	{
		[SerializeField] private string _dataGuid = string.Empty;
		[SerializeField] private bool _isValid;
		[SerializeField] private AidRegistryEntry[] _entries = Array.Empty<AidRegistryEntry>();
		[SerializeField] private AidRegistryCategory[] _categories = Array.Empty<AidRegistryCategory>();
		[NonSerialized] private bool _isRegistered;

		internal string DataGuid
		{
			get { return _dataGuid; }
		}

		internal bool IsValid
		{
			get { return _isValid; }
		}

		internal IReadOnlyList<AidRegistryEntry> Entries
		{
			get { return _entries; }
		}

		internal IReadOnlyList<AidRegistryCategory> Categories
		{
			get { return _categories; }
		}

		internal bool IsRegistered
		{
			get { return _isRegistered; }
		}

		internal void Fill(string dataGuid, bool isValid, AidRegistryEntry[] entries, AidRegistryCategory[] categories)
		{
			_dataGuid = dataGuid ?? throw new ArgumentNullException(nameof(dataGuid));
			_entries = entries ?? throw new ArgumentNullException(nameof(entries));
			_categories = categories ?? throw new ArgumentNullException(nameof(categories));
			_isValid = isValid;
		}

		internal static bool ShouldRegisterInEditor(bool isPlaying, AidRegistry registry, Object databaseInstance)
		{
			if (registry is null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			return isPlaying && !string.IsNullOrEmpty(registry._dataGuid)
				&& !ReferenceEquals(registry, databaseInstance);
		}

#if UNITY_EDITOR
		internal static Object FindDatabaseInstance(AidRegistry registry)
		{
			if (registry is null)
			{
				throw new ArgumentNullException(nameof(registry));
			}

			if (!UnityEditor.EditorUtility.IsPersistent(registry)
				|| !UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(registry, out string guid, out long _))
			{
				return null;
			}

			string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
			if (string.IsNullOrEmpty(path) || !UnityEditor.AssetDatabase.IsMainAssetAtPathLoaded(path))
			{
				return null;
			}

			return UnityEditor.AssetDatabase.LoadMainAssetAtPath(path);
		}
#endif

		internal void RegisterSelf()
		{
			if (_isRegistered)
			{
				return;
			}

			_isRegistered = true;
			AidMetadata.Register(this);
		}

		internal void UnregisterSelf()
		{
			if (!_isRegistered)
			{
				return;
			}

			_isRegistered = false;
			AidMetadata.Unregister(this);
		}

		internal void ForgetRegistration()
		{
			_isRegistered = false;
		}

		private void OnEnable()
		{
			if (ShouldRegister())
			{
				RegisterSelf();
			}
		}

		private void OnDisable()
		{
			UnregisterSelf();
		}

		private bool ShouldRegister()
		{
#if UNITY_EDITOR
			bool isPlaying = Application.isPlaying;
			bool needsDatabaseInstance = isPlaying && !string.IsNullOrEmpty(_dataGuid);
			Object databaseInstance = needsDatabaseInstance ? FindDatabaseInstance(this) : null;
			return ShouldRegisterInEditor(isPlaying, this, databaseInstance);
#else
			return true;
#endif
		}
	}
}
