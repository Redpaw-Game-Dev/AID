using System;
using System.Collections.Generic;
using System.Linq;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidRegistryDatabase
	{
		private readonly IAidRegistrySource _source;
		private readonly Dictionary<string, CachedRecord> _cache = new(StringComparer.Ordinal);

		public static AidRegistryDatabase Shared { get; } = new(new AssetDatabaseRegistrySource());

		public AidRegistrySnapshot Snapshot { get; private set; } = AidRegistrySnapshot.Empty;

		public IAidRegistrySource Source
		{
			get { return _source; }
		}

		public event Action<AidRegistrySnapshot> Changed;

		public AidRegistryDatabase(IAidRegistrySource source)
		{
			_source = source ?? throw new ArgumentNullException(nameof(source));
		}

		public void Refresh()
		{
			List<string> paths = _source.FindRegistryPaths()
				.Distinct(StringComparer.Ordinal)
				.OrderBy(p => p, StringComparer.Ordinal)
				.ToList();
			var records = new List<AidRegistryRecord>(paths.Count);
			foreach (string path in paths)
			{
				records.Add(GetRecord(path));
			}

			var livePaths = new HashSet<string>(paths, StringComparer.Ordinal);
			List<string> stalePaths = _cache.Keys.Where(p => !livePaths.Contains(p)).ToList();
			foreach (string stalePath in stalePaths)
			{
				_cache.Remove(stalePath);
			}

			Snapshot = CreateSnapshot(records);
			Changed?.Invoke(Snapshot);
		}

		public void ClearCache()
		{
			_cache.Clear();
		}

		private AidRegistryRecord GetRecord(string path)
		{
			string assetGuid = _source.GetAssetGuid(path);
			string importState = _source.GetImportState(path);
			bool isReadOnly = _source.IsReadOnly(path);
			if (_cache.TryGetValue(path, out CachedRecord cached) && cached.IsCurrent(assetGuid, importState))
			{
				AidRegistryRecord cachedRecord = cached.Record;
				if (cachedRecord.IsReadOnly == isReadOnly)
				{
					return cachedRecord;
				}

				var updated = new AidRegistryRecord(path, assetGuid, cachedRecord.ParseResult, isReadOnly,
					cachedRecord.ContentHash);
				_cache[path] = new CachedRecord(importState, updated);
				return updated;
			}

			byte[] bytes = _source.ReadBytes(path);
			AidFileParseResult parseResult = AidFileParser.Parse(bytes);
			var record = new AidRegistryRecord(path, assetGuid, parseResult, isReadOnly,
				AidRegistryRecord.ComputeHash(bytes));
			_cache[path] = new CachedRecord(importState, record);
			return record;
		}

		private static AidRegistrySnapshot CreateSnapshot(IReadOnlyList<AidRegistryRecord> records)
		{
			var models = new List<RegistryModel>();
			var recordsByModel = new Dictionary<RegistryModel, AidRegistryRecord>();
			foreach (AidRegistryRecord record in records)
			{
				RegistryModel model = record.ParseResult.Registry;
				if (model != null)
				{
					models.Add(model);
					recordsByModel.Add(model, record);
				}
			}

			IReadOnlyList<Diagnostic> diagnostics = RegistryValidator.Validate(models);
			var registryDiagnostics = new List<AidRegistryDiagnostic>(diagnostics.Count);
			foreach (Diagnostic diagnostic in diagnostics)
			{
				registryDiagnostics.Add(new AidRegistryDiagnostic(recordsByModel[diagnostic.Registry], diagnostic));
			}

			return new AidRegistrySnapshot(records, registryDiagnostics);
		}

		private sealed class CachedRecord
		{
			public string ImportState { get; }
			public AidRegistryRecord Record { get; }

			public CachedRecord(string importState, AidRegistryRecord record)
			{
				ImportState = importState;
				Record = record;
			}

			public bool IsCurrent(string assetGuid, string importState)
			{
				return string.Equals(Record.AssetGuid, assetGuid, StringComparison.Ordinal)
					&& string.Equals(ImportState, importState, StringComparison.Ordinal);
			}
		}
	}
}
