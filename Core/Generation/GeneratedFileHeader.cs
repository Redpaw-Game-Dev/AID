using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class GeneratedFileHeader
	{
		public const string RegistryKey = "AID-Registry:";
		public const string CategoryKey = "AID-Category:";

		private const string CommentPrefix = "//";
		private const char ByteOrderMark = (char)0xFEFF;

		public bool IsAidFile { get; }
		public IReadOnlyList<Guid> RegistryGuids { get; }
		public IReadOnlyList<ulong> CategoryIDs { get; }

		public GeneratedFileHeader(bool isAidFile, IEnumerable<Guid> registryGuids, IEnumerable<ulong> categoryIDs)
		{
			if (registryGuids == null)
			{
				throw new ArgumentNullException(nameof(registryGuids));
			}

			if (categoryIDs == null)
			{
				throw new ArgumentNullException(nameof(categoryIDs));
			}

			IsAidFile = isAidFile;
			RegistryGuids = new ReadOnlyCollection<Guid>(new List<Guid>(registryGuids));
			CategoryIDs = new ReadOnlyCollection<ulong>(new List<ulong>(categoryIDs));
		}

		public static GeneratedFileHeader Read(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			bool isAidFile = false;
			var registryGuids = new List<Guid>();
			var categoryIDs = new List<ulong>();
			int position = text.Length > 0 && text[0] == ByteOrderMark ? 1 : 0;
			while (position < text.Length)
			{
				string line = ReadLine(text, ref position);
				if (ConflictMarkers.IsMarkerLine(line))
				{
					continue;
				}

				string trimmed = line.Trim();
				if (trimmed.Length == 0)
				{
					continue;
				}

				if (!trimmed.StartsWith(CommentPrefix, StringComparison.Ordinal))
				{
					break;
				}

				string content = trimmed.Substring(CommentPrefix.Length).Trim();
				if (TryReadValue(content, RegistryKey, out string registryValue))
				{
					isAidFile = true;
					AddGuid(registryGuids, registryValue);
				}
				else if (TryReadValue(content, CategoryKey, out string categoryValue))
				{
					AddCategoryID(categoryIDs, categoryValue);
				}
			}

			return new GeneratedFileHeader(isAidFile, registryGuids, categoryIDs);
		}

		public bool IsOwnedBy(Guid registryGuid)
		{
			return RegistryGuids.Contains(registryGuid);
		}

		private static string ReadLine(string text, ref int position)
		{
			int start = position;
			while (position < text.Length && text[position] != '\n' && text[position] != '\r')
			{
				position++;
			}

			string line = text.Substring(start, position - start);
			if (position < text.Length && text[position] == '\r')
			{
				position++;
			}

			if (position < text.Length && text[position] == '\n')
			{
				position++;
			}

			return line;
		}

		private static bool TryReadValue(string content, string key, out string value)
		{
			if (!content.StartsWith(key, StringComparison.Ordinal))
			{
				value = null;
				return false;
			}

			value = content.Substring(key.Length).Trim();
			return true;
		}

		private static void AddGuid(List<Guid> guids, string value)
		{
			if (Guid.TryParseExact(value, "D", out Guid guid) && !guids.Contains(guid))
			{
				guids.Add(guid);
			}
		}

		private static void AddCategoryID(List<ulong> categoryIDs, string value)
		{
			if (ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong id)
				&& !categoryIDs.Contains(id))
			{
				categoryIDs.Add(id);
			}
		}
	}
}
