using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeClass
	{
		private readonly Dictionary<string, ulong> _constants = new(StringComparer.Ordinal);
		private readonly HashSet<string> _conflicts = new(StringComparer.Ordinal);

		public string Namespace { get; }
		public string Name { get; }
		public string FullName { get; }
		public string BaseFullName { get; private set; } = string.Empty;

		public CodeClass(string namespaceName, string name)
		{
			Namespace = namespaceName ?? throw new ArgumentNullException(nameof(namespaceName));
			Name = name ?? throw new ArgumentNullException(nameof(name));
			FullName = NamespaceDeclaration.Combine(namespaceName, name);
		}

		public bool DeclaresConstant(string name)
		{
			return _constants.ContainsKey(name);
		}

		public bool TryGetConstant(string name, out ulong id)
		{
			return _constants.TryGetValue(name, out id) && !_conflicts.Contains(name);
		}

		public bool HasConflict(string name)
		{
			return _conflicts.Contains(name);
		}

		public void SetBase(string baseFullName)
		{
			if (baseFullName == null)
			{
				throw new ArgumentNullException(nameof(baseFullName));
			}

			if (BaseFullName.Length == 0)
			{
				BaseFullName = baseFullName;
			}
		}

		public void AddConstant(string name, ulong id)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			if (!_constants.TryGetValue(name, out ulong existing))
			{
				_constants.Add(name, id);
			}
			else if (existing != id)
			{
				_conflicts.Add(name);
			}
		}
	}
}
