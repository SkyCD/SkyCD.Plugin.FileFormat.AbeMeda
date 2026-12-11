namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeEntryTableOverlapsSectionException(ulong entryTableEnd, uint sectionOffset)
    : AbeMedaNativeCorruptCatalogException($"the declared entry table ends at 0x{entryTableEnd:X}, past the section start 0x{sectionOffset:X}.");
