namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeUnsupportedStreamException()
    : AbeMedaNativeUnsupportedSchemaException("the source stream must be readable and seekable.");
