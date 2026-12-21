using System.Threading.Tasks;
using CsvHelper;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.Plugin.FileFormat.AbeMeda.Import;
using SkyCD.Plugin.FileFormat.AbeMeda.Text.Exceptions;
using SkyCD.Plugin.FileFormat.AbeMeda.Text.Import;
using SkyCD.Plugin.FileFormat.AbeMeda.Text.Models;

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Detection;
using SkyCD.SDK.FileFormats.Reading;
using SkyCD.Text.Encodings;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Text;

/// <summary>
/// File format capability plugin for importing NeoFinder configurable text exports.
/// </summary>
/// <remarks>
/// NeoFinder ("Text with Tab") exports are header-driven: columns, delimiters, date formats and
/// encodings are user-configurable, so recognition maps the header row against
/// <see cref="NeoFinderTextProfile"/> and rejects ambiguous layouts instead of guessing.
/// The recommended export configuration is documented in <c>docs/plugins/neofinder-text.md</c>.
/// </remarks>
public sealed class NeoFinderTextPlugin : IFileReaderCapability, IContentAwareFileFormatCapability
{
    private static readonly string[] GenericSkyCdHeaders = ["NodeId", "ParentId", "Kind", "Name", "SizeBytes"];

    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "neofinder-text",
            DisplayName: "abeMeda/NeoFinder Text or CSV Export",
            Extensions: [".txt", ".tsv", ".csv"],
            MimeTypes: ["text/tab-separated-values", "text/plain", "text/csv"],
            CanRead: true,
            CanWrite: false);

    /// <summary>
    /// Inspects the stream content to verify if it is a NeoFinder text export.
    /// Preserves the stream position.
    /// </summary>
    /// <remarks>
    /// The export is decoded with the same profile resolution the import uses, so an export is never
    /// recognised under one encoding and imported under another.
    /// </remarks>
    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead)
        {
            return false;
        }

        var initialPosition = stream.CanSeek ? stream.Position : -1;
        try
        {
            var data = ReadAllBytes(stream);
            var encoding = LegacyEncodingDetector.Detect(data);
            if (encoding is null)
            {
                return false;
            }

            using var csv = OpenCsv(encoding.Decode(data));
            while (csv.Read())
            {
                if (!IsBlankRow(csv))
                {
                    var header = ReadFields(csv);
                    return string.Equals(Path.GetExtension(fileName), ".csv", StringComparison.OrdinalIgnoreCase)
                        ? IsAbeMedaReportHeader(header)
                        : IsNeoFinderHeader(header);
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (initialPosition >= 0 && stream.CanSeek)
            {
                stream.Position = initialPosition;
            }
        }
    }

    private static bool IsAbeMedaReportHeader(List<string> header) =>
        header.Count == 91 && header[0] == "Name" && header[1] == "Size" &&
        header[2] == "Path" && header[3] == "Volume" && header[24] == "MP3.Title" &&
        header[38] == "EXIF.Description" && header[^1] == "FileCheck";

    private static bool IsNeoFinderHeader(List<string> headerFields)
    {
        // Must NOT match the SkyCD generic CSV layout.
        if (GenericSkyCdHeaders.SequenceEqual(headerFields, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        // Must NOT match WinCatalog CSV reports (they carry their own path columns).
        if (headerFields.Any(field =>
                field.Equals("Catalog Path", StringComparison.OrdinalIgnoreCase) ||
                field.Equals("File Path", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var columns = headerFields.Select(NeoFinderTextProfile.MapColumn).ToList();
        var hasName = columns.Contains(NeoFinderTextColumn.Name);
        var hasLocation = columns.Contains(NeoFinderTextColumn.Path)
            || columns.Contains(NeoFinderTextColumn.Volume)
            || columns.Contains(NeoFinderTextColumn.Catalog);

        return hasName && hasLocation;
    }

    public async Task ReadAsync(string sourcePath, ICatalog catalog, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, object?>(StringComparer.Ordinal);
        await catalog.Items.ReplaceAsync(ReadRecordsAsync(sourcePath, metadata, cancellationToken), cancellationToken);
        foreach (var (name, value) in metadata)
        {
            catalog.Properties[name] = value;
        }
    }

    private async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(string sourcePath,
        Dictionary<string, object?> metadata, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var data = await File.ReadAllBytesAsync(sourcePath, cancellationToken);
        var encoding = LegacyEncodingDetector.Detect(data) ?? throw new NeoFinderTextUnsupportedEncodingException();
        string text;
        try
        {
            text = encoding.Decode(data);
        }
        catch (DecoderFallbackException)
        {
            throw new NeoFinderTextUnsupportedEncodingException();
        }

        using var csv = OpenCsv(text);
        var rows = new List<List<string>>();
        while (await csv.ReadAsync(cancellationToken))
        {
            if (!IsBlankRow(csv))
            {
                rows.Add(ReadFields(csv));
            }
        }

        if (rows.Count == 0)
        {
            throw new NeoFinderTextCorruptHeaderException();
        }

        var document = NeoFinderTextHierarchyBuilder.Build(rows, csv.Separator, encoding.DisplayName,
            Path.GetFileNameWithoutExtension(sourcePath), cancellationToken);
        foreach (var item in AbeMedaImportItems.Create(document.Rows, document.Summary, metadata, cancellationToken))
        {
            yield return item;
        }

    }

    private static CsvReader OpenCsv(string text)
    {
        var normalizedText = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return CsvReader.Create(new StringReader(normalizedText), new CsvReaderOptions
        {
            DetectSeparatorHint = false,
            HasHeader = false,
            SkipEmptyLines = true,
            MalformedData = CsvMalformedDataHandling.Recover,
            AllowLineBreaksInQuotes = true
        }, leaveOpen: false);
    }

    private static List<string> ReadFields(CsvReader reader)
    {
        var fields = new List<string>(reader.FieldCount);
        for (var index = 0; index < reader.FieldCount; index++)
        {
            fields.Add(reader.GetString(index));
        }

        return fields;
    }

    private static bool IsBlankRow(CsvReader reader) =>
        reader.FieldCount == 1 && string.IsNullOrWhiteSpace(reader.GetString(0));

    private static byte[] ReadAllBytes(Stream stream)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
