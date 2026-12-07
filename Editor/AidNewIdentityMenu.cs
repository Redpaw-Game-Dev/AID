using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LazyRedpaw.AID.Core;
using UnityEditor;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidNewIdentityMenu
	{
		private const string MenuPath = "Assets/AID/New Identity";
		private const string DialogTitle = "New Identity";
		private const string ConfirmButton = "Give New Identity";
		private const string CancelButton = "Cancel";
		private const string Explanation = "Every ID of the registry changes: its categories and entries get new IDs "
			+ "and the registry gets a new identity GUID. Data that stores the old IDs no longer finds them.\n\n"
			+ "The history of the registry is removed: obsolete classes and aliases, deleted entries and categories, "
			+ "reserved names and deleted extensions.\n\n"
			+ "Use this command on a copy of a registry, not on the original.";
		private const string RegistryErrorsHeader = "\n\nErrors the registry will have afterwards:";
		private const string OtherErrorsHeader = "\n\nNew errors in other registries:";

		public static bool CanGiveNewIdentity(AidRegistrySnapshot snapshot, string path)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			AidRegistryRecord record = snapshot.Records
				.FirstOrDefault(r => string.Equals(r.AssetPath, path, StringComparison.Ordinal));
			return record != null && record.ParseResult.IsValid && !record.IsReadOnly;
		}

		public static string FormatConfirmation(string path, AidOperationResult preview)
		{
			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			if (preview == null)
			{
				throw new ArgumentNullException(nameof(preview));
			}

			var builder = new StringBuilder();
			builder.Append("Give ").Append(path).Append(" a new identity?\n\n").Append(Explanation);
			IReadOnlyList<OperationError> errors = preview.ErrorsOf(path);
			if (errors.Count > 0)
			{
				builder.Append(RegistryErrorsHeader);
				foreach (OperationError error in errors)
				{
					builder.Append("\n- ").Append(error.Code).Append(": ").Append(error.Message);
				}
			}

			IReadOnlyList<OperationError> otherErrors = preview.NewErrors
				.Where(e => !string.Equals(e.Path, path, StringComparison.Ordinal))
				.ToList();
			if (otherErrors.Count > 0)
			{
				builder.Append(OtherErrorsHeader);
				foreach (OperationError error in otherErrors)
				{
					builder.Append("\n- ").Append(error.ToString());
				}
			}

			return builder.ToString();
		}

		public static AidOperationResult ConfirmAndApply(AidOperations operations, string path)
		{
			if (operations == null)
			{
				throw new ArgumentNullException(nameof(operations));
			}

			if (path == null)
			{
				throw new ArgumentNullException(nameof(path));
			}

			AidOperationResult preview = operations.PreviewNewIdentity(path);
			if (!preview.IsAccepted)
			{
				return preview;
			}

			if (!AidDialogs.Current.Confirm(DialogTitle, FormatConfirmation(path, preview), ConfirmButton,
				CancelButton))
			{
				return null;
			}

			return operations.ApplyPreview(preview.Preview);
		}

		[MenuItem(MenuPath)]
		private static void GiveNewIdentity()
		{
			string path = GetSelectedRegistryPath();
			if (path == null)
			{
				return;
			}

			AidOperationResult result = ConfirmAndApply(AidOperations.Shared, path);
			if (result != null && !result.IsApplied)
			{
				AidDialogs.Current.Inform(DialogTitle, result.Message, "OK");
			}
		}

		[MenuItem(MenuPath, true)]
		private static bool CanGiveNewIdentity()
		{
			string path = GetSelectedRegistryPath();
			return path != null && CanGiveNewIdentity(AidRegistryDatabase.Shared.Snapshot, path);
		}

		private static string GetSelectedRegistryPath()
		{
			string[] guids = Selection.assetGUIDs;
			if (guids.Length != 1)
			{
				return null;
			}

			string path = AssetDatabase.GUIDToAssetPath(guids[0]);
			return AssetDatabaseRegistrySource.IsRegistryPath(path) ? path : null;
		}
	}
}
