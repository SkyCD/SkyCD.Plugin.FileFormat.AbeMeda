using System;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

/// <summary>
/// Thrown for a recognized but not yet verified catalog generation
/// (the extended <c>.abeMeda7</c>/<c>.neofinder7</c> format).
/// </summary>
public sealed class AbeMedaNativeUnsupportedGenerationException(string generation)
    : InvalidOperationException(
        $"Native abeMeda/NeoFinder {generation} catalogs are recognized but not yet importable. " +
        "In abeMeda or NeoFinder, export the catalog as XML, CSV or tab-separated text and import that export into SkyCD.")
{
}
