using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CodeClassTable
	{
		private const int MaxBaseDepth = 32;

		private readonly Dictionary<string, CodeClass> _classes = new(StringComparer.Ordinal);
		private readonly List<CodeClass> _ordered = new();

		public IReadOnlyList<CodeClass> Classes
		{
			get { return _ordered; }
		}

		public CodeClassTable(IEnumerable<GeneratedClass> generatedClasses)
		{
			if (generatedClasses == null)
			{
				throw new ArgumentNullException(nameof(generatedClasses));
			}

			foreach (GeneratedClass generatedClass in generatedClasses)
			{
				if (generatedClass == null)
				{
					throw new ArgumentException("The collection contains null.", nameof(generatedClasses));
				}

				Add(generatedClass);
			}
		}

		public bool TryGet(string fullName, out CodeClass codeClass)
		{
			if (fullName == null)
			{
				throw new ArgumentNullException(nameof(fullName));
			}

			return _classes.TryGetValue(fullName, out codeClass);
		}

		public bool TryLookup(CodeClass codeClass, string member, out ulong id)
		{
			if (codeClass == null)
			{
				throw new ArgumentNullException(nameof(codeClass));
			}

			if (member == null)
			{
				throw new ArgumentNullException(nameof(member));
			}

			CodeClass current = codeClass;
			for (int depth = 0; current != null && depth < MaxBaseDepth; depth++)
			{
				if (current.DeclaresConstant(member))
				{
					return current.TryGetConstant(member, out id);
				}

				_classes.TryGetValue(current.BaseFullName, out current);
			}

			id = 0;
			return false;
		}

		public bool MayFind(CodeClass codeClass, string member, ulong id)
		{
			if (codeClass == null)
			{
				throw new ArgumentNullException(nameof(codeClass));
			}

			if (member == null)
			{
				throw new ArgumentNullException(nameof(member));
			}

			CodeClass current = codeClass;
			for (int depth = 0; current != null && depth < MaxBaseDepth; depth++)
			{
				if (current.DeclaresConstant(member))
				{
					return current.HasConflict(member)
						|| (current.TryGetConstant(member, out ulong found) && found == id);
				}

				_classes.TryGetValue(current.BaseFullName, out current);
			}

			return false;
		}

		private void Add(GeneratedClass generatedClass)
		{
			List<KeyValuePair<string, ulong>> constants = CollectConstants(generatedClass);
			CodeClass main = GetOrAdd(generatedClass.Namespace, generatedClass.ClassName);
			if (generatedClass.IsDerived && generatedClass.BaseClassName.Length > 0)
			{
				main.SetBase(NamespaceDeclaration.Combine(generatedClass.Namespace, generatedClass.BaseClassName));
			}

			AddConstants(main, constants);
			IEnumerable<ObsoleteClassModel> obsoleteClasses = generatedClass.ObsoleteClasses
				.Concat(generatedClass.ObsoleteParts);
			foreach (ObsoleteClassModel obsoleteClass in obsoleteClasses)
			{
				CodeClass obsolete = GetOrAdd(obsoleteClass.Namespace, obsoleteClass.ClassName);
				obsolete.SetBase(main.FullName);
				AddConstants(obsolete, constants);
			}
		}

		private CodeClass GetOrAdd(string namespaceName, string name)
		{
			string fullName = NamespaceDeclaration.Combine(namespaceName, name);
			if (!_classes.TryGetValue(fullName, out CodeClass codeClass))
			{
				codeClass = new CodeClass(namespaceName, name);
				_classes.Add(fullName, codeClass);
				_ordered.Add(codeClass);
			}

			return codeClass;
		}

		private static void AddConstants(CodeClass codeClass, List<KeyValuePair<string, ulong>> constants)
		{
			foreach (KeyValuePair<string, ulong> constant in constants)
			{
				codeClass.AddConstant(constant.Key, constant.Value);
			}
		}

		private static List<KeyValuePair<string, ulong>> CollectConstants(GeneratedClass generatedClass)
		{
			var constants = new List<KeyValuePair<string, ulong>>();
			if (generatedClass.Kind == GeneratedClassKind.BaseCategory)
			{
				constants.Add(new KeyValuePair<string, ulong>(ReservedMemberNames.CategoryID,
					generatedClass.CategoryID));
			}

			foreach (EntryModel entry in generatedClass.Entries)
			{
				constants.Add(new KeyValuePair<string, ulong>(entry.Alias, entry.ID));
				foreach (string obsoleteAlias in entry.ObsoleteAliases)
				{
					constants.Add(new KeyValuePair<string, ulong>(obsoleteAlias, entry.ID));
				}
			}

			foreach (EntryTombstoneModel tombstone in generatedClass.DeletedEntries)
			{
				constants.Add(new KeyValuePair<string, ulong>(tombstone.Alias, tombstone.ID));
			}

			return constants;
		}
	}
}
