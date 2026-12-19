using System;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.AbeMeda.Models;
using SkyCD.Plugin.FileFormat.AbeMeda.Native;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Models;
using SkyCD.Plugin.FileFormat.AbeMeda.Text;
using SkyCD.Plugin.FileFormat.AbeMeda.Text.Models;
using SkyCD.SDK.Capabilities.Catalog;
using Xunit;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class AbeMedaDonatedFixtureTests : IClassFixture<AbeMedaDonatedFixture>
{
    private readonly AbeMedaDonatedFixture fixture;

    public AbeMedaDonatedFixtureTests(AbeMedaDonatedFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ReadDonatedReports_AgreeOnEveryEmittedFile()
    {
        var xmlFile = fixture.GetPath("skycd-export", "skycd-export.xml");
        var csvFile = fixture.GetPath("skycd-export.csv");
        var textFile = fixture.GetPath("skycd-text.txt");
        var xmlReader = new AbeMedaPlugin(new RecordingTranslationService());
        var textReader = new NeoFinderTextPlugin();
        using var xmlStream = File.OpenRead(xmlFile);
        using var csvStream = File.OpenRead(csvFile);
        using var textStream = File.OpenRead(textFile);
        Assert.True(xmlReader.CanHandleContent(xmlStream, xmlFile));
        Assert.True(textReader.CanHandleContent(csvStream, csvFile));
        Assert.True(textReader.CanHandleContent(textStream, textFile));

        var xml = await AbeMedaReaderFixture.ReadAsync<AbeMedaImportSummary>(xmlReader, xmlFile);
        var csv = await AbeMedaReaderFixture.ReadAsync<NeoFinderTextImportSummary>(textReader, csvFile);
        var text = await AbeMedaReaderFixture.ReadAsync<NeoFinderTextImportSummary>(textReader, textFile);
        Assert.Equal("7.8.7", xml.Summary.SchemaVersion);
        Assert.Equal(4709, xml.Summary.Files);
        Assert.Equal(0, xml.Summary.SkippedRows);
        Assert.Equal(4709, csv.Summary.ImportedRecordsCount);
        Assert.Equal(4709, text.Summary.ImportedRecordsCount);
        Assert.Equal(0, csv.Summary.SkippedRecordsCount);
        Assert.Equal(0, text.Summary.SkippedRecordsCount);
        Assert.Equal("UTF-16 LE", csv.Summary.DetectedEncoding);
        Assert.Equal("UTF-16 LE", text.Summary.DetectedEncoding);
        Assert.Equal(91, csv.Summary.DetectedColumns.Count);
        Assert.Equal(91, text.Summary.DetectedColumns.Count);
        Assert.Equal(',', csv.Summary.DetectedDelimiter);
        Assert.Equal('\t', text.Summary.DetectedDelimiter);

        var xmlFiles = Files(xml.Rows);
        Assert.Equal(xmlFiles, Files(csv.Rows));
        Assert.Equal(xmlFiles, Files(text.Rows));
        Assert.Contains(xmlFiles, file => file.Name == "Lietuviška knyga – žąsis ir eglė.txt");
        Assert.Contains(xmlFiles, file => file.Name == "hash#and&ampersand.txt");
        Assert.Contains(xmlFiles, file => file.Name == "quote'name.txt");
        Assert.Contains(xmlFiles, file => file.Name == "Ünïcödé ñame with áccents.dat");
        Assert.Contains(xmlFiles, file => file.Name == "inner_00.txt");
        Assert.Contains(xmlFiles, file => file.Name == "domain_3d_0110.glb" && file.Size == 0);
        Assert.DoesNotContain(xmlFiles, file => file.ParentId?.Contains("level_01", StringComparison.Ordinal) == true);
        Assert.Equal(235, xml.Rows.Count(row => row.Properties.ContainsKey("HasThumbnail")));
        Assert.Equal(4605, xml.Rows.Count(row => row.Properties.ContainsKey("AbeMeda.fileCheck")));
        Assert.Equal(2567, xml.Rows.Count(row => row.Properties.ContainsKey("ExportKind")));
        Assert.Equal(1409, xml.Rows.Count(row => row.Properties.ContainsKey("AbeMeda.ftype")));
        Assert.Equal(1283, xml.Rows.Count(row => row.Properties.ContainsKey("AbeMeda.creator")));
        Assert.Equal("skycd-source", Assert.Single(xml.Rows, row => row.Kind == CatalogItemKind.Media).Name);
    }

    [Fact]
    public async Task ReadDonatedNative_RecognizesTheCatalogAndProvidesFallback()
    {
        var path = fixture.GetPath("skycd-source.abemeda7");
        var plugin = new AbeMedaNativePlugin();
        using var source = File.OpenRead(path);
        Assert.True(plugin.CanHandleContent(source, path));
        var failure = await Assert.ThrowsAsync<AbeMedaNativeUnsupportedGenerationException>(
            () => AbeMedaReaderFixture.ReadAsync<AbeMedaNativeImportSummary>(plugin, path));
        Assert.Contains("XML, CSV or tab-separated text", failure.Message);
    }

    private static (string? ParentId, string Name, long Size)[] Files(
        IReadOnlyList<CatalogItem> rows) =>
        rows.Where(row => row.Kind == CatalogItemKind.File)
            .Select(row => (row.ParentId, row.Name, row.Size))
            .OrderBy(row => row.ParentId, StringComparer.Ordinal)
            .ThenBy(row => row.Name, StringComparer.Ordinal)
            .ToArray();
}
