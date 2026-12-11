namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeShortHeaderException(int minimum, long length)
    : AbeMedaNativeCorruptCatalogException($"the fixed header needs at least {minimum} bytes but the file has {length}.");
