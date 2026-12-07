using System.IO;
using LazyRedpaw.AID.Core;
using UnityEditor.AssetImporters;

namespace LazyRedpaw.AID.Editor
{
	[ScriptedImporter(1, "aid")]
	internal sealed class AidImporter : ScriptedImporter
	{
		private const string RegistryIdentifier = "registry";

		public override void OnImportAsset(AssetImportContext ctx)
		{
			byte[] bytes = File.ReadAllBytes(Path.GetFullPath(ctx.assetPath));
			AidImportResult result = AidImport.Read(bytes);
			string name = Path.GetFileNameWithoutExtension(ctx.assetPath);
			AidRegistry registry = AidImport.CreateRegistry(result, name);
			foreach (AidFileDiagnostic diagnostic in result.Diagnostics)
			{
				ctx.LogImportError(AidImport.FormatDiagnostic(ctx.assetPath, diagnostic), registry);
			}

			ctx.AddObjectToAsset(RegistryIdentifier, registry);
			ctx.SetMainObject(registry);
		}
	}
}
