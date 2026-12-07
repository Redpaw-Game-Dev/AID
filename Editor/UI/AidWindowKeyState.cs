using System;
using LazyRedpaw.AID.Core;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	[Serializable]
	internal sealed class AidWindowKeyState
	{
		[SerializeField] private bool _hasKey;
		[SerializeField] private string _registryGuid = string.Empty;
		[SerializeField] private int _kind;
		[SerializeField] private ulong _categoryID;
		[SerializeField] private ulong _entryID;

		public WindowKey Key
		{
			get
			{
				return _hasKey
					? new WindowKey(_registryGuid ?? string.Empty, (WindowKeyKind)_kind, _categoryID, _entryID)
					: null;
			}
		}

		public void Set(WindowKey key)
		{
			_hasKey = key != null;
			_registryGuid = key?.RegistryGuid ?? string.Empty;
			_kind = (int)(key?.Kind ?? WindowKeyKind.Registry);
			_categoryID = key?.CategoryID ?? 0;
			_entryID = key?.EntryID ?? 0;
		}
	}
}
