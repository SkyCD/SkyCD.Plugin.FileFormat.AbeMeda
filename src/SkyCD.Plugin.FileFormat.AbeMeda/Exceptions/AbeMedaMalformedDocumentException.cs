using System;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Exceptions;

public abstract class AbeMedaMalformedDocumentException(string reason, Exception? inner = null)
    : InvalidOperationException($"abeMeda XML export is malformed: {reason}", inner)
{
}
