using System;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	[Serializable]
	internal sealed class AidUndoFile
	{
		[SerializeField] private string _path;
		[SerializeField] private bool _hasBeforeText;
		[SerializeField] private string _beforeText;
		[SerializeField] private string _afterText;
		[SerializeField] private bool _isDeleted;
		[SerializeField] private string _metaText;

		public string Path
		{
			get { return _path; }
		}

		public bool HasBeforeText
		{
			get { return _hasBeforeText; }
		}

		public string BeforeText
		{
			get { return _beforeText; }
		}

		public string AfterText
		{
			get { return _afterText; }
		}

		public bool IsDeleted
		{
			get { return _isDeleted; }
		}

		public bool HasAfterText
		{
			get { return !_isDeleted; }
		}

		public string MetaText
		{
			get { return _metaText ?? string.Empty; }
		}

		private AidUndoFile(string path, bool hasBeforeText, string beforeText, string afterText, bool isDeleted,
			string metaText)
		{
			_path = path ?? throw new ArgumentNullException(nameof(path));
			_hasBeforeText = hasBeforeText;
			_beforeText = beforeText ?? throw new ArgumentNullException(nameof(beforeText));
			_afterText = afterText ?? throw new ArgumentNullException(nameof(afterText));
			_isDeleted = isDeleted;
			_metaText = metaText ?? throw new ArgumentNullException(nameof(metaText));
		}

		public static AidUndoFile Changed(string path, string beforeText, string afterText)
		{
			return new AidUndoFile(path, true, beforeText, afterText, false, string.Empty);
		}

		public static AidUndoFile Created(string path, string afterText)
		{
			return new AidUndoFile(path, false, string.Empty, afterText, false, string.Empty);
		}

		public static AidUndoFile Deleted(string path, string beforeText, string metaText)
		{
			return new AidUndoFile(path, true, beforeText, string.Empty, true, metaText);
		}

		public void ReplaceMetaText(string metaText)
		{
			if (!_isDeleted)
			{
				throw new InvalidOperationException("Only a deleted file keeps the text of its .meta file.");
			}

			_metaText = metaText ?? throw new ArgumentNullException(nameof(metaText));
		}
	}
}
