using System;
using LazyRedpaw.AID.Core;
using UnityEditor;
using UnityEngine.UIElements;

namespace LazyRedpaw.AID.Editor
{
	internal static class AidDiagnosticRow
	{
		public const string UxmlPath = "Packages/com.lazyredpaw.aid/Editor/UI/aid-diagnostic-row.uxml";
		public const string IconName = "aid-diagnostic-row__icon";
		public const string HeaderName = "aid-diagnostic-row__header";
		public const string MessageName = "aid-diagnostic-row__message";
		public const string ClickableModifier = "aid-diagnostic-row--clickable";
		public const string ActionClass = "aid-diagnostic-row__action";
		public const string NewIdentityText = "New identity…";

		private const string ClickTooltip = "Click to select the related item. Double-click to open the file at the "
			+ "line.";
		private const string DuplicateIdentityCode = nameof(DiagnosticCode.DuplicateRegistryGuid);
		private const string NewIdentityTooltip = "Give this registry new IDs and a new identity GUID. Meant for the "
			+ "copy, not the original. Shows what changes and asks first.";

		public static VisualElement Create(WindowDiagnostic diagnostic, Action<WindowDiagnostic> select,
			Action<WindowDiagnostic> open)
		{
			return Create(diagnostic, select, open, null);
		}

		public static VisualElement Create(WindowDiagnostic diagnostic, Action<WindowDiagnostic> select,
			Action<WindowDiagnostic> open, Action<WindowDiagnostic> newIdentity)
		{
			if (diagnostic == null)
			{
				throw new ArgumentNullException(nameof(diagnostic));
			}

			var container = new VisualElement();
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath).CloneTree(container);
			VisualElement row = container[0];
			row.Q<Image>(IconName).image = AidIcons.For(diagnostic.Severity);
			row.Q<Label>(HeaderName).text = Header(diagnostic);
			row.Q<Label>(MessageName).text = diagnostic.Message;
			if (newIdentity != null && IsDuplicateIdentity(diagnostic))
			{
				var button = new Button(() => newIdentity(diagnostic))
				{
					text = NewIdentityText,
					tooltip = NewIdentityTooltip
				};
				button.AddToClassList(ActionClass);
				row.Add(button);
			}

			if (select == null && open == null)
			{
				return row;
			}

			row.AddToClassList(ClickableModifier);
			row.tooltip = ClickTooltip;
			row.RegisterCallback<ClickEvent>(clickEvent =>
			{
				if (clickEvent.clickCount >= 2)
				{
					open?.Invoke(diagnostic);
				}
				else
				{
					select?.Invoke(diagnostic);
				}
			});
			return row;
		}

		public static bool IsDuplicateIdentity(WindowDiagnostic diagnostic)
		{
			if (diagnostic == null)
			{
				throw new ArgumentNullException(nameof(diagnostic));
			}

			return diagnostic.Source == WindowDiagnosticSource.Validator && diagnostic.RegistryPath.Length > 0
				&& string.Equals(diagnostic.Code, DuplicateIdentityCode, StringComparison.Ordinal);
		}

		public static string Header(WindowDiagnostic diagnostic)
		{
			if (diagnostic == null)
			{
				throw new ArgumentNullException(nameof(diagnostic));
			}

			return diagnostic.SeverityText + " · " + diagnostic.SourceText + " · " + diagnostic.LocationText + " · "
				+ diagnostic.Code;
		}
	}
}
