using System;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.AbeMeda.Models;
using SkyCD.SDK.Capabilities.Catalog;
using Xunit;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class AbeMedaXmlReaderTests
{
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    public async Task ReadAsync_FlatFindResults_PreservesOnlyEachRowsOwnMetadata(
        bool hasFolder, bool folderFirst, bool hasVolume)
    {
        const string file = """<File Name="x.txt" Path="/Vol/A/x.txt" Size="123" Comment="File comment"/>""";
        const string folder = """<Folder Name="A" Path="/Vol/A" Comment="Folder comment"/>""";
        const string volume = """<Volume Name="Vol" Path="/Vol" Comment="Volume comment"/>""";
        var rows = hasFolder ? (folderFirst ? folder + file : file + folder) : file;
        var xml = $"<NeoFinder><FindResults>{rows}{(hasVolume ? volume : "")}</FindResults></NeoFinder>";
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));

        var document = await AbeMedaReaderFixture.ReadAsync(new AbeMedaPlugin(new RecordingTranslationService()), source, "flat.xml");
        Assert.Equal("Flat", document.Summary.ImportMode);
        Assert.Equal(1, document.Summary.Volumes);
        Assert.Equal(1, document.Summary.Folders);
        Assert.Equal(1, document.Summary.Files);
        Assert.Equal(3, document.Rows.Count);

        AssertRow("volume:Vol", CatalogItemKind.Media, null, 0, hasVolume ? "Volume comment" : null, hasVolume ? "/Vol" : null);
        AssertRow("folder:Vol/A", CatalogItemKind.Folder, "volume:Vol", 0, hasFolder ? "Folder comment" : null, hasFolder ? "/Vol/A" : null);
        AssertRow("file:Vol/A/x.txt", CatalogItemKind.File, "folder:Vol/A", 123, "File comment", "/Vol/A/x.txt");

        void AssertRow(string id, CatalogItemKind kind, string? parentId, long size, string? comment, string? path)
        {
            var row = Assert.Single(document.Rows, entry => Equals(entry.Id, id));
            Assert.Equal(kind, row.Kind);
            Assert.Equal(parentId, row.ParentId);
            Assert.Equal(size, row.Size);
            var properties = row.Properties;
            Assert.Equal(comment, properties.GetValueOrDefault("Comment"));
            Assert.Equal(path, properties.GetValueOrDefault("OriginalPath"));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadAsync_RootEntriesDoNotAcquireAReportVolume(bool nested)
    {
        var xml = nested
            ? "<AbeMeda><Folder Name=\"Library\"><File Name=\"x.txt\"/></Folder><File Name=\"root.txt\"/></AbeMeda>"
            : "<AbeMeda><FindResults><Folder Name=\"Library\" Path=\"Library\"/><File Name=\"x.txt\" Path=\"Library/x.txt\"/><File Name=\"root.txt\" Path=\"root.txt\"/></FindResults></AbeMeda>";
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        var document = await AbeMedaReaderFixture.ReadAsync(new AbeMedaPlugin(new RecordingTranslationService()), source, "roots.xml");
        Assert.Equal(3, document.Rows.Count);
        var folder = Assert.Single(document.Rows, entry => entry.Name == "Library");
        Assert.Null(folder.ParentId);
        Assert.Equal(CatalogItemKind.Folder, folder.Kind);
        Assert.Contains(document.Rows, entry => entry.Name == "x.txt" && entry.ParentId == folder.Id);
        Assert.Contains(document.Rows, entry => entry.Name == "root.txt" && entry.ParentId is null);
        Assert.DoesNotContain(document.Rows, entry => entry.Kind == CatalogItemKind.Media);
        Assert.Equal(0, document.Summary.Volumes);
    }

    [Fact]
    public async Task ReadAsync_NestedFixture_PreservesDistinctPathsAndUnicodeMetadata()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "AbeMeda", "nested-two-volumes.xml");
        var report = await AbeMedaReaderFixture.ReadAsync<AbeMedaImportSummary>(new AbeMedaPlugin(new RecordingTranslationService()), path);

        Assert.Equal(2, report.Summary.Volumes);
        Assert.Equal("6.2", report.Summary.SchemaVersion);
        Assert.Equal(2, report.Rows.Count(row => row.Name == "readme.txt"));
        var music = Assert.Single(report.Rows, row => row.Id == "file:Backup 2024/Musik/Grüße.mp3");
        Assert.Equal("folder:Backup 2024/Musik", music.ParentId);
        Assert.Equal(4500000L, music.Size);
        Assert.Equal("Künstler", music.Properties["AbeMeda.File.Artist"]);
    }
}
