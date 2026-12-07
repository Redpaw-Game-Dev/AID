using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class JsonMember
	{
		public string Name { get; }
		public int Line { get; }
		public int Column { get; }
		public JsonValue Value { get; }

		public JsonMember(string name, int line, int column, JsonValue value)
		{
			Name = name ?? throw new ArgumentNullException(nameof(name));
			Line = line;
			Column = column;
			Value = value ?? throw new ArgumentNullException(nameof(value));
		}
	}
}
