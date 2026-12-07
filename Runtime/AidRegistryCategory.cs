using System;
using UnityEngine;

namespace LazyRedpaw.AID
{
	[Serializable]
	internal struct AidRegistryCategory
	{
		[SerializeField] private ulong _id;
		[SerializeField] private string _className;
		[SerializeField] private string _namespace;

		public ulong ID
		{
			get { return _id; }
		}

		public string ClassName
		{
			get { return _className; }
		}

		public string Namespace
		{
			get { return _namespace; }
		}

		public AidRegistryCategory(ulong id, string className, string namespaceName)
		{
			_id = id;
			_className = className ?? throw new ArgumentNullException(nameof(className));
			_namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
		}
	}
}
