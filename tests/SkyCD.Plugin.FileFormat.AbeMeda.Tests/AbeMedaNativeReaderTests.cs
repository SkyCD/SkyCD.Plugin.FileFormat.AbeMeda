using System.Threading.Tasks;
using SkyCD.SDK.Models;
using SkyCD.Plugin.FileFormat.AbeMeda.Native;
using SkyCD.SDK.Capabilities.Catalog;
using Xunit;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class AbeMedaNativeReaderTests
{
    [Fact]
    public async Task ReadAsync_ClassicFixture_StreamsUnassociatedArtifactsAtRoot()
    {
        using var source = AbeMedaNativeFixture.CreateCatalog();
        var report = await AbeMedaReaderFixture.ReadAsync(new AbeMedaNativePlugin(), source);

        Assert.Equal(3, report.Summary.ImportedEntryCount);
        Assert.Equal("Classic", report.Summary.Generation);
        Assert.Equal(1, report.Summary.HandlerCounts["JPEGGKON"]);
        Assert.Equal(3, report.Rows.Count);
        Assert.All(report.Rows, row =>
        {
            Assert.Equal(CatalogItemKind.File, row.Kind);
            Assert.Null(row.ParentId);
            Assert.Equal("true", row.Properties["AbeMedaNativeUnassociated"]);
            Assert.Equal("native", row.Properties["AbeMedaNativeSource"]);
        });
    }
}
