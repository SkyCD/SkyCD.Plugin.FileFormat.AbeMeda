using System;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Exceptions;

public sealed class AbeMedaXmlParseException(Exception innerException)
    : AbeMedaMalformedDocumentException("The abeMeda XML report could not be parsed.", innerException);
