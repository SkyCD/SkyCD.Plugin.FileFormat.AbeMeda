using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Import;

internal static class AbeMedaImportItems
{
    internal const string SummarySection = "skycd.abemeda_import_summary";

    internal static IEnumerable<CatalogRecord> Create<TSummary>(
        IReadOnlyList<Dictionary<string, object?>> rows, TSummary summary, Dictionary<string, object?> metadata, CancellationToken cancellationToken)
    {
        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var id = (string)(row.GetValueOrDefault("id") ?? row["nodeId"])!;
            var type = (string)(row.GetValueOrDefault("type") ?? row["kind"])!;
            var kind = Enum.Parse<CatalogRecordKind>(type, ignoreCase: true);
            var name = (string)row["name"]!;
            var size = Convert.ToInt64(row.GetValueOrDefault("size") ?? row["sizeBytes"], CultureInfo.InvariantCulture);
            yield return new CatalogRecord(id, name, kind)
            {
                ParentId = row["parentId"] as string,
                Size = size,
                ChildrenCount = Convert.ToInt64(row.GetValueOrDefault("childrenCount"), CultureInfo.InvariantCulture),
                Properties = row.GetValueOrDefault("properties") as IReadOnlyDictionary<string, object?>
                    ?? ReadOnlyDictionary<string, object?>.Empty
            };
        }

        cancellationToken.ThrowIfCancellationRequested();
        metadata[SummarySection] = JsonSerializer.SerializeToElement(summary);
    }
}
