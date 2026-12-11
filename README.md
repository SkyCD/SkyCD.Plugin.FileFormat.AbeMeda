# abeMeda plugin for SkyCD

Import classic native abeMeda catalogs, abeMeda XML and CSV reports, and abeMeda/NeoFinder text exports.

[Visit the abeMeda project](https://abemeda.com/).

## Install and use

Open the plugin marketplace in SkyCD 3 Options, search for **abeMeda**, and install the plugin. Select the catalog or report you want to import in SkyCD. For extended `2DOOWDER` catalogs (`.abeMeda7` or `.neofinder7`), use the original application to export an XML, CSV or tab-separated report and import it into SkyCD. XML reports preserve thumbnail presence as an item property.

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.FileFormat.AbeMeda.Tests/SkyCD.Plugin.FileFormat.AbeMeda.Tests.csproj -c Release

The test suite includes the catalog and three reports from the
[abeMeda 7.8.7 fixture donation](https://github.com/SkyCD/SkyCD/issues/2803#issuecomment-7619270350).
The exports contain 4,709 files, including ten archive members. Their paths stop
at the depth set in abeMeda, and the XML header's declared total differs from
the number of emitted entries.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.
