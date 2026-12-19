using System.Collections;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Text.Models;

/// <summary>
/// Structured document representing a NeoFinder text export import, containing
/// both reconstructed catalog nodes and the execution summary.
/// </summary>
public sealed class NeoFinderTextReportDocument : IReadOnlyList<CatalogItem>
{
    private readonly IReadOnlyList<CatalogItem> rows;

    public NeoFinderTextReportDocument(
        IReadOnlyList<CatalogItem> rows,
        NeoFinderTextImportSummary summary)
    {
        this.rows = rows;
        Summary = summary;
    }

    /// <summary>
    /// Gets the import execution summary.
    /// </summary>
    public NeoFinderTextImportSummary Summary { get; }

    /// <summary>
    /// Gets the reconstructed node dictionaries.
    /// </summary>
    public IReadOnlyList<CatalogItem> Rows => rows;

    public int Count => rows.Count;

    public CatalogItem this[int index] => rows[index];

    public IEnumerator<CatalogItem> GetEnumerator() => rows.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => rows.GetEnumerator();
}
