using System;
using System.Collections.Generic;
using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal sealed class RegistryOperationResult
	{
		public OperationRefusal Refusal { get; }
		public string Message { get; }
		public IReadOnlyList<RegistryChange> Changes { get; }
		public ulong CreatedID { get; }

		public bool IsRefused
		{
			get { return Refusal != OperationRefusal.None; }
		}

		private RegistryOperationResult(OperationRefusal refusal, string message, IEnumerable<RegistryChange> changes,
			ulong createdID)
		{
			Refusal = refusal;
			Message = message;
			Changes = ModelCollections.Copy(changes, nameof(changes));
			CreatedID = createdID;
		}

		public static RegistryOperationResult Refused(OperationRefusal refusal, string format, params object[] args)
		{
			if (refusal == OperationRefusal.None)
			{
				throw new ArgumentException("A refusal needs a reason.", nameof(refusal));
			}

			if (format == null)
			{
				throw new ArgumentNullException(nameof(format));
			}

			string message = string.Format(CultureInfo.InvariantCulture, format, args);
			return new RegistryOperationResult(refusal, message, Array.Empty<RegistryChange>(), 0);
		}

		public static RegistryOperationResult Changed(IEnumerable<RegistryChange> changes, ulong createdID)
		{
			return new RegistryOperationResult(OperationRefusal.None, string.Empty, changes, createdID);
		}
	}
}
