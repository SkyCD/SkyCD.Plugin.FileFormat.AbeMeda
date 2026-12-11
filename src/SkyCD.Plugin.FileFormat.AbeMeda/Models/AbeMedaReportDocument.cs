using System.Collections;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Models;

/// <summary>
/// Structured document of an abeMeda XML import: reconstructed catalog rows
/// consumed by the normal catalog loader, plus the import execution summary.
/// </summary>
public sealed class AbeMedaReportDocument(
    IReadOnlyList<CatalogRecord> rows,
    AbeMedaImportSummary summary) : IReadOnlyList<CatalogRecord>
{
    public AbeMedaImportSummary Summary { get; } = summary;

    public IReadOnlyList<CatalogRecord> Rows { get; } = rows;

    public int Count => Rows.Count;

    public CatalogRecord this[int index] => Rows[index];

    public IEnumerator<CatalogRecord> GetEnumerator() => Rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => Rows.GetEnumerator();
}
