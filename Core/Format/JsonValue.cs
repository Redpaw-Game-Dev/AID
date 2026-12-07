using System;
using System.Collections.Generic;

namespace LazyRedpaw.AID.Core
{
	internal sealed class JsonValue
	{
		public JsonValueKind Kind { get; }
		public int Line { get; }
		public int Column { get; }
		public string Text { get; }
		public bool IsTrue { get; }
		public IReadOnlyList<JsonMember> Members { get; }
		public IReadOnlyList<JsonValue> Items { get; }

		private JsonValue(JsonValueKind kind, int line, int column, string text, bool isTrue,
			IEnumerable<JsonMember> members, IEnumerable<JsonValue> items)
		{
			Kind = kind;
			Line = line;
			Column = column;
			Text = text;
			IsTrue = isTrue;
			Members = ModelCollections.Copy(members, nameof(members));
			Items = ModelCollections.Copy(items, nameof(items));
		}

		public static JsonValue CreateObject(IEnumerable<JsonMember> members, int line, int column)
		{
			return new JsonValue(JsonValueKind.Object, line, column, string.Empty, false, members,
				Array.Empty<JsonValue>());
		}

		public static JsonValue CreateArray(IEnumerable<JsonValue> items, int line, int column)
		{
			return new JsonValue(JsonValueKind.Array, line, column, string.Empty, false, Array.Empty<JsonMember>(),
				items);
		}

		public static JsonValue CreateString(string text, int line, int column)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			return new JsonValue(JsonValueKind.String, line, column, text, false, Array.Empty<JsonMember>(),
				Array.Empty<JsonValue>());
		}

		public static JsonValue CreateNumber(string text, int line, int column)
		{
			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			return new JsonValue(JsonValueKind.Number, line, column, text, false, Array.Empty<JsonMember>(),
				Array.Empty<JsonValue>());
		}

		public static JsonValue CreateBoolean(bool isTrue, int line, int column)
		{
			return new JsonValue(JsonValueKind.Boolean, line, column, string.Empty, isTrue, Array.Empty<JsonMember>(),
				Array.Empty<JsonValue>());
		}

		public static JsonValue CreateNull(int line, int column)
		{
			return new JsonValue(JsonValueKind.Null, line, column, string.Empty, false, Array.Empty<JsonMember>(),
				Array.Empty<JsonValue>());
		}
	}
}
