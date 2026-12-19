using System.Collections;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Models;

/// <summary>
/// Structured document for a native abeMeda/NeoFinder import. Rows follow the
/// shared flat contract consumed by the catalog loader
/// (<c>id</c>/<c>name</c>/<c>parentId</c>/<c>type</c>/<c>size</c>/<c>properties</c>).
/// </summary>
public sealed class AbeMedaNativeReportDocument(
    IReadOnlyList<CatalogItem> rows,
    AbeMedaNativeImportSummary summary) : IReadOnlyList<CatalogItem>
{
    public AbeMedaNativeImportSummary Summary { get; } = summary;

    public IReadOnlyList<CatalogItem> Rows { get; } = rows;

    public int Count => Rows.Count;

    public CatalogItem this[int index] => Rows[index];

    public IEnumerator<CatalogItem> GetEnumerator() => Rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => Rows.GetEnumerator();
}
