using System;
using System.Security.Cryptography;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidRegistryRecord
	{
		public string AssetPath { get; }
		public string AssetGuid { get; }
		public AidFileParseResult ParseResult { get; }
		public bool IsReadOnly { get; }
		public string ContentHash { get; }

		public AidRegistryRecord(string assetPath, string assetGuid, AidFileParseResult parseResult, bool isReadOnly,
			string contentHash)
		{
			AssetPath = assetPath ?? throw new ArgumentNullException(nameof(assetPath));
			AssetGuid = assetGuid ?? throw new ArgumentNullException(nameof(assetGuid));
			ParseResult = parseResult ?? throw new ArgumentNullException(nameof(parseResult));
			IsReadOnly = isReadOnly;
			ContentHash = contentHash ?? throw new ArgumentNullException(nameof(contentHash));
		}

		public static string ComputeHash(byte[] bytes)
		{
			if (bytes == null)
			{
				throw new ArgumentNullException(nameof(bytes));
			}

			using (SHA256 sha256 = SHA256.Create())
			{
				return Convert.ToBase64String(sha256.ComputeHash(bytes));
			}
		}

		public bool HasContent(byte[] bytes)
		{
			return string.Equals(ContentHash, ComputeHash(bytes), StringComparison.Ordinal);
		}
	}
}
