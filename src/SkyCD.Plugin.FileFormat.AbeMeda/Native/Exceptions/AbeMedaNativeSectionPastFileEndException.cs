namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeSectionPastFileEndException(uint sectionOffset, ulong sectionEnd, long length)
    : AbeMedaNativeCorruptCatalogException($"section [0x{sectionOffset:X}, 0x{sectionEnd:X}) exceeds the file length {length}.");
