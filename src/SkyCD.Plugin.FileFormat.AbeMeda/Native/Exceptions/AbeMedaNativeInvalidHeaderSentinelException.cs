namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeInvalidHeaderSentinelException(uint sentinel, uint expected)
    : AbeMedaNativeCorruptCatalogException($"header sentinel is 0x{sentinel:X8}; expected 0x{expected:X8}.");
