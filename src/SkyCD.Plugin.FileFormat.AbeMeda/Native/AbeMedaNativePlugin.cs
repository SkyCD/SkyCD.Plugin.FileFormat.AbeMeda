using SkyCD.Plugin.FileFormat.AbeMeda.Import;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Import;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Parsing;

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Detection;
using SkyCD.SDK.FileFormats.Reading;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Native;

/// <summary>
/// Read-only file format capability for native abeMeda/NeoFinder catalogs.
/// The classic <c>.cdw</c> container is parsed at the verified header/record
/// layer; the extended <c>.abeMeda7</c>/<c>.neofinder7</c> generation is
/// recognized and directs users to the supported exports.
/// </summary>
public sealed class AbeMedaNativePlugin : IFileReaderCapability, IContentAwareFileFormatCapability
{
    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "abemeda-native",
            DisplayName: "abeMeda/NeoFinder Native Catalog (*.cdw, *.abeMeda7, *.neofinder7)",
            Extensions: [".cdw", ".abemeda7", ".neofinder7"],
            MimeTypes: ["application/vnd.abemeda.catalog", "application/vnd.neofinder.catalog"],
            CanRead: true,
            CanWrite: false);

    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead || !stream.CanSeek)
        {
            return false;
        }

        var initialPosition = stream.Position;
        try
        {
            return AbeMedaNativeRecognizer.IsAbeMedaNative(stream);
        }
        catch
        {
            return false;
        }
        finally
        {
            stream.Position = initialPosition;
        }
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
        cancellationToken.ThrowIfCancellationRequested();
        await using var source = File.OpenRead(sourcePath);

        var catalog = await Task.Run(
            () => AbeMedaNativeCatalogReader.Read(source, sourcePath, cancellationToken), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        var document = AbeMedaNativeHierarchyBuilder.Build(catalog, ResolveFileStem(sourcePath));
        foreach (var item in AbeMedaImportItems.Create(document.Rows, document.Summary, metadata, cancellationToken))
        {
            yield return item;
        }

    }

    private static string ResolveFileStem(string? fileNameOrPath)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrPath))
        {
            return "abeMeda Catalog";
        }

        var stem = Path.GetFileNameWithoutExtension(fileNameOrPath.Trim());
        return string.IsNullOrWhiteSpace(stem) ? "abeMeda Catalog" : stem;
    }
}
