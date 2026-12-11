using System;
using System.Buffers.Binary;
using System.IO;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Models;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Parsing;

/// <summary>
/// Content-aware recognizer for native abeMeda/NeoFinder catalogs. Checks the
/// classic signature and sentinel, or the extended signature, and restores
/// the stream position on every path.
/// </summary>
public static class AbeMedaNativeRecognizer
{
    internal static bool HasExtendedSignature(ReadOnlySpan<byte> header) =>
        header.StartsWith("2DOOWDER"u8);

    internal static bool HasExtendedSignature(Stream stream)
    {
        if (!stream.CanSeek || stream.Length < AbeMedaNativeLayout.SignatureLength)
        {
            return false;
        }

        var position = stream.Position;
        try
        {
            Span<byte> signature = stackalloc byte[AbeMedaNativeLayout.SignatureLength];
            stream.Position = 0;
            stream.ReadExactly(signature);
            return HasExtendedSignature(signature);
        }
        finally
        {
            stream.Position = position;
        }
    }

    public static bool IsAbeMedaNative(Stream stream)
    {
        if (!stream.CanRead || !stream.CanSeek)
        {
            return false;
        }

        var initialPosition = stream.Position;
        try
        {
            if (stream.Length < AbeMedaNativeLayout.MinimumHeaderBytes)
            {
                return false;
            }

            var header = new byte[AbeMedaNativeLayout.MinimumHeaderBytes];
            stream.Position = 0;
            var total = 0;
            while (total < header.Length)
            {
                var read = stream.Read(header, total, header.Length - total);
                if (read == 0)
                {
                    return false;
                }

                total += read;
            }

            if (HasExtendedSignature(header))
            {
                return true;
            }

            if (!header.AsSpan(0, AbeMedaNativeLayout.SignatureLength)
                    .SequenceEqual("DWDRDNBA"u8))
            {
                return false;
            }

            var sentinel = BinaryPrimitives.ReadUInt32LittleEndian(
                header.AsSpan(AbeMedaNativeLayout.SentinelOffset, 4));
            return sentinel == AbeMedaNativeLayout.SentinelValue;
        }
        catch
        {
            return false;
        }
        finally
        {
            stream.Position = initialPosition;
        }
    }
}
