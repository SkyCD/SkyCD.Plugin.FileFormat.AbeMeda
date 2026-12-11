namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;

public sealed class AbeMedaNativeInvalidFileSignatureException(string signature, string expected)
    : AbeMedaNativeUnsupportedSchemaException($"file signature is {signature} instead of '{expected}'.");
