using System;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCommandResult
	{
		public const int Succeeded = 0;
		public const int Refused = 1;
		public const int InvalidArguments = 2;
		public const int Failed = 3;

		public int ExitCode { get; }
		public string Json { get; }

		public bool IsSucceeded
		{
			get { return ExitCode == Succeeded; }
		}

		public AidCommandResult(int exitCode, string json)
		{
			if (exitCode < Succeeded || exitCode > Failed)
			{
				throw new ArgumentOutOfRangeException(nameof(exitCode));
			}

			ExitCode = exitCode;
			Json = json ?? throw new ArgumentNullException(nameof(json));
		}
	}
}
