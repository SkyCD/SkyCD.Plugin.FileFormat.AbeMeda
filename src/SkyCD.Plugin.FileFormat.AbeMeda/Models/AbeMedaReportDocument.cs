using System.Collections;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Models;

/// <summary>
/// Structured document of an abeMeda XML import: reconstructed catalog rows
/// consumed by the normal catalog loader, plus the import execution summary.
/// </summary>
public sealed class AbeMedaReportDocument(
    IReadOnlyList<CatalogItem> rows,
    AbeMedaImportSummary summary) : IReadOnlyList<CatalogItem>
{
    public AbeMedaImportSummary Summary { get; } = summary;

    public IReadOnlyList<CatalogItem> Rows { get; } = rows;

    public int Count => Rows.Count;

    public CatalogItem this[int index] => Rows[index];

    public IEnumerator<CatalogItem> GetEnumerator() => Rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => Rows.GetEnumerator();
}
