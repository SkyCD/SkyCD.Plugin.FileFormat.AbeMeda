using SkyCD.SDK.Localization;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.Plugin.FileFormat.AbeMeda.Exceptions;
using SkyCD.Plugin.FileFormat.AbeMeda.Import;
using SkyCD.Plugin.FileFormat.AbeMeda.Parsing;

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

namespace SkyCD.Plugin.FileFormat.AbeMeda;

/// <summary>
/// File format capability plugin for importing abeMeda/NeoFinder-family XML catalog
/// exports (read-only). Native-catalog fidelity is not promised: thumbnail and preview
/// payloads are treated as unavailable and retained as presence markers only.
/// </summary>
public sealed class AbeMedaPlugin : IFileReaderCapability, IContentAwareFileFormatCapability
{
    public AbeMedaPlugin(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(AbeMedaPlugin).Assembly,
            "SkyCD.Plugin.FileFormat.AbeMeda.Translations."));
    }

    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "abemeda-xml",
            DisplayName: "abeMeda XML Export (*.xml)",
            Extensions: [".xml"],
            MimeTypes: ["text/xml", "application/xml", "application/vnd.abemeda.xml"],
            CanRead: true,
            CanWrite: false);

    /// <summary>
    /// Inspects the stream content to verify it is an abeMeda-family XML export.
    /// Preserves the stream position.
    /// </summary>
    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead || !stream.CanSeek)
        {
            return false;
        }

        var initialPosition = stream.CanSeek ? stream.Position : -1;
        try
        {
            return AbeMedaRecognizer.IsAbeMedaXml(stream);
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
        if (!CanHandleContent(source))
        {
            throw new AbeMedaUnsupportedSchemaException();
        }

        var parseResult = await Task.Run(() => AbeMedaParser.Parse(source, cancellationToken), cancellationToken);

        var document = AbeMedaHierarchyBuilder.Compose(parseResult);
        foreach (var item in AbeMedaImportItems.Create(document.Rows, document.Summary, metadata, cancellationToken))
        {
            yield return item;
        }

    }
}
