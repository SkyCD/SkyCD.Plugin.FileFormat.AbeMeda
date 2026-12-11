using System;
using System.IO;
using System.IO.Compression;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class AbeMedaDonatedFixture : IDisposable
{
    private readonly TestWorkspace workspace = new();

    private readonly string directory;

    public AbeMedaDonatedFixture()
    {
        var archive = Path.Combine(AppContext.BaseDirectory, "Fixtures", "AbeMeda", "windows-7.8.7.zip");
        directory = workspace.GetPath("donation");
        ZipFile.ExtractToDirectory(archive, directory);
    }

    internal string GetPath(params string[] segments) => Path.Combine([directory, .. segments]);

    public void Dispose() => workspace.Dispose();
}
