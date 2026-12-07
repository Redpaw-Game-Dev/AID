using System.Globalization;

namespace LazyRedpaw.AID.Core
{
	internal static class InspectorTexts
	{
		public const string NoneLabel = "None";
		public const string CategoriesGroupLabel = "Categories";

		public static string FormatID(ulong id)
		{
			return id.ToString(CultureInfo.InvariantCulture);
		}

		public static string WithIDLine(string text, ulong id)
		{
			return text + "\nID: " + FormatID(id);
		}

		public static string UnparsedRegistries(int count)
		{
			if (count == 1)
			{
				return "1 registry failed to parse. Its IDs are unknown until it is fixed; the Console lists its "
					+ "errors.";
			}

			return count.ToString(CultureInfo.InvariantCulture) + " registries failed to parse. Their IDs are "
				+ "unknown until they are fixed; the Console lists their errors.";
		}
	}
}
