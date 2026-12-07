using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ClassRename
	{
		public ulong CategoryID { get; }
		public string OldNamespace { get; }
		public string OldName { get; }
		public string NewNamespace { get; }
		public string NewName { get; }
		public string TargetAssembly { get; }

		public string OldFullName
		{
			get { return NamespaceDeclaration.Combine(OldNamespace, OldName); }
		}

		public string NewFullName
		{
			get { return NamespaceDeclaration.Combine(NewNamespace, NewName); }
		}

		public bool IsNamespaceChanged
		{
			get { return !string.Equals(OldNamespace, NewNamespace, StringComparison.Ordinal); }
		}

		public bool IsNameChanged
		{
			get { return !string.Equals(OldName, NewName, StringComparison.Ordinal); }
		}

		public ClassRename(ulong categoryID, string oldNamespace, string oldName, string newNamespace, string newName,
			string targetAssembly)
		{
			CategoryID = categoryID;
			OldNamespace = oldNamespace ?? throw new ArgumentNullException(nameof(oldNamespace));
			OldName = oldName ?? throw new ArgumentNullException(nameof(oldName));
			NewNamespace = newNamespace ?? throw new ArgumentNullException(nameof(newNamespace));
			NewName = newName ?? throw new ArgumentNullException(nameof(newName));
			TargetAssembly = targetAssembly ?? throw new ArgumentNullException(nameof(targetAssembly));
		}
	}
}
