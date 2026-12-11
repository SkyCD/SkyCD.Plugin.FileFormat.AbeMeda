namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeUnsupportedEntryStrideException(uint entryStride, uint expected)
    : AbeMedaNativeUnsupportedLayoutException($"entry stride is {entryStride}; expected {expected}");
