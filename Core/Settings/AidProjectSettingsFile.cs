using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal static class AidProjectSettingsFile
	{
		public const string Path = "ProjectSettings/LazyRedpaw.AID.json";
		public const string OutputFoldersKey = "outputFolders";
		public const string AssemblyKey = "assembly";
		public const string FolderKey = "folder";

		private const string NewLine = "\n";

		private static readonly string[] RootKeys = { SettingsFileReader.FormatVersionKey, OutputFoldersKey };
		private static readonly string[] OutputFolderKeys = { AssemblyKey, FolderKey };

		public static AidProjectSettingsParseResult Parse(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			var reader = new SettingsFileReader();
			List<OutputFolderSetting> outputFolders = Read(reader, text);
			return new AidProjectSettingsParseResult(reader.HasDiagnostics ? null : outputFolders,
				reader.GetDiagnostics());
		}

		public static string Write(IEnumerable<OutputFolderSetting> outputFolders)
		{
			if (outputFolders == null)
			{
				throw new ArgumentNullException(nameof(outputFolders));
			}

			List<OutputFolderSetting> sorted = ModelCollections.Copy(outputFolders, nameof(outputFolders))
				.OrderBy(s => s.AssemblyName, StringComparer.Ordinal)
				.ToList();
			Validate(sorted, nameof(outputFolders));
			var builder = new StringBuilder();
			builder.Append('{').Append(NewLine);
			builder.Append('\t');
			JsonStringEscaper.AppendQuoted(builder, SettingsFileReader.FormatVersionKey);
			builder.Append(": ").Append(SettingsFileReader.CurrentVersion.ToString(CultureInfo.InvariantCulture));
			builder.Append(',').Append(NewLine);
			builder.Append('\t');
			JsonStringEscaper.AppendQuoted(builder, OutputFoldersKey);
			builder.Append(": ");
			AppendOutputFolders(builder, sorted);
			builder.Append(NewLine);
			builder.Append('}').Append(NewLine);
			return builder.ToString();
		}

		private static void Validate(List<OutputFolderSetting> sorted, string parameterName)
		{
			for (int i = 0; i < sorted.Count; i++)
			{
				OutputFolderSetting setting = sorted[i];
				if (setting.AssemblyName.Length == 0 || !OutputFolderRules.IsValidProjectFolder(setting.Folder))
				{
					var message = "An output folder setting needs an assembly name and a folder under Assets/.";
					throw new ArgumentException(message, parameterName);
				}

				if (i > 0 && string.Equals(sorted[i - 1].AssemblyName, setting.AssemblyName, StringComparison.Ordinal))
				{
					throw new ArgumentException("An assembly has more than one output folder.", parameterName);
				}
			}
		}

		private static void AppendOutputFolders(StringBuilder builder, IReadOnlyList<OutputFolderSetting> settings)
		{
			if (settings.Count == 0)
			{
				builder.Append("[]");
				return;
			}

			builder.Append('[').Append(NewLine);
			for (int i = 0; i < settings.Count; i++)
			{
				builder.Append("\t\t{");
				JsonStringEscaper.AppendQuoted(builder, AssemblyKey);
				builder.Append(": ");
				JsonStringEscaper.AppendQuoted(builder, settings[i].AssemblyName);
				builder.Append(", ");
				JsonStringEscaper.AppendQuoted(builder, FolderKey);
				builder.Append(": ");
				JsonStringEscaper.AppendQuoted(builder, settings[i].Folder);
				builder.Append('}');
				if (i < settings.Count - 1)
				{
					builder.Append(',');
				}

				builder.Append(NewLine);
			}

			builder.Append("\t]");
		}

		private static List<OutputFolderSetting> Read(SettingsFileReader reader, string text)
		{
			Dictionary<string, JsonValue> fields = reader.ReadRoot(text, RootKeys);
			if (fields == null || !reader.TryReadArray(fields, OutputFoldersKey, out IReadOnlyList<JsonValue> items))
			{
				return null;
			}

			var result = new List<OutputFolderSetting>(items.Count);
			var lines = new Dictionary<string, int>(StringComparer.Ordinal);
			foreach (JsonValue item in items)
			{
				OutputFolderSetting setting = ReadOutputFolder(reader, item);
				if (setting == null)
				{
					continue;
				}

				if (lines.TryGetValue(setting.AssemblyName, out int firstLine))
				{
					var format = "Assembly '{0}' already has an output folder on line {1}.";
					reader.ReportInvalidValue(item, SettingsFileReader.Format(format, setting.AssemblyName, firstLine));
					continue;
				}

				lines.Add(setting.AssemblyName, item.Line);
				result.Add(setting);
			}

			return result;
		}

		private static OutputFolderSetting ReadOutputFolder(SettingsFileReader reader, JsonValue item)
		{
			Dictionary<string, JsonValue> fields = reader.ReadFields(item, OutputFolderKeys);
			if (fields == null)
			{
				return null;
			}

			bool isValid = reader.TryReadString(fields, AssemblyKey, out string assemblyName);
			isValid &= reader.TryReadString(fields, FolderKey, out string folder);
			if (!isValid)
			{
				return null;
			}

			if (assemblyName.Length == 0)
			{
				string message = SettingsFileReader.Format("Field '{0}' must not be empty.", AssemblyKey);
				reader.ReportInvalidValue(fields[AssemblyKey], message);
				return null;
			}

			if (!OutputFolderRules.IsValidProjectFolder(folder))
			{
				var format = "Field '{0}' must be a project folder under Assets/, separated by '/', without '.' or "
					+ "'..' segments and without characters that are invalid in paths.";
				reader.ReportInvalidValue(fields[FolderKey], SettingsFileReader.Format(format, FolderKey));
				return null;
			}

			return new OutputFolderSetting(assemblyName, folder);
		}
	}
}
