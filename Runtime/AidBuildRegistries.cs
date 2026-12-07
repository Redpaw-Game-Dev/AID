using System;
using System.Collections.Generic;
using UnityEngine;

namespace LazyRedpaw.AID
{
	internal sealed class AidBuildRegistries : ScriptableObject
	{
		public const string ResourcesPath = "LazyRedpaw.AID/AidBuildRegistries";
		public const string AssetPath = "Assets/Resources/" + ResourcesPath + ".asset";

		[SerializeField] private AidRegistry[] _registries = Array.Empty<AidRegistry>();

		public IReadOnlyList<AidRegistry> Registries
		{
			get { return _registries; }
		}

		public void SetRegistries(AidRegistry[] registries)
		{
			_registries = registries ?? throw new ArgumentNullException(nameof(registries));
		}
	}
}
