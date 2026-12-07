using System;
using System.Collections.Generic;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal static class AsmdefFile
	{
		public const string NameKey = "name";
		public const string ReferencesKey = "references";
		public const string IncludePlatformsKey = "includePlatforms";
		public const string RootNamespaceKey = "rootNamespace";
		public const string AutoReferencedKey = "autoReferenced";

		public static AsmdefFileData Parse(string path, string guid, string text)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			if (guid == null)
			{
				throw new ArgumentNullException(nameof(guid));
			}

			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			if (!JsonReader.TryRead(text, out JsonValue root, out _) || root.Kind != JsonValueKind.Object)
			{
				return null;
			}

			string name = ReadString(root, NameKey);
			if (name.Length == 0)
			{
				return null;
			}

			return new AsmdefFileData(path, guid, name, ReadStrings(root, ReferencesKey),
				ReadStrings(root, IncludePlatformsKey), ReadString(root, RootNamespaceKey),
				ReadBool(root, AutoReferencedKey, true));
		}

		private static JsonValue Find(JsonValue root, string key)
		{
			return root.Members.FirstOrDefault(m => m.Name == key)?.Value;
		}

		private static string ReadString(JsonValue root, string key)
		{
			JsonValue value = Find(root, key);
			return value != null && value.Kind == JsonValueKind.String ? value.Text : string.Empty;
		}

		private static IEnumerable<string> ReadStrings(JsonValue root, string key)
		{
			JsonValue value = Find(root, key);
			if (value == null || value.Kind != JsonValueKind.Array)
			{
				return Array.Empty<string>();
			}

			return value.Items
				.Where(i => i.Kind == JsonValueKind.String && i.Text.Length > 0)
				.Select(i => i.Text)
				.ToList();
		}

		private static bool ReadBool(JsonValue root, string key, bool defaultValue)
		{
			JsonValue value = Find(root, key);
			return value != null && value.Kind == JsonValueKind.Boolean ? value.IsTrue : defaultValue;
		}
	}
}
