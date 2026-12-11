namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeEntryCountLimitException(long count, long limit)
    : AbeMedaNativeCorruptCatalogException($"the header declares {count} entries; the limit is {limit}.");
