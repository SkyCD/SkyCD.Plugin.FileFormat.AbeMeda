namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeInvalidBlockSizeException(long blockSize)
    : AbeMedaNativeCorruptCatalogException($"block size {blockSize} is outside the supported range.");
