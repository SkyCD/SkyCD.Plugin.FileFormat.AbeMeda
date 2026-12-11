namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeUnsupportedHeaderSizeException(uint headerSize, uint expected)
    : AbeMedaNativeUnsupportedLayoutException($"header size is {headerSize}; expected {expected}");
