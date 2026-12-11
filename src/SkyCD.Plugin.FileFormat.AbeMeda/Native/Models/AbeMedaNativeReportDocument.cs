using System.Collections;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Models;

/// <summary>
/// Structured document for a native abeMeda/NeoFinder import. Rows follow the
/// shared flat contract consumed by the catalog loader
/// (<c>id</c>/<c>name</c>/<c>parentId</c>/<c>type</c>/<c>size</c>/<c>properties</c>).
/// </summary>
public sealed class AbeMedaNativeReportDocument(
    IReadOnlyList<CatalogRecord> rows,
    AbeMedaNativeImportSummary summary) : IReadOnlyList<CatalogRecord>
{
    public AbeMedaNativeImportSummary Summary { get; } = summary;

    public IReadOnlyList<CatalogRecord> Rows { get; } = rows;

    public int Count => Rows.Count;

    public CatalogRecord this[int index] => Rows[index];

    public IEnumerator<CatalogRecord> GetEnumerator() => Rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => Rows.GetEnumerator();
}
