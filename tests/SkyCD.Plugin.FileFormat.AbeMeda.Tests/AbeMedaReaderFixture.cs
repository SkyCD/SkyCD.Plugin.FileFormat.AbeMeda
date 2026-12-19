using SkyCD.Testing;
using System.Collections.Generic;
using SkyCD.SDK.Models;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
using SkyCD.Plugin.FileFormat.AbeMeda.Models;
using SkyCD.Plugin.FileFormat.AbeMeda.Native;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Models;
using SkyCD.Plugin.FileFormat.AbeMeda.Text;
using SkyCD.Plugin.FileFormat.AbeMeda.Text.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

internal static class AbeMedaReaderFixture
{
    private static readonly JsonSerializerOptions ReportJson = new()
    {
        PreferredObjectCreationHandling = JsonObjectCreationHandling.Populate
    };

    internal static Task<AbeMedaReadReport<NeoFinderTextImportSummary>> ReadAsync(
        NeoFinderTextPlugin reader, Stream stream, string fileName = "export.txt",
        CancellationToken cancellationToken = default) =>
        ReadAsync<NeoFinderTextImportSummary>(reader, stream, fileName, cancellationToken);

    internal static Task<AbeMedaReadReport<AbeMedaImportSummary>> ReadAsync(
        AbeMedaPlugin reader, Stream stream, string fileName = "report.xml") =>
        ReadAsync<AbeMedaImportSummary>(reader, stream, fileName);

    internal static Task<AbeMedaReadReport<AbeMedaNativeImportSummary>> ReadAsync(
        AbeMedaNativePlugin reader, Stream stream, string fileName = "demo.cdw",
        CancellationToken cancellationToken = default) =>
        ReadAsync<AbeMedaNativeImportSummary>(reader, stream, fileName, cancellationToken);

    internal static async Task<AbeMedaReadReport<TSummary>> ReadAsync<TSummary>(IFileReader reader, string path,
        CancellationToken cancellationToken = default)
    {
        using var catalog = new InMemoryCatalogRepository();
        await reader.ReadAsync(path, catalog, cancellationToken);
        var records = catalog.Items.GetAll();
        var metadata = catalog.Properties;
        var items = await records.ToArrayAsync(cancellationToken);
        var summary = Assert.Single(metadata);
        Assert.Equal("skycd.abemeda_import_summary", summary.Key);
        var report = Assert.IsType<JsonElement>(summary.Value).Deserialize<TSummary>(ReportJson);
        Assert.NotNull(report);
        return new AbeMedaReadReport<TSummary>(items, report);
    }

    private static async Task<AbeMedaReadReport<TSummary>> ReadAsync<TSummary>(IFileReader reader,
        Stream stream, string fileName, CancellationToken cancellationToken = default)
    {
        using var workspace = new TestWorkspace();
        var path = workspace.GetPath(fileName);
        await using (var file = File.Create(path))
        {
            await stream.CopyToAsync(file);
        }

        return await ReadAsync<TSummary>(reader, path, cancellationToken);
    }
}

internal sealed record AbeMedaReadReport<TSummary>(IReadOnlyList<CatalogItem> Rows, TSummary Summary);
