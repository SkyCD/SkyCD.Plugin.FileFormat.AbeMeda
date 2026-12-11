using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Parsing;

/// <summary>Repairs HTML named references in abeMeda's Windows report text before strict XML parsing.</summary>
internal static partial class AbeMedaExportEntities
{
    internal static StringReader Normalize(TextReader reader, CancellationToken cancellationToken)
    {
        var document = new StringBuilder();
        var buffer = new char[4096];
        int read;
        while ((read = reader.Read(buffer, 0, buffer.Length)) != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (document.Length + read > AbeMedaParser.MaxCharactersInDocument)
            {
                throw new XmlException("The abeMeda XML export exceeds the maximum document size.");
            }

            document.Append(buffer, 0, read);
        }

        // Match CDATA, comments and processing instructions before looking for text
        // elements, so literals inside these constructs are left intact.
        return new StringReader(NameOrLiteral().Replace(document.ToString(), match =>
            match.Groups["value"].Success ? HtmlEntity().Replace(match.Value, ReplaceEntity) : match.Value));
    }

    private static string ReplaceEntity(Match match)
    {
        var value = match.Value;
        if (value is "&amp;" or "&lt;" or "&gt;" or "&apos;" or "&quot;")
        {
            return value;
        }

        var decoded = WebUtility.HtmlDecode(value);
        return decoded == value ? value : $"&#{char.ConvertToUtf32(decoded, 0)};";
    }

    [GeneratedRegex(@"<!\[CDATA\[.*?\]\]>|<!--.*?-->|<\?.*?\?>|<(?:name|path|volume)>(?<value>[^<]*)",
        RegexOptions.Singleline | RegexOptions.NonBacktracking)]
    private static partial Regex NameOrLiteral();

    [GeneratedRegex(@"&[A-Za-z][A-Za-z0-9]*;", RegexOptions.NonBacktracking)]
    private static partial Regex HtmlEntity();
}
