using System;
using System.Collections.Generic;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	[Serializable]
	internal sealed class AidUndoRecord
	{
		[SerializeField] private string _label;
		[SerializeField] private List<AidUndoFile> _files;

		public string Label
		{
			get { return _label; }
		}

		public IReadOnlyList<AidUndoFile> Files
		{
			get { return _files; }
		}

		public AidUndoRecord(string label, IEnumerable<AidUndoFile> files)
		{
			_label = label ?? throw new ArgumentNullException(nameof(label));
			if (files == null)
			{
				throw new ArgumentNullException(nameof(files));
			}

			_files = new List<AidUndoFile>(files);
			if (_files.Contains(null))
			{
				throw new ArgumentException("The collection contains null.", nameof(files));
			}
		}
	}
}
