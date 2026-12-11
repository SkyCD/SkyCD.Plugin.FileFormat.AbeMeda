namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeUnexpectedEndOfFileException(long offset)
    : AbeMedaNativeCorruptCatalogException($"unexpected end of file at offset 0x{offset:X}.");
