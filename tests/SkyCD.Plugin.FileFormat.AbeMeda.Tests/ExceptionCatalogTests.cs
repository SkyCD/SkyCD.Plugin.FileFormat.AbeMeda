using System.Linq;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Tests;

public sealed class ExceptionCatalogTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("lt")]
    public void RegistersAllTypedImportErrors(string culture)
    {
        Assert.Single(typeof(AbeMedaPlugin).GetConstructors());
        var registry = new RecordingTranslationRegistry();
        _ = new AbeMedaPlugin(registry);

        var catalog = Assert.IsType<EmbeddedTranslationCatalog>(registry.Catalog);
        var yaml = Assert.IsType<string>(catalog.GetCatalog(culture));
        var exceptionTypes = typeof(AbeMedaPlugin).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.Namespace?.EndsWith(".Exceptions", System.StringComparison.Ordinal) == true)
            .ToArray();
        Assert.NotEmpty(exceptionTypes);
        Assert.All(exceptionTypes, type =>
        {
            var key = ExceptionTranslationKey.FromType(type);
            Assert.Contains($"{key[(key.LastIndexOf('.') + 1)..]}: \"", yaml);
        });
    }
}
