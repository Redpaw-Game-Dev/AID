using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidIcons
	{
		private const string WarningIconName = "console.warnicon.sml";
		private const string ErrorIconName = "console.erroricon.sml";
		private const string DeletedIconName = "TreeEditor.Trash";
		private const string ReservedIconName = "console.infoicon.sml";
		private const string FormChangeIconName = "Refresh";

		private static readonly CachedIcon WarningIcon = new(WarningIconName);
		private static readonly CachedIcon ErrorIcon = new(ErrorIconName);
		private static readonly CachedIcon DeletedIcon = new(DeletedIconName);
		private static readonly CachedIcon ReservedIcon = new(ReservedIconName);
		private static readonly CachedIcon FormChangeIcon = new(FormChangeIconName);

		public static Texture Warning
		{
			get { return WarningIcon.Texture; }
		}

		public static Texture Error
		{
			get { return ErrorIcon.Texture; }
		}

		public static Texture Deleted
		{
			get { return DeletedIcon.Texture; }
		}

		public static Texture Reserved
		{
			get { return ReservedIcon.Texture; }
		}

		public static Texture FormChange
		{
			get { return FormChangeIcon.Texture; }
		}

		public static Texture For(DiagnosticSeverity severity)
		{
			return severity == DiagnosticSeverity.Error ? Error : Warning;
		}

		private sealed class CachedIcon
		{
			private readonly string _name;
			private bool _isLoaded;
			private Texture _texture;

			public Texture Texture
			{
				get
				{
					if (!_isLoaded)
					{
						_isLoaded = true;
						_texture = EditorGUIUtility.IconContent(_name).image;
					}

					return _texture;
				}
			}

			public CachedIcon(string name)
			{
				_name = name;
			}
		}
	}
}
