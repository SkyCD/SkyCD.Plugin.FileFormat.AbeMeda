using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.AbeMeda.Native;
using SkyCD.SDK.Capabilities.Catalog;
using Xunit;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class AbeMedaNativeReaderTests
{
    [Fact]
    public async Task ReadAsync_ClassicFixture_StreamsTheVerifiedArtifactHierarchy()
    {
        using var source = AbeMedaNativeFixture.CreateCatalog();
        var report = await AbeMedaReaderFixture.ReadAsync(new AbeMedaNativePlugin(), source);

        Assert.Equal(3, report.Summary.ImportedEntryCount);
        Assert.Equal("Classic", report.Summary.Generation);
        Assert.Equal(1, report.Summary.HandlerCounts["JPEGGKON"]);
        var media = Assert.Single(report.Rows, row => row.Kind == CatalogRecordKind.Media);
        var folder = Assert.Single(report.Rows, row => row.Kind == CatalogRecordKind.Folder && row.Id != "library");
        Assert.Single(report.Rows, row => row.Id == "library" && row.ParentId is null);
        Assert.Equal("library", media.ParentId);
        Assert.Equal("media:demo", media.Id);
        Assert.Equal(media.Id, folder.ParentId);
        Assert.Equal(3, folder.ChildrenCount);
        Assert.All(report.Rows, row =>
        {
            if (row.Kind == CatalogRecordKind.File)
            {
                Assert.Equal(folder.Id, row.ParentId);
            }
        });
    }
}
