namespace SkyCD.Plugin.FileFormat.AbeMeda.Text.Exceptions;

public sealed class NeoFinderTextDuplicateHeaderException(object column)
    : NeoFinderTextAmbiguousLayoutException($"Multiple headers map to '{column}'.");
