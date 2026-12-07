using System;
using System.Collections.Generic;
using UnityEngine;

namespace LazyRedpaw.AID
{
	[Serializable]
	internal struct AidRegistryEntry
	{
		[SerializeField] private ulong _id;
		[SerializeField] private string _alias;
		[SerializeField] private ulong _categoryID;
		[SerializeField] private string _className;
		[SerializeField] private string[] _obsoleteAliases;

		public ulong ID
		{
			get { return _id; }
		}

		public string Alias
		{
			get { return _alias; }
		}

		public ulong CategoryID
		{
			get { return _categoryID; }
		}

		public string ClassName
		{
			get { return _className; }
		}

		public IReadOnlyList<string> ObsoleteAliases
		{
			get { return _obsoleteAliases; }
		}

		public AidRegistryEntry(ulong id, string alias, ulong categoryID, string className, string[] obsoleteAliases)
		{
			_id = id;
			_alias = alias ?? throw new ArgumentNullException(nameof(alias));
			_categoryID = categoryID;
			_className = className ?? throw new ArgumentNullException(nameof(className));
			_obsoleteAliases = obsoleteAliases ?? throw new ArgumentNullException(nameof(obsoleteAliases));
		}
	}
}
