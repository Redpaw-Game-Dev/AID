using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal static class AidGenFile
	{
		public const string Extension = ".aidgen";
		public const string OutputFolderKey = "outputFolder";

		private const string AsmdefExtension = ".asmdef";
		private const string NewLine = "\n";

		private static readonly string[] Keys = { SettingsFileReader.FormatVersionKey, OutputFolderKey };

		public static string GetPath(string asmdefPath)
		{
			if (asmdefPath == null)
			{
				throw new ArgumentNullException(nameof(asmdefPath));
			}

			if (!asmdefPath.EndsWith(AsmdefExtension, StringComparison.OrdinalIgnoreCase))
			{
				throw new ArgumentException("The path is not an .asmdef file.", nameof(asmdefPath));
			}

			return asmdefPath.Substring(0, asmdefPath.Length - AsmdefExtension.Length) + Extension;
		}

		public static string ResolveOutputFolder(string asmdefPath, string outputFolder)
		{
			if (asmdefPath == null)
			{
				throw new ArgumentNullException(nameof(asmdefPath));
			}

			if (outputFolder == null)
			{
				throw new ArgumentNullException(nameof(outputFolder));
			}

			int separator = asmdefPath.LastIndexOf('/');
			return separator < 0 ? outputFolder : asmdefPath.Substring(0, separator + 1) + outputFolder;
		}

		public static AidGenParseResult Parse(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			var reader = new SettingsFileReader();
			string outputFolder = Read(reader, text);
			return new AidGenParseResult(reader.HasDiagnostics ? null : outputFolder, reader.GetDiagnostics());
		}

		public static string Write(string outputFolder)
		{
			if (outputFolder == null)
			{
				throw new ArgumentNullException(nameof(outputFolder));
			}

			if (!OutputFolderRules.IsValidRelativeFolder(outputFolder))
			{
				throw new ArgumentException("The output folder is not a valid relative folder.", nameof(outputFolder));
			}

			var builder = new StringBuilder();
			builder.Append('{').Append(NewLine);
			builder.Append('\t');
			JsonStringEscaper.AppendQuoted(builder, SettingsFileReader.FormatVersionKey);
			builder.Append(": ").Append(SettingsFileReader.CurrentVersion.ToString(CultureInfo.InvariantCulture));
			builder.Append(',').Append(NewLine);
			builder.Append('\t');
			JsonStringEscaper.AppendQuoted(builder, OutputFolderKey);
			builder.Append(": ");
			JsonStringEscaper.AppendQuoted(builder, outputFolder);
			builder.Append(NewLine);
			builder.Append('}').Append(NewLine);
			return builder.ToString();
		}

		private static string Read(SettingsFileReader reader, string text)
		{
			Dictionary<string, JsonValue> fields = reader.ReadRoot(text, Keys);
			if (fields == null || !reader.TryReadString(fields, OutputFolderKey, out string outputFolder))
			{
				return null;
			}

			if (!OutputFolderRules.IsValidRelativeFolder(outputFolder))
			{
				var format = "Field '{0}' must be a folder relative to the .asmdef folder: not empty, separated by "
					+ "'/', without '.' or '..' segments and without characters that are invalid in paths.";
				reader.ReportInvalidValue(fields[OutputFolderKey], SettingsFileReader.Format(format, OutputFolderKey));
				return null;
			}

			return outputFolder;
		}
	}
}
