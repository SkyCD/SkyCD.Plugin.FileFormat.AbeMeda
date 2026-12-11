namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeReadPastFileEndException(int count, long offset, long length)
    : AbeMedaNativeCorruptCatalogException($"read of {count} bytes at offset 0x{offset:X} exceeds the file length {length}.");
