using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.AbeMeda.Native;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;
using SkyCD.Plugin.FileFormat.AbeMeda.Text;
using SkyCD.SDK.Capabilities.Catalog;
using Xunit;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class AbeMedaWindowsExportTests
{
    [Fact]
    public async Task ReadXml_UsesItemPathsAndKeepsMetadataOnTheFile()
    {
        const string xml = """
            <?xml version="1.0" encoding="UTF-16"?>
            <abeMedaExport version="7.8.7" catalogs="1" items="99" levels="3">
              <Catalog ID="1">
                <Folder ID="0">
                  <Folder ID="1" />
                  <Item ID="2">
                    <name>Lietuviška knyga &ndash; &aacute;bc &amp; text&apos;s.txt</name>
                    <size>9307</size>
                    <path>Volume\Media</path>
                    <volume>Volume</volume>
                    <crDate>04.03.2018 04:09</crDate>
                    <image>2.jpg</image>
                    <Video><duration>0:00</duration></Video>
                    <Audio><channels>2</channels></Audio>
                  </Item>
                  <Item ID="3">
                    <name><![CDATA[literal &ndash; text.txt]]></name>
                    <size>0</size>
                    <path>Volume\Media</path>
                    <volume>Volume</volume>
                  </Item>
                </Folder>
              </Catalog>
            </abeMedaExport>
            """;
        using var source = Utf16Stream(xml);
        var plugin = new AbeMedaPlugin(new RecordingTranslationRegistry());
        Assert.True(plugin.CanHandleContent(source, "report.xml"));
        var result = await AbeMedaReaderFixture.ReadAsync(plugin, source);

        Assert.Equal("7.8.7", result.Summary.SchemaVersion);
        Assert.Equal(2, result.Summary.Files);
        Assert.Equal(0, result.Summary.SkippedRows);
        Assert.Equal("Volume", Assert.Single(result.Rows, row => row.Kind == CatalogRecordKind.Media).Name);
        var folder = Assert.Single(result.Rows, row => row.Kind == CatalogRecordKind.Folder && row.Id != "library");
        Assert.Single(result.Rows, row => row.Id == "library" && row.ParentId is null);
        Assert.Equal("Media", folder.Name);
        var file = Assert.Single(result.Rows, row => row.Name == "Lietuviška knyga – ábc & text's.txt");
        Assert.Equal(folder.Id, file.ParentId);
        Assert.Equal(9307, file.Size);
        Assert.Equal("2018-03-04T04:09:00.0000000+00:00", file.Properties["Created"]);
        Assert.Equal("true", file.Properties["HasThumbnail"]);
        Assert.Equal("2", file.Properties["AbeMeda.channels"]);
        Assert.Contains(result.Rows, row => row.Name == "literal &ndash; text.txt" && row.Size == 0);
    }

    [Theory]
    [InlineData(',', ".csv", "\"9,307 bytes\"")]
    [InlineData('\t', ".txt", "9,307 bytes")]
    public async Task ReadDelimited_RecognizesWindowsHeaderAndGroupedBytes(char delimiter, string extension, string size)
    {
        // Use the positional Windows header signature and representative sparse cells.
        var header = Enumerable.Range(0, 91).Select(index => $"Column{index}").ToArray();
        header[0] = "Name";
        header[1] = "Size";
        header[2] = "Path";
        header[3] = "Volume";
        header[6] = "Creation Date";
        header[24] = "MP3.Title";
        header[38] = "EXIF.Description";
        header[^1] = "FileCheck";
        var row = new string?[91];
        row[0] = "hash#and&ampersand.txt";
        row[1] = size;
        row[2] = @"Volume\Media";
        row[3] = "Volume";
        row[6] = "04.03.2018 04:09";
        using var source = Utf16Stream($"{string.Join(delimiter, header)}\n{string.Join(delimiter, row)}\n");

        var plugin = new NeoFinderTextPlugin();
        var fileName = $"report{extension}";
        Assert.True(plugin.CanHandleContent(source, fileName));
        var result = await AbeMedaReaderFixture.ReadAsync(plugin, source, fileName);
        Assert.Single(result.Rows, row => row.Id == "library" && row.ParentId is null);
        Assert.All(result.Rows.Where(row => row.Kind == CatalogRecordKind.Media), row => Assert.Equal("library", row.ParentId));
        Assert.Equal(delimiter, result.Summary.DetectedDelimiter);
        Assert.Equal(0, result.Summary.SkippedRecordsCount);
        var file = Assert.Single(result.Rows, item => item.Kind == CatalogRecordKind.File);
        Assert.Equal("hash#and&ampersand.txt", file.Name);
        Assert.Equal("folder:Volume/Media", file.ParentId);
        Assert.Equal(9307, file.Size);
        Assert.Equal("2018-03-04 04:09:00", file.Properties["DateCreated"]);
    }

    [Theory]
    [InlineData("catalog.abeMeda7")]
    [InlineData("catalog.cdw")]
    public async Task ReadNative_RecognizesExtendedSignatureAndSuggestsExport(string fileName)
    {
        var bytes = new byte[128];
        "2DOOWDER"u8.CopyTo(bytes);
        using var source = new MemoryStream(bytes, writable: false);
        var plugin = new AbeMedaNativePlugin();

        Assert.True(plugin.CanHandleContent(source, fileName));
        var failure = await Assert.ThrowsAsync<AbeMedaNativeUnsupportedGenerationException>(
            () => AbeMedaReaderFixture.ReadAsync(plugin, source, fileName));
        Assert.Contains("XML, CSV or tab-separated text", failure.Message);
    }

    private static MemoryStream Utf16Stream(string text) =>
        new([.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(text)], writable: false);
}
