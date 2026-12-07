using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal sealed class AidFileParser
	{
		private const byte LineFeed = (byte)'\n';
		private const byte CarriageReturn = (byte)'\r';

		private static readonly UTF8Encoding StrictUtf8 = new(false, true);
		private static readonly IReadOnlyDictionary<ulong, int> NoIDLines = new Dictionary<ulong, int>();

		private static readonly string[] RootKeys =
		{
			AidFileFormat.FormatVersionKey, AidFileFormat.DataGuidKey, AidFileFormat.SettingsKey,
			AidFileFormat.CategoriesKey, AidFileFormat.EntryTombstonesKey, AidFileFormat.CategoryTombstonesKey,
			AidFileFormat.ReservedAliasesKey, AidFileFormat.ReservedClassNamesKey
		};

		private static readonly string[] SettingsKeys =
		{
			AidFileFormat.NamespaceKey, AidFileFormat.TargetAssemblyKey, AidFileFormat.GenerateCodeKey,
			AidFileFormat.IncludeInBuildKey
		};

		private static readonly string[] CategoryKeys =
		{
			AidFileFormat.IDKey, AidFileFormat.ClassKey, AidFileFormat.NamespaceKey, AidFileFormat.ExtensionKey,
			AidFileFormat.DeletedKey, AidFileFormat.ObsoleteClassesKey, AidFileFormat.EntriesKey
		};

		private static readonly string[] ObsoleteClassKeys = { AidFileFormat.NamespaceKey, AidFileFormat.ClassKey };

		private static readonly string[] EntryKeys =
		{
			AidFileFormat.IDKey, AidFileFormat.AliasKey, AidFileFormat.ObsoleteAliasesKey
		};

		private static readonly string[] EntryTombstoneKeys =
		{
			AidFileFormat.IDKey, AidFileFormat.CategoryKey, AidFileFormat.AliasKey, AidFileFormat.AliasReservedKey,
			AidFileFormat.ObsoleteConstantKey
		};

		private static readonly string[] CategoryTombstoneKeys =
		{
			AidFileFormat.IDKey, AidFileFormat.ClassKey, AidFileFormat.NamespaceKey, AidFileFormat.ClassReservedKey,
			AidFileFormat.ObsoleteClassKey
		};

		private static readonly string[] ReservedAliasKeys =
		{
			AidFileFormat.CategoryKey, AidFileFormat.EntryKey, AidFileFormat.AliasKey
		};

		private static readonly string[] ReservedClassNameKeys =
		{
			AidFileFormat.CategoryKey, AidFileFormat.NamespaceKey, AidFileFormat.ClassKey
		};

		private readonly List<AidFileDiagnostic> _diagnostics = new();
		private readonly Dictionary<ulong, int> _declaredIDLines = new();

		private AidFileParser()
		{
		}

		public static AidFileParseResult Parse(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			var parser = new AidFileParser();
			RegistryModel registry = parser.ParseText(text);
			List<AidFileDiagnostic> diagnostics = parser._diagnostics
				.OrderBy(d => d.Line)
				.ThenBy(d => d.Column)
				.ToList();
			if (diagnostics.Count > 0)
			{
				return new AidFileParseResult(null, diagnostics, NoIDLines);
			}

			return new AidFileParseResult(registry, diagnostics, parser._declaredIDLines);
		}

		public static AidFileParseResult Parse(byte[] bytes)
		{
			if (bytes == null)
			{
				throw new ArgumentNullException(nameof(bytes));
			}

			string text;
			try
			{
				text = StrictUtf8.GetString(bytes);
			}
			catch (DecoderFallbackException)
			{
				return new AidFileParseResult(null, new[] { InvalidEncodingDiagnostic(bytes) }, NoIDLines);
			}

			return Parse(text);
		}

		private RegistryModel ParseText(string text)
		{
			if (ReportConflictMarkers(text))
			{
				return null;
			}

			if (!JsonReader.TryRead(text, out JsonValue root, out JsonReadError error))
			{
				Report(AidFileDiagnosticCode.SyntaxError, error.Line, error.Column, error.Message);
				return null;
			}

			if (root.Kind != JsonValueKind.Object)
			{
				var message = "The file must contain a JSON object.";
				Report(AidFileDiagnosticCode.InvalidValue, root.Line, root.Column, message);
				return null;
			}

			if (!TryReadFormatVersion(root))
			{
				return null;
			}

			return ReadRegistry(root);
		}

		private bool ReportConflictMarkers(string text)
		{
			IReadOnlyList<ConflictMarkerLine> markers = ConflictMarkers.Find(text);
			foreach (ConflictMarkerLine marker in markers)
			{
				var format = "Unresolved merge conflict marker '{0}'.";
				Report(AidFileDiagnosticCode.ConflictMarker, marker.Line, 1, Format(format, marker.Marker));
			}

			return markers.Count > 0;
		}

		private bool TryReadFormatVersion(JsonValue root)
		{
			JsonMember member = root.Members.FirstOrDefault(m => m.Name == AidFileFormat.FormatVersionKey);
			if (member == null)
			{
				ReportMissingField(root, AidFileFormat.FormatVersionKey);
				return false;
			}

			JsonValue value = member.Value;
			var styles = NumberStyles.AllowLeadingSign;
			if (value.Kind != JsonValueKind.Number
				|| !int.TryParse(value.Text, styles, CultureInfo.InvariantCulture, out int version))
			{
				ReportInvalidValue(value, "Field '{0}' must be an integer.", AidFileFormat.FormatVersionKey);
				return false;
			}

			if (version == AidFileFormat.CurrentVersion)
			{
				return true;
			}

			string format = version > AidFileFormat.CurrentVersion
				? "Format version {0} is newer than the supported version {1}. Update AID to read this file."
				: "Format version {0} is not supported. The supported version is {1}.";
			string message = Format(format, version, AidFileFormat.CurrentVersion);
			Report(AidFileDiagnosticCode.UnsupportedFormatVersion, value.Line, value.Column, message);
			return false;
		}

		private RegistryModel ReadRegistry(JsonValue root)
		{
			Dictionary<string, JsonValue> fields = ReadFields(root, RootKeys);
			bool isValid = TryReadGuid(fields, AidFileFormat.DataGuidKey, out Guid dataGuid);
			isValid &= TryReadObject(fields, AidFileFormat.SettingsKey, ReadSettings, out RegistrySettings settings);
			isValid &= TryReadArray(fields, AidFileFormat.CategoriesKey, ReadCategory,
				out List<CategoryModel> categories);
			isValid &= TryReadArray(fields, AidFileFormat.EntryTombstonesKey, ReadEntryTombstone,
				out List<EntryTombstoneModel> entryTombstones);
			isValid &= TryReadArray(fields, AidFileFormat.CategoryTombstonesKey, ReadCategoryTombstone,
				out List<CategoryTombstoneModel> categoryTombstones);
			isValid &= TryReadArray(fields, AidFileFormat.ReservedAliasesKey, ReadReservedAlias,
				out List<ReservedAliasModel> reservedAliases);
			isValid &= TryReadArray(fields, AidFileFormat.ReservedClassNamesKey, ReadReservedClassName,
				out List<ReservedClassNameModel> reservedClassNames);
			if (!isValid)
			{
				return null;
			}

			return new RegistryModel(dataGuid, settings, categories, entryTombstones, categoryTombstones,
				reservedAliases, reservedClassNames);
		}

		private RegistrySettings ReadSettings(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, SettingsKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadString(fields, AidFileFormat.NamespaceKey, out string namespaceName);
			isValid &= TryReadString(fields, AidFileFormat.TargetAssemblyKey, out string targetAssembly);
			isValid &= TryReadBool(fields, AidFileFormat.GenerateCodeKey, out bool isCodeGenerationEnabled);
			isValid &= TryReadBool(fields, AidFileFormat.IncludeInBuildKey, out bool isIncludedInBuild);
			if (!isValid)
			{
				return null;
			}

			return new RegistrySettings(namespaceName, targetAssembly, isCodeGenerationEnabled, isIncludedInBuild);
		}

		private CategoryModel ReadCategory(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, CategoryKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadDeclaredID(fields, out ulong id);
			isValid &= TryReadString(fields, AidFileFormat.ClassKey, out string className);
			isValid &= TryReadString(fields, AidFileFormat.NamespaceKey, out string namespaceName);
			isValid &= TryReadBool(fields, AidFileFormat.ExtensionKey, out bool isExtension);
			isValid &= TryReadBool(fields, AidFileFormat.DeletedKey, out bool isDeleted);
			isValid &= TryReadArray(fields, AidFileFormat.ObsoleteClassesKey, ReadObsoleteClass,
				out List<ObsoleteClassModel> obsoleteClasses);
			isValid &= TryReadArray(fields, AidFileFormat.EntriesKey, ReadEntry, out List<EntryModel> entries);
			if (!isValid)
			{
				return null;
			}

			return new CategoryModel(id, className, namespaceName, isExtension, isDeleted, obsoleteClasses, entries);
		}

		private ObsoleteClassModel ReadObsoleteClass(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, ObsoleteClassKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadString(fields, AidFileFormat.NamespaceKey, out string namespaceName);
			isValid &= TryReadString(fields, AidFileFormat.ClassKey, out string className);
			if (!isValid)
			{
				return null;
			}

			return new ObsoleteClassModel(namespaceName, className);
		}

		private EntryModel ReadEntry(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, EntryKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadDeclaredID(fields, out ulong id);
			isValid &= TryReadString(fields, AidFileFormat.AliasKey, out string alias);
			isValid &= TryReadArray(fields, AidFileFormat.ObsoleteAliasesKey, ReadObsoleteAlias,
				out List<string> obsoleteAliases);
			if (!isValid)
			{
				return null;
			}

			return new EntryModel(id, alias, obsoleteAliases);
		}

		private string ReadObsoleteAlias(JsonValue value)
		{
			if (value.Kind != JsonValueKind.String)
			{
				ReportInvalidValue(value, "Items of '{0}' must be strings.", AidFileFormat.ObsoleteAliasesKey);
				return null;
			}

			return value.Text;
		}

		private EntryTombstoneModel ReadEntryTombstone(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, EntryTombstoneKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadDeclaredID(fields, out ulong id);
			isValid &= TryReadID(fields, AidFileFormat.CategoryKey, out ulong categoryID);
			isValid &= TryReadString(fields, AidFileFormat.AliasKey, out string alias);
			isValid &= TryReadBool(fields, AidFileFormat.AliasReservedKey, out bool isAliasReserved);
			isValid &= TryReadBool(fields, AidFileFormat.ObsoleteConstantKey, out bool hasObsoleteConstant);
			if (!isValid)
			{
				return null;
			}

			return new EntryTombstoneModel(id, categoryID, alias, isAliasReserved, hasObsoleteConstant);
		}

		private CategoryTombstoneModel ReadCategoryTombstone(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, CategoryTombstoneKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadDeclaredID(fields, out ulong id);
			isValid &= TryReadString(fields, AidFileFormat.ClassKey, out string className);
			isValid &= TryReadString(fields, AidFileFormat.NamespaceKey, out string namespaceName);
			isValid &= TryReadBool(fields, AidFileFormat.ClassReservedKey, out bool isClassNameReserved);
			isValid &= TryReadBool(fields, AidFileFormat.ObsoleteClassKey, out bool hasObsoleteClass);
			if (!isValid)
			{
				return null;
			}

			return new CategoryTombstoneModel(id, className, namespaceName, isClassNameReserved, hasObsoleteClass);
		}

		private ReservedAliasModel ReadReservedAlias(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, ReservedAliasKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadID(fields, AidFileFormat.CategoryKey, out ulong categoryID);
			isValid &= TryReadID(fields, AidFileFormat.EntryKey, out ulong entryID);
			isValid &= TryReadString(fields, AidFileFormat.AliasKey, out string alias);
			if (!isValid)
			{
				return null;
			}

			return new ReservedAliasModel(categoryID, entryID, alias);
		}

		private ReservedClassNameModel ReadReservedClassName(JsonValue value)
		{
			Dictionary<string, JsonValue> fields = ReadFields(value, ReservedClassNameKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = TryReadID(fields, AidFileFormat.CategoryKey, out ulong categoryID);
			isValid &= TryReadString(fields, AidFileFormat.NamespaceKey, out string namespaceName);
			isValid &= TryReadString(fields, AidFileFormat.ClassKey, out string className);
			if (!isValid)
			{
				return null;
			}

			return new ReservedClassNameModel(categoryID, namespaceName, className);
		}

		private Dictionary<string, JsonValue> ReadFields(JsonValue value, string[] keys)
		{
			if (value.Kind != JsonValueKind.Object)
			{
				Report(AidFileDiagnosticCode.InvalidValue, value.Line, value.Column, "Expected an object.");
				return null;
			}

			var fields = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
			foreach (JsonMember member in value.Members)
			{
				if (Array.IndexOf(keys, member.Name) < 0)
				{
					string message = Format("Unknown field '{0}'.", member.Name);
					Report(AidFileDiagnosticCode.UnknownField, member.Line, member.Column, message);
					continue;
				}

				if (fields.ContainsKey(member.Name))
				{
					string message = Format("Duplicate field '{0}'.", member.Name);
					Report(AidFileDiagnosticCode.DuplicateField, member.Line, member.Column, message);
					continue;
				}

				fields.Add(member.Name, member.Value);
			}

			foreach (string key in keys)
			{
				if (!fields.ContainsKey(key))
				{
					ReportMissingField(value, key);
				}
			}

			return fields;
		}

		private bool TryReadObject<T>(Dictionary<string, JsonValue> fields, string key, Func<JsonValue, T> read,
			out T model) where T : class
		{
			model = null;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			model = read(value);
			return model != null;
		}

		private bool TryReadArray<T>(Dictionary<string, JsonValue> fields, string key, Func<JsonValue, T> readItem,
			out List<T> items) where T : class
		{
			items = null;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			if (value.Kind != JsonValueKind.Array)
			{
				ReportInvalidValue(value, "Field '{0}' must be an array.", key);
				return false;
			}

			var result = new List<T>(value.Items.Count);
			bool isValid = true;
			foreach (JsonValue item in value.Items)
			{
				T model = readItem(item);
				if (model == null)
				{
					isValid = false;
					continue;
				}

				result.Add(model);
			}

			items = result;
			return isValid;
		}

		private bool TryReadString(Dictionary<string, JsonValue> fields, string key, out string text)
		{
			text = null;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			if (value.Kind != JsonValueKind.String)
			{
				ReportInvalidValue(value, "Field '{0}' must be a string.", key);
				return false;
			}

			text = value.Text;
			return true;
		}

		private bool TryReadBool(Dictionary<string, JsonValue> fields, string key, out bool flag)
		{
			flag = false;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			if (value.Kind != JsonValueKind.Boolean)
			{
				ReportInvalidValue(value, "Field '{0}' must be true or false.", key);
				return false;
			}

			flag = value.IsTrue;
			return true;
		}

		private bool TryReadGuid(Dictionary<string, JsonValue> fields, string key, out Guid guid)
		{
			guid = Guid.Empty;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			if (value.Kind != JsonValueKind.String || !Guid.TryParseExact(value.Text, "D", out guid))
			{
				var format = "Field '{0}' must be a GUID in the form 00000000-0000-0000-0000-000000000000.";
				ReportInvalidValue(value, format, key);
				return false;
			}

			return true;
		}

		private bool TryReadID(Dictionary<string, JsonValue> fields, string key, out ulong id)
		{
			id = 0;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			if (value.Kind != JsonValueKind.String || !IsCanonicalDecimal(value.Text)
				|| !ulong.TryParse(value.Text, NumberStyles.None, CultureInfo.InvariantCulture, out id))
			{
				var format = "Field '{0}' must be a decimal ID in a string, without a sign or leading zeros.";
				ReportInvalidValue(value, format, key);
				return false;
			}

			return true;
		}

		private bool TryReadDeclaredID(Dictionary<string, JsonValue> fields, out ulong id)
		{
			if (!TryReadID(fields, AidFileFormat.IDKey, out id))
			{
				return false;
			}

			JsonValue value = fields[AidFileFormat.IDKey];
			if (_declaredIDLines.TryGetValue(id, out int firstLine))
			{
				string message = Format("ID {0} is already used on line {1}.", id, firstLine);
				Report(AidFileDiagnosticCode.DuplicateID, value.Line, value.Column, message);
				return false;
			}

			_declaredIDLines.Add(id, value.Line);
			return true;
		}

		private void ReportMissingField(JsonValue value, string key)
		{
			string message = Format("Missing field '{0}'.", key);
			Report(AidFileDiagnosticCode.MissingField, value.Line, value.Column, message);
		}

		private void ReportInvalidValue(JsonValue value, string format, string key)
		{
			Report(AidFileDiagnosticCode.InvalidValue, value.Line, value.Column, Format(format, key));
		}

		private void Report(AidFileDiagnosticCode code, int line, int column, string message)
		{
			_diagnostics.Add(new AidFileDiagnostic(code, message, line, column));
		}

		private static AidFileDiagnostic InvalidEncodingDiagnostic(byte[] bytes)
		{
			int line = 1;
			int lineStart = 0;
			for (int i = 0; i < bytes.Length; i++)
			{
				byte value = bytes[i];
				if (value != LineFeed && value != CarriageReturn)
				{
					continue;
				}

				if (!IsValidUtf8(bytes, lineStart, i - lineStart))
				{
					break;
				}

				if (value == CarriageReturn && i + 1 < bytes.Length && bytes[i + 1] == LineFeed)
				{
					i++;
				}

				line++;
				lineStart = i + 1;
			}

			var message = "The file is not valid UTF-8 text. Save it in UTF-8 encoding.";
			return new AidFileDiagnostic(AidFileDiagnosticCode.InvalidEncoding, message, line, 1);
		}

		private static bool IsValidUtf8(byte[] bytes, int start, int count)
		{
			try
			{
				StrictUtf8.GetCharCount(bytes, start, count);
				return true;
			}
			catch (DecoderFallbackException)
			{
				return false;
			}
		}

		private static bool IsCanonicalDecimal(string text)
		{
			if (text.Length == 0 || (text.Length > 1 && text[0] == '0'))
			{
				return false;
			}

			foreach (char c in text)
			{
				if (c < '0' || c > '9')
				{
					return false;
				}
			}

			return true;
		}

		private static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}
	}
}
