using System;

namespace LazyRedpaw.AID.Core
{
	internal sealed class ValueDescription
	{
		public ValueState State { get; }
		public string Text { get; }
		public string Tooltip { get; }

		public bool HasWarning
		{
			get
			{
				return State == ValueState.WrongCategory || State == ValueState.NotAnEntry
					|| State == ValueState.NotACategory || State == ValueState.Deleted || State == ValueState.Unknown;
			}
		}

		public bool HasError
		{
			get { return State == ValueState.InvalidField; }
		}

		public ValueDescription(ValueState state, string text, string tooltip)
		{
			State = state;
			Text = text ?? throw new ArgumentNullException(nameof(text));
			Tooltip = tooltip ?? throw new ArgumentNullException(nameof(tooltip));
		}
	}
}
