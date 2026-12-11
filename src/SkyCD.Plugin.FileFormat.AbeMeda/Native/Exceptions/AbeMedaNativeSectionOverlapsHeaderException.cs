namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeSectionOverlapsHeaderException(uint sectionOffset, uint headerSize)
    : AbeMedaNativeCorruptCatalogException($"section offset 0x{sectionOffset:X} precedes the header end 0x{headerSize:X}.");
