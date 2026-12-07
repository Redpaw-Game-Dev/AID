using System;
using System.Collections.Generic;
using LazyRedpaw.AID.Core;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	[InitializeOnLoad]
	internal static class AidIdentityIndexCache
	{
		private static IdentityIndex _current;

		public static IdentityIndex Current
		{
			get { return _current ??= Build(AidRegistryDatabase.Shared.Snapshot); }
		}

		public static event Action Changed;

		static AidIdentityIndexCache()
		{
			AidRegistryDatabase.Shared.Changed += OnSharedDatabaseChanged;
		}

		public static IdentityIndex Build(AidRegistrySnapshot snapshot)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			var models = new List<RegistryModel>(snapshot.Records.Count);
			int unparsedCount = 0;
			foreach (AidRegistryRecord record in snapshot.Records)
			{
				if (record.ParseResult.IsValid)
				{
					models.Add(record.ParseResult.Registry);
				}
				else
				{
					unparsedCount++;
				}
			}

			return IdentityIndex.Build(models, unparsedCount);
		}

		private static void OnSharedDatabaseChanged(AidRegistrySnapshot snapshot)
		{
			_current = null;
			Changed?.Invoke();
		}
	}
}
