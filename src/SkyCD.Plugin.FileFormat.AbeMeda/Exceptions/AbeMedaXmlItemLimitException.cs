namespace SkyCD.Plugin.FileFormat.AbeMeda.Exceptions;

public sealed class AbeMedaXmlItemLimitException(int limit)
    : AbeMedaMalformedDocumentException($"abeMeda XML export exceeds the maximum supported item count of {limit}.");
