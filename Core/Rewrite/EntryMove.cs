using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class EntryMove
	{
		public ulong EntryID { get; }
		public ulong CategoryID { get; }
		public string Alias { get; }
		public string NewNamespace { get; }
		public string NewClassName { get; }

		public string NewFullName
		{
			get { return NamespaceDeclaration.Combine(NewNamespace, NewClassName); }
		}

		public EntryMove(ulong entryID, ulong categoryID, string alias, string newNamespace, string newClassName)
		{
			EntryID = entryID;
			CategoryID = categoryID;
			Alias = alias ?? throw new ArgumentNullException(nameof(alias));
			NewNamespace = newNamespace ?? throw new ArgumentNullException(nameof(newNamespace));
			NewClassName = newClassName ?? throw new ArgumentNullException(nameof(newClassName));
		}
	}
}
