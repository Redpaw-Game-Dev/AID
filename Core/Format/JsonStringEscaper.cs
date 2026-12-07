using System;
using System.Globalization;
using System.Text;

namespace LazyRedpaw.AID.Core
{
	internal static class JsonStringEscaper
	{
		public static void AppendQuoted(StringBuilder builder, string value)
		{
			if (builder == null)
			{
				throw new ArgumentNullException(nameof(builder));
			}

			if (value == null)
			{
				throw new ArgumentNullException(nameof(value));
			}

			builder.Append('"');
			for (int i = 0; i < value.Length; i++)
			{
				char c = value[i];
				switch (c)
				{
					case '"':
						builder.Append("\\\"");
						break;
					case '\\':
						builder.Append("\\\\");
						break;
					case '\b':
						builder.Append("\\b");
						break;
					case '\f':
						builder.Append("\\f");
						break;
					case '\n':
						builder.Append("\\n");
						break;
					case '\r':
						builder.Append("\\r");
						break;
					case '\t':
						builder.Append("\\t");
						break;
					default:
						if (c < ' ' || IsLoneSurrogate(value, i))
						{
							builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
						}
						else
						{
							builder.Append(c);
						}

						break;
				}
			}

			builder.Append('"');
		}

		private static bool IsLoneSurrogate(string value, int index)
		{
			char c = value[index];
			if (char.IsHighSurrogate(c))
			{
				return index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]);
			}

			if (char.IsLowSurrogate(c))
			{
				return index == 0 || !char.IsHighSurrogate(value[index - 1]);
			}

			return false;
		}
	}
}
