namespace SkyCD.Plugin.FileFormat.AbeMeda.Exceptions;

public sealed class AbeMedaXmlDepthLimitException(int limit)
    : AbeMedaMalformedDocumentException($"abeMeda XML export nesting exceeds the maximum supported depth of {limit}.");
