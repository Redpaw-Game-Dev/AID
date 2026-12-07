using System;
using System.Collections.Generic;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	[Serializable]
	internal sealed class AidUndoHistory
	{
		public const int MaxDepth = 50;

		[SerializeField] private List<AidUndoRecord> _undoRecords = new();
		[SerializeField] private List<AidUndoRecord> _redoRecords = new();

		public int UndoCount
		{
			get { return _undoRecords.Count; }
		}

		public int RedoCount
		{
			get { return _redoRecords.Count; }
		}

		public AidUndoRecord PeekUndo()
		{
			return Last(_undoRecords);
		}

		public AidUndoRecord PeekRedo()
		{
			return Last(_redoRecords);
		}

		public void Push(AidUndoRecord record)
		{
			if (record == null)
			{
				throw new ArgumentNullException(nameof(record));
			}

			_undoRecords.Add(record);
			_redoRecords.Clear();
			if (_undoRecords.Count > MaxDepth)
			{
				_undoRecords.RemoveRange(0, _undoRecords.Count - MaxDepth);
			}
		}

		public void CompleteUndo()
		{
			Move(_undoRecords, _redoRecords);
		}

		public void CompleteRedo()
		{
			Move(_redoRecords, _undoRecords);
		}

		public void DiscardUndo()
		{
			RemoveLast(_undoRecords);
		}

		public void DiscardRedo()
		{
			RemoveLast(_redoRecords);
		}

		public void Clear()
		{
			_undoRecords.Clear();
			_redoRecords.Clear();
		}

		private static AidUndoRecord Last(List<AidUndoRecord> records)
		{
			return records.Count > 0 ? records[records.Count - 1] : null;
		}

		private static void RemoveLast(List<AidUndoRecord> records)
		{
			if (records.Count == 0)
			{
				throw new InvalidOperationException("There is no record to discard.");
			}

			records.RemoveAt(records.Count - 1);
		}

		private static void Move(List<AidUndoRecord> from, List<AidUndoRecord> to)
		{
			if (from.Count == 0)
			{
				throw new InvalidOperationException("There is no record to move.");
			}

			int last = from.Count - 1;
			to.Add(from[last]);
			from.RemoveAt(last);
		}
	}
}
