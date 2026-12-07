using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidSourceText
	{
		private static readonly byte[] Utf8Bom = { 0xEF, 0xBB, 0xBF };
		private static readonly byte[] Utf16LittleEndianBom = { 0xFF, 0xFE };
		private static readonly byte[] Utf16BigEndianBom = { 0xFE, 0xFF };
		private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);
		private static readonly Encoding StrictUtf16LittleEndian = new UnicodeEncoding(false, false, true);
		private static readonly Encoding StrictUtf16BigEndian = new UnicodeEncoding(true, false, true);

		private readonly Encoding _encoding;
		private readonly byte[] _bom;

		public string Text { get; }

		private AidSourceText(string text, Encoding encoding, byte[] bom)
		{
			Text = text;
			_encoding = encoding;
			_bom = bom;
		}

		public static bool TryDecode(byte[] bytes, out AidSourceText source)
		{
			if (bytes == null)
			{
				throw new ArgumentNullException(nameof(bytes));
			}

			if (StartsWith(bytes, Utf8Bom))
			{
				return TryDecode(bytes, StrictUtf8, Utf8Bom, out source);
			}

			if (StartsWith(bytes, Utf16LittleEndianBom))
			{
				return TryDecode(bytes, StrictUtf16LittleEndian, Utf16LittleEndianBom, out source);
			}

			if (StartsWith(bytes, Utf16BigEndianBom))
			{
				return TryDecode(bytes, StrictUtf16BigEndian, Utf16BigEndianBom, out source);
			}

			return TryDecode(bytes, StrictUtf8, Array.Empty<byte>(), out source);
		}

		public static bool MayContainAny(byte[] bytes, IReadOnlyList<string> names)
		{
			if (bytes == null)
			{
				throw new ArgumentNullException(nameof(bytes));
			}

			if (names == null)
			{
				throw new ArgumentNullException(nameof(names));
			}

			if (names.Any(n => !IsAscii(n)))
			{
				return true;
			}

			string text = DecodeLatin1(bytes);
			return names.Any(n => text.IndexOf(n, StringComparison.Ordinal) >= 0);
		}

		public static string DecodeLatin1(byte[] bytes)
		{
			if (bytes == null)
			{
				throw new ArgumentNullException(nameof(bytes));
			}

			var chars = new char[bytes.Length];
			for (int i = 0; i < bytes.Length; i++)
			{
				chars[i] = (char)bytes[i];
			}

			return new string(chars);
		}

		public byte[] Encode(string text)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			byte[] body = _encoding.GetBytes(text);
			var bytes = new byte[_bom.Length + body.Length];
			Buffer.BlockCopy(_bom, 0, bytes, 0, _bom.Length);
			Buffer.BlockCopy(body, 0, bytes, _bom.Length, body.Length);
			return bytes;
		}

		private static bool TryDecode(byte[] bytes, Encoding encoding, byte[] bom, out AidSourceText source)
		{
			try
			{
				string text = encoding.GetString(bytes, bom.Length, bytes.Length - bom.Length);
				source = new AidSourceText(text, encoding, bom);
				return true;
			}
			catch (DecoderFallbackException)
			{
				source = null;
				return false;
			}
		}

		private static bool IsAscii(string name)
		{
			foreach (char c in name)
			{
				if (c > 0x7F)
				{
					return false;
				}
			}

			return true;
		}

		private static bool StartsWith(byte[] bytes, byte[] prefix)
		{
			if (bytes.Length < prefix.Length)
			{
				return false;
			}

			for (int i = 0; i < prefix.Length; i++)
			{
				if (bytes[i] != prefix[i])
				{
					return false;
				}
			}

			return true;
		}
	}
}
