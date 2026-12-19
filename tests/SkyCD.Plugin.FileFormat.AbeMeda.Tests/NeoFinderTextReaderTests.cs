using System;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.Plugin.FileFormat.AbeMeda.Text;
using SkyCD.Plugin.FileFormat.AbeMeda.Text.Import;
using SkyCD.Plugin.FileFormat.AbeMeda.Text.Models;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class NeoFinderTextReaderTests
{
    private readonly NeoFinderTextPlugin plugin = new();

    [Fact]
    public async Task ReadAsync_WithStandardExport_BuildsHierarchy()
    {
        using var stream = NeoFinderTextFixture.CreateStandardExport();
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream);
        Assert.True(document.Rows.Count >= 5);

        var rows = document.Rows.ToList();
        Assert.Contains(rows, r => r.Kind == CatalogItemKind.Media);
        Assert.Contains(rows, r => r.Name == "readme.txt");
        Assert.Contains(rows, r => r.Name == "crème brûlée.txt");
        Assert.Equal(4, document.Summary.ImportedRecordsCount);
        Assert.False(document.Summary.IsPartialReport);
        Assert.Equal('\t', document.Summary.DetectedDelimiter);
        Assert.Contains("Where", document.Summary.DetectedColumns);
    }

    [Fact]
    public async Task ReadAsync_WithMultilineCommentAndBlankRows_PreservesComment()
    {
        const string text = " \r\nName,Where,Comments,\"Ignored;Column;Header\"\r\n"
            + "note.txt,Disk:Docs:,\"First, \"\"quoted\"\" line\r\nSecond line\",ignored\r\n"
            + "  \r\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        Assert.True(plugin.CanHandleContent(stream));
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream);
        Assert.Equal(',', document.Summary.DetectedDelimiter);
        Assert.Equal(1, document.Summary.ImportedRecordsCount);
        var row = Assert.Single(document.Rows, item => item.Name == "note.txt");
        var properties = row.Properties;
        Assert.Equal("First, \"quoted\" line\nSecond line", properties["Comments"]);
    }

    [Fact]
    public async Task ReadAsync_WithPipeDelimitedNeoFinderHeader_DetectsAndImports()
    {
        const string text = "Name|Where|Comments\n"
            + "note.txt|Disk:Docs:|Example report\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        Assert.True(plugin.CanHandleContent(stream));
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream);
        Assert.Equal('|', document.Summary.DetectedDelimiter);
        Assert.Contains(document.Rows, row => row.Name == "note.txt");
    }

    [Fact]
    public void CanHandleContent_WithUnrelatedPipeDelimitedHeader_ReturnsFalse()
    {
        const string text = "Name|Description|Status\nReport|Example|Open\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        Assert.False(plugin.CanHandleContent(stream));
    }

    [Fact]
    public async Task ReadAsync_WithMacPaths_PreservesHierarchy()
    {
        using var stream = NeoFinderTextFixture.CreateMacPathExport();
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream);
        var rows = document.Rows.ToList();
        Assert.Contains(rows, r => r.Name == "Docs" && r.Kind == CatalogItemKind.Folder);
        Assert.Contains(rows, r => r.Name == "note.txt");
    }

    [Fact]
    public async Task ReadAsync_WithGermanExport_MapsLocalizedColumns()
    {
        using var stream = NeoFinderTextFixture.CreateGermanExport();
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream, "export.txt");
        Assert.Equal(';', document.Summary.DetectedDelimiter);
        Assert.Contains(document.Rows, r => r.Name == "foto.jpg");
        var photo = document.Rows.First(r => r.Name == "foto.jpg");
        Assert.Equal(2621440L, photo.Size);
    }

    [Fact]
    public async Task ReadAsync_WithMultipleCatalogs_CreatesMediaPerCatalog()
    {
        using var stream = NeoFinderTextFixture.CreateMultiCatalogExport();
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream);
        var media = document.Rows.Where(r => r.Kind == CatalogItemKind.Media).ToList();
        Assert.Equal(2, media.Count);
    }

    [Fact]
    public async Task ReadAsync_WithoutLocationColumns_WarnsAndFlattens()
    {
        using var stream = NeoFinderTextFixture.CreateHeaderOnlyNameExport();
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream);
        Assert.True(document.Summary.IsPartialReport);
        Assert.Contains(document.Summary.SkippedReasons, r => r.StartsWith("Warning:"));
        Assert.All(document.Rows, row => Assert.Null(row.ParentId));
        Assert.DoesNotContain(document.Rows, row => row.Kind == CatalogItemKind.Media);
    }

    [Fact]
    public async Task ReadAsync_WithoutVolume_UsesPathRootsWithoutFilenameContainer()
    {
        const string text = "Name,Where,Comments\nfirst.txt,Docs:first.txt,one\nsecond.txt,Photos:second.txt,two\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream, "report.csv");

        var docs = Assert.Single(document.Rows, row => row.Name == "Docs");
        var photos = Assert.Single(document.Rows, row => row.Name == "Photos");
        Assert.Null(docs.ParentId);
        Assert.Null(photos.ParentId);
        Assert.Contains(document.Rows, row => row.Name == "first.txt" && row.ParentId == docs.Id);
        Assert.Contains(document.Rows, row => row.Name == "second.txt" && row.ParentId == photos.Id);
        Assert.DoesNotContain(document.Rows, row => row.Kind == CatalogItemKind.Media);
    }

    [Fact]
    public async Task ReadAsync_WithHeaderlessExport_ReturnsAmbiguousError()
    {
        using var stream = NeoFinderTextFixture.CreateHeaderlessExport();
        var error = await Assert.ThrowsAnyAsync<Exception>(() => AbeMedaReaderFixture.ReadAsync(plugin, stream));
        Assert.Contains("ambiguous", error.Message, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_WithDuplicateSemanticColumns_ReturnsAmbiguousError()
    {
        using var stream = NeoFinderTextFixture.CreateAmbiguousExport();
        var error = await Assert.ThrowsAnyAsync<Exception>(() => AbeMedaReaderFixture.ReadAsync(plugin, stream));
        Assert.Contains("ambiguous", error.Message, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_WithEmptyExport_ReturnsEmptyError()
    {
        using var stream = NeoFinderTextFixture.CreateEmptyExport();
        var error = await Assert.ThrowsAnyAsync<Exception>(() => AbeMedaReaderFixture.ReadAsync(plugin, stream));
        Assert.Contains("no importable entries", error.Message);
    }

    [Fact]
    public async Task ReadAsync_WithMalformedRows_SkipsWithoutDataLoss()
    {
        using var stream = NeoFinderTextFixture.CreateMalformedExport();
        var document = await AbeMedaReaderFixture.ReadAsync(plugin, stream);
        Assert.Contains(document.Rows, r => r.Name == "good.txt");
        Assert.Equal(1, document.Summary.SkippedRecordsCount);
    }

    [Fact]
    public async Task ReadAsync_SupportsCancellation()
    {
        using var stream = NeoFinderTextFixture.CreateStandardExport();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<System.OperationCanceledException>(() =>
            AbeMedaReaderFixture.ReadAsync(plugin, stream, cancellationToken: cts.Token));
    }

    [Theory]
    [InlineData("1024", 1024)]
    [InlineData("2.5 MB", 2621440)]
    [InlineData("1054 GB", 1131723882496L)]
    [InlineData("1054 GO", 1131723882496L)]
    [InlineData("2,5 MB", 2621440)]
    [InlineData("1 KB", 1024)]
    [InlineData("—", 0)]
    [InlineData("", 0)]
    public void ParseSize_HandlesExportFormats(string raw, long expected)
    {
        Assert.Equal(expected, NeoFinderTextHierarchyBuilder.ParseSize(raw));
    }

    [Theory]
    [InlineData("2026-01-06 11:00:00", "2026-01-06 11:00:00")]
    [InlineData("06.01.2026 11:00:00", "2026-01-06 11:00:00")]
    [InlineData("06/01/2026 11:00:00", "2026-06-01 11:00:00")]
    public void NormalizeDate_HandlesConfiguredFormats(string raw, string expected)
    {
        Assert.Equal(expected, NeoFinderTextHierarchyBuilder.NormalizeDate(raw));
    }
}
