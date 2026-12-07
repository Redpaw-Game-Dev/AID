using System;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class NameCheck
	{
		public static readonly NameCheck Valid = new(NameCheckState.Valid, string.Empty, false);
		public static readonly NameCheck Unchanged = new(NameCheckState.Unchanged, string.Empty, false);

		public NameCheckState State { get; }
		public string Message { get; }
		public bool IsFormChange { get; }

		public bool CanApply
		{
			get { return State == NameCheckState.Valid || State == NameCheckState.Warning; }
		}

		public bool NeedsConfirmation
		{
			get { return State == NameCheckState.Reserved || State == NameCheckState.FormChange; }
		}

		private NameCheck(NameCheckState state, string message, bool isFormChange)
		{
			State = state;
			Message = message;
			IsFormChange = isFormChange;
		}

		public static NameCheck Error(string format, params object[] args)
		{
			return Create(NameCheckState.Error, format, args);
		}

		public static NameCheck Warning(string format, params object[] args)
		{
			return Create(NameCheckState.Warning, format, args);
		}

		public static NameCheck Reserved(string format, params object[] args)
		{
			return Create(NameCheckState.Reserved, format, args);
		}

		public static NameCheck FormChange(string format, params object[] args)
		{
			return Create(NameCheckState.FormChange, format, args);
		}

		public NameCheck WithFormChange(NameCheck formChange)
		{
			if (formChange == null)
			{
				throw new ArgumentNullException(nameof(formChange));
			}

			if (State != NameCheckState.Reserved || !formChange.IsFormChange)
			{
				throw new InvalidOperationException("Only a reserved name can also change the form.");
			}

			return new NameCheck(State, Message + " " + formChange.Message, true);
		}

		private static NameCheck Create(NameCheckState state, string format, object[] args)
		{
			if (format == null)
			{
				throw new ArgumentNullException(nameof(format));
			}

			return new NameCheck(state, string.Format(CultureInfo.InvariantCulture, format, args),
				state == NameCheckState.FormChange);
		}
	}
}
