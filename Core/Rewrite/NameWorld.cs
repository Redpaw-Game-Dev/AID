using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class NameWorld
	{
		private readonly HashSet<string> _otherTypes = new(StringComparer.Ordinal);
		private readonly HashSet<string> _namespaces = new(StringComparer.Ordinal);

		public CodeClassTable Classes { get; }

		public NameWorld(CodeClassTable classes, IEnumerable<string> otherTypes, IEnumerable<string> namespaces)
		{
			Classes = classes ?? throw new ArgumentNullException(nameof(classes));
			if (otherTypes == null)
			{
				throw new ArgumentNullException(nameof(otherTypes));
			}

			if (namespaces == null)
			{
				throw new ArgumentNullException(nameof(namespaces));
			}

			foreach (string namespaceName in namespaces)
			{
				AddNamespace(namespaceName);
			}

			foreach (CodeClass codeClass in classes.Classes)
			{
				AddNamespace(codeClass.Namespace);
			}

			foreach (string otherType in otherTypes)
			{
				_otherTypes.Add(otherType);
				int dot = otherType.LastIndexOf('.');
				AddNamespace(dot < 0 ? string.Empty : otherType.Substring(0, dot));
			}
		}

		public bool TryGetClass(string fullName, out CodeClass codeClass)
		{
			return Classes.TryGet(fullName, out codeClass);
		}

		public bool IsOtherType(string fullName)
		{
			return _otherTypes.Contains(fullName);
		}

		public bool IsType(string fullName)
		{
			return Classes.TryGet(fullName, out _) || _otherTypes.Contains(fullName);
		}

		public bool IsNamespace(string fullName)
		{
			return _namespaces.Contains(fullName);
		}

		private void AddNamespace(string namespaceName)
		{
			string current = namespaceName;
			while (current.Length > 0 && _namespaces.Add(current))
			{
				int dot = current.LastIndexOf('.');
				current = dot < 0 ? string.Empty : current.Substring(0, dot);
			}
		}
	}
}
