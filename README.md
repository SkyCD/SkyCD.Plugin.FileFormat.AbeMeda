[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# abeMeda Fileformats (readonly)

This plugin lets SkyCD open catalogs and reports created by [abeMeda](https://abemeda.com/) and
[NeoFinder](https://cdfinder.de/), programs that record what is on your drives and discs. With it
installed, an abeMeda or NeoFinder export appears in SkyCD as an ordinary catalog: you can browse
the recorded volumes, folders and files, search for entries, and see the details the export
carried, such as sizes, dates, comments and labels. Opening is read-only: SkyCD never changes
the original file and cannot write any of these formats back. Current abeMeda and NeoFinder 7
native catalogs are recognized but not imported; for those, export a report in XML, CSV
(comma-separated values) or tab-separated text from the original program first and import that
report instead.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "abeMeda Fileformats (readonly)" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.AbeMeda.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the files from `lib/net10.0/` (the plugin
   assembly, its `.deps.json`, and the CSV and text-encoding libraries it needs) into a new folder
   under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**). The package
   carries no copy of the SkyCD SDK assembly, because SkyCD provides that one itself.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The same package is published to the SkyCD GitHub Packages feed, and the marketplace feed lists
every released version, so the marketplace route is the simplest one.

## Opening a catalog

Choose **File → Open…** (`Ctrl+O`) and set the file type list to one of the formats this plugin
adds, for example **abeMeda XML Export (\*.xml)** or **abeMeda/NeoFinder Text or CSV Export**, and
pick a file such as `report.xml`. SkyCD loads it as a catalog. The plugin adds no settings page
and no window of its own.

## What this plugin supports

Imported from abeMeda and NeoFinder XML exports:

- **Volumes and discs** as top level entries, for example a disc named `Greatest Hits CD`.
- **Folders and files** beneath them, with the names and sizes the export recorded.
- **Entry details** on Properties (`Alt+Enter`): created, modified and accessed dates, comments,
  labels, keywords, the original path, and the item kind. Fields the plugin does not know are kept
  under their original names, so for example a checksum column stays visible on the entry.
- **Thumbnail presence**: an entry that had a thumbnail gets a `HasThumbnail` flag. The image
  itself is never imported.
- Both **nested exports** and **flat find-result exports** import. In a flat export the folder
  structure is rebuilt from the recorded paths.

Imported from CSV (comma-separated values) and tab-separated text exports, which covers abeMeda
CSV reports and NeoFinder "Text with Tab" exports:

- **Column roles recognized by header name**: an alias table maps the documented export headers
  plus localized variants in several languages, though localized exports are best-effort.
- **Delimiter, character encoding and date format detected from the file**, including the 16-bit
  and legacy code-page encodings older exports use.
- **Volume or catalog name** as the top level entry, folders rebuilt from the recorded paths, and
  files with size, created and modified dates, comments, labels and kind.
- **Columns the plugin does not recognize** are listed in the import summary instead of being
  guessed at.

Classic native catalogs (`*.cdw`) are recognized and import the catalog container details and the
embedded artifacts they reference. The item names and folder structure inside a classic native
catalog are not decoded from this format.

Not supported:

- **Saving back**: SkyCD cannot write or export any of these formats; the original file is never
  changed.
- **Extended native catalogs**: `.abeMeda7` and `.neofinder7` files are recognized but not
  imported. The error message tells you to export an XML, CSV or tab-separated report from abeMeda
  or NeoFinder and import that instead.
- **Thumbnails and preview images**: only the fact that an entry had one is recorded, never the
  image data.
- **XML size limits**: an export nested deeper than 256 levels or holding more than 1,000,000
  entries is rejected with an error message.
- **Text exports the plugin cannot read**: a report without a name column, or one in an encoding
  it cannot detect, is rejected with an error message. Individual unreadable rows in an otherwise
  valid report are skipped and listed in the import summary.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses:

- [CsvHelper](third-party-licenses/CsvHelper) (MS-PL OR Apache-2.0)

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.AbeMeda/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK, at the version pinned in `global.json`. The plugin and
  its tests build from the published `SkyCD.SDK`, `SkyCD.Testing`, `SkyCD.Text.Formatting` and
  `SkyCD.Text.Encodings` packages, so no SkyCD checkout is needed. Restore needs access to the
  SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test. The repository has no solution file, so build the projects directly:

      dotnet build src/SkyCD.Plugin.FileFormat.AbeMeda/SkyCD.Plugin.FileFormat.AbeMeda.csproj -c Release
      dotnet test tests/SkyCD.Plugin.FileFormat.AbeMeda.Tests/SkyCD.Plugin.FileFormat.AbeMeda.Tests.csproj -c Release

  The test suite includes a donated real-world catalog with its XML, CSV and tab-separated reports
  from abeMeda 7.8.7
  ([fixture donation](https://github.com/SkyCD/SkyCD/issues/2803#issuecomment-7619270350)),
  covering 4,709 files, so running the tests needs no abeMeda installation.