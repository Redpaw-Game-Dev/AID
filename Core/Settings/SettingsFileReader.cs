using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LazyRedpaw.AID.Core
{
	internal sealed class SettingsFileReader
	{
		public const int CurrentVersion = 1;
		public const string FormatVersionKey = "formatVersion";

		private readonly List<AidFileDiagnostic> _diagnostics = new();

		public bool HasDiagnostics
		{
			get { return _diagnostics.Count > 0; }
		}

		public IReadOnlyList<AidFileDiagnostic> GetDiagnostics()
		{
			return _diagnostics
				.OrderBy(d => d.Line)
				.ThenBy(d => d.Column)
				.ToList();
		}

		public Dictionary<string, JsonValue> ReadRoot(string text, string[] keys)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			if (keys == null)
			{
				throw new ArgumentNullException(nameof(keys));
			}

			IReadOnlyList<ConflictMarkerLine> markers = ConflictMarkers.Find(text);
			foreach (ConflictMarkerLine marker in markers)
			{
				var format = "Unresolved merge conflict marker '{0}'.";
				Report(AidFileDiagnosticCode.ConflictMarker, marker.Line, 1, Format(format, marker.Marker));
			}

			if (markers.Count > 0)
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

			if (!IsCurrentVersion(root))
			{
				return null;
			}

			return ReadFields(root, keys);
		}

		public Dictionary<string, JsonValue> ReadFields(JsonValue value, string[] keys)
		{
			if (value == null)
			{
				throw new ArgumentNullException(nameof(value));
			}

			if (keys == null)
			{
				throw new ArgumentNullException(nameof(keys));
			}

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
					string message = Format("Missing field '{0}'.", key);
					Report(AidFileDiagnosticCode.MissingField, value.Line, value.Column, message);
				}
			}

			return fields;
		}

		public bool TryReadString(Dictionary<string, JsonValue> fields, string key, out string text)
		{
			if (fields == null)
			{
				throw new ArgumentNullException(nameof(fields));
			}

			text = null;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			if (value.Kind != JsonValueKind.String)
			{
				ReportInvalidValue(value, Format("Field '{0}' must be a string.", key));
				return false;
			}

			text = value.Text;
			return true;
		}

		public bool TryReadArray(Dictionary<string, JsonValue> fields, string key, out IReadOnlyList<JsonValue> items)
		{
			if (fields == null)
			{
				throw new ArgumentNullException(nameof(fields));
			}

			items = null;
			if (!fields.TryGetValue(key, out JsonValue value))
			{
				return false;
			}

			if (value.Kind != JsonValueKind.Array)
			{
				ReportInvalidValue(value, Format("Field '{0}' must be an array.", key));
				return false;
			}

			items = value.Items;
			return true;
		}

		public void ReportInvalidValue(JsonValue value, string message)
		{
			if (value == null)
			{
				throw new ArgumentNullException(nameof(value));
			}

			Report(AidFileDiagnosticCode.InvalidValue, value.Line, value.Column, message);
		}

		public static string Format(string format, params object[] args)
		{
			return string.Format(CultureInfo.InvariantCulture, format, args);
		}

		private bool IsCurrentVersion(JsonValue root)
		{
			JsonMember member = root.Members.FirstOrDefault(m => m.Name == FormatVersionKey);
			if (member == null)
			{
				string message = Format("Missing field '{0}'.", FormatVersionKey);
				Report(AidFileDiagnosticCode.MissingField, root.Line, root.Column, message);
				return false;
			}

			JsonValue value = member.Value;
			var styles = NumberStyles.AllowLeadingSign;
			if (value.Kind != JsonValueKind.Number
				|| !int.TryParse(value.Text, styles, CultureInfo.InvariantCulture, out int version))
			{
				ReportInvalidValue(value, Format("Field '{0}' must be an integer.", FormatVersionKey));
				return false;
			}

			if (version == CurrentVersion)
			{
				return true;
			}

			string format = version > CurrentVersion
				? "Format version {0} is newer than the supported version {1}. Update AID to read this file."
				: "Format version {0} is not supported. The supported version is {1}.";
			string versionMessage = Format(format, version, CurrentVersion);
			Report(AidFileDiagnosticCode.UnsupportedFormatVersion, value.Line, value.Column, versionMessage);
			return false;
		}

		private void Report(AidFileDiagnosticCode code, int line, int column, string message)
		{
			_diagnostics.Add(new AidFileDiagnostic(code, message, line, column));
		}
	}
}
