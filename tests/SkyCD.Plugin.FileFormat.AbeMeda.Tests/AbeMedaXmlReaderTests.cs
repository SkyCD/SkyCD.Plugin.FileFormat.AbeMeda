using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.AbeMeda.Models;
using SkyCD.SDK.Capabilities.FileFormats;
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

        var result = await new AbeMedaPlugin().ReadAsync(new FileFormatReadRequest
        {
            Source = source,
            FormatId = "abemeda-xml",
            FileName = "flat.xml",
            SourcePath = "flat.xml"
        });

        Assert.True(result.Success, result.Error);
        var document = Assert.IsType<AbeMedaReportDocument>(result.Payload);
        Assert.Equal("Flat", document.Summary.ImportMode);
        Assert.Equal(1, document.Summary.Volumes);
        Assert.Equal(1, document.Summary.Folders);
        Assert.Equal(1, document.Summary.Files);
        Assert.Equal(3, document.Count);

        AssertRow("volume:Vol", "media", null, 0, hasVolume ? "Volume comment" : null, hasVolume ? "/Vol" : null);
        AssertRow("folder:Vol/A", "folder", "volume:Vol", 0, hasFolder ? "Folder comment" : null, hasFolder ? "/Vol/A" : null);
        AssertRow("file:Vol/A/x.txt", "file", "folder:Vol/A", 123, "File comment", "/Vol/A/x.txt");

        void AssertRow(string id, string type, string? parentId, long size, string? comment, string? path)
        {
            var row = Assert.Single(document.Rows, entry => Equals(entry["id"], id));
            Assert.Equal(type, row["type"]);
            Assert.Equal(parentId, row["parentId"]);
            Assert.Equal(size, row["size"]);
            var properties = Assert.IsType<Dictionary<string, object?>>(row["properties"]);
            Assert.Equal(comment, properties.GetValueOrDefault("Comment"));
            Assert.Equal(path, properties.GetValueOrDefault("OriginalPath"));
        }
    }
}
