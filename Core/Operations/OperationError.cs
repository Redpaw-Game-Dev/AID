using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class OperationError
	{
		private const string ValidatorSource = "Validator";
		private const string GeneratorSource = "Generator";

		public string Path { get; }
		public string Code { get; }
		public ulong CategoryID { get; }
		public ulong EntryID { get; }
		public string Message { get; }
		public string Key { get; }

		private OperationError(string path, string source, string code, ulong categoryID, ulong entryID,
			string message)
		{
			Path = path ?? throw new ArgumentNullException(nameof(path));
			Code = code;
			CategoryID = categoryID;
			EntryID = entryID;
			Message = message;
			Key = string.Format(CultureInfo.InvariantCulture, "{0}|{1}.{2}|{3}|{4}", path, source, code, categoryID,
				entryID);
		}

		public static OperationError FromValidator(Diagnostic diagnostic, string path)
		{
			if (diagnostic == null)
			{
				throw new ArgumentNullException(nameof(diagnostic));
			}

			return new OperationError(path, ValidatorSource, diagnostic.Code.ToString(), diagnostic.CategoryID,
				diagnostic.EntryID, diagnostic.Message);
		}

		public static OperationError FromGenerator(GenerationDiagnostic diagnostic, string path)
		{
			if (diagnostic == null)
			{
				throw new ArgumentNullException(nameof(diagnostic));
			}

			return new OperationError(path, GeneratorSource, diagnostic.Code.ToString(), diagnostic.CategoryID, 0,
				diagnostic.Message);
		}

		public override string ToString()
		{
			return string.Format(CultureInfo.InvariantCulture, "{0}: {1}: {2}", Path, Code, Message);
		}
	}
}
