namespace SkyCD.Plugin.FileFormat.AbeMeda.Text.Exceptions;

public sealed class NeoFinderTextMissingNameHeaderException()
    : NeoFinderTextAmbiguousLayoutException("No Name column was recognised. Headers are required.");
