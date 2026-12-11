using System;
using System.IO;
using System.Threading;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Exceptions;
using SkyCD.Plugin.FileFormat.AbeMeda.Native.Models;

namespace SkyCD.Plugin.FileFormat.AbeMeda.Native.Parsing;

/// <summary>
/// Reads and validates the fixed header. Validation order is signature, version
/// policy, sentinel, layout constants, then all section/entry bounds with
/// checked arithmetic.
/// </summary>
public static class AbeMedaNativeHeaderReader
{
    public static AbeMedaNativeHeader Read(Stream source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (!source.CanRead || !source.CanSeek)
        {
            throw new AbeMedaNativeUnsupportedStreamException();
        }

        var length = source.Length;
        if (length < AbeMedaNativeLayout.MinimumHeaderBytes)
        {
            throw new AbeMedaNativeShortHeaderException(AbeMedaNativeLayout.MinimumHeaderBytes, length);
        }

        var reader = new AbeMedaNativeBinaryReader(source, length);
        var signature = reader.ReadBytes(0, AbeMedaNativeLayout.SignatureLength);
        if (!signature.AsSpan().SequenceEqual("DWDRDNBA"u8))
        {
            throw new AbeMedaNativeInvalidFileSignatureException(FormatSignature(signature), AbeMedaNativeLayout.SignatureText);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var header = new AbeMedaNativeHeader(
            Version: reader.ReadUInt32(AbeMedaNativeLayout.VersionOffset),
            CompatibilityVersion: reader.ReadUInt32(AbeMedaNativeLayout.CompatibilityVersionOffset),
            Integrity: reader.ReadUInt32(AbeMedaNativeLayout.IntegrityOffset),
            Unknown2C: reader.ReadUInt32(AbeMedaNativeLayout.Unknown2COffset),
            Unknown30: reader.ReadUInt32(AbeMedaNativeLayout.Unknown30Offset),
            Unknown34: reader.ReadUInt32(AbeMedaNativeLayout.Unknown34Offset),
            Unknown38: reader.ReadUInt32(AbeMedaNativeLayout.Unknown38Offset),
            HeaderSize: reader.ReadUInt32(AbeMedaNativeLayout.HeaderSizeOffset),
            EntryCount: reader.ReadUInt32(AbeMedaNativeLayout.EntryCountOffset),
            EntryStride: reader.ReadUInt32(AbeMedaNativeLayout.EntryStrideOffset),
            SectionOffset: reader.ReadUInt32(AbeMedaNativeLayout.SectionOffsetOffset),
            SectionLength: reader.ReadUInt32(AbeMedaNativeLayout.SectionLengthOffset),
            BlockSize: reader.ReadUInt32(AbeMedaNativeLayout.BlockSizeOffset));

        Validate(header, reader, length);
        return header;
    }

    private static void Validate(AbeMedaNativeHeader header, AbeMedaNativeBinaryReader reader, long length)
    {
        if (header.Version != AbeMedaNativeLayout.SupportedVersion ||
            header.CompatibilityVersion != AbeMedaNativeLayout.SupportedVersion)
        {
            throw new AbeMedaNativeUnsupportedVersionException(header.Version, header.CompatibilityVersion);
        }

        var sentinel = reader.ReadUInt32(AbeMedaNativeLayout.SentinelOffset);
        if (sentinel != AbeMedaNativeLayout.SentinelValue)
        {
            throw new AbeMedaNativeInvalidHeaderSentinelException(sentinel, AbeMedaNativeLayout.SentinelValue);
        }

        if (header.HeaderSize != AbeMedaNativeLayout.SupportedHeaderSize)
        {
            throw new AbeMedaNativeUnsupportedHeaderSizeException(header.HeaderSize, AbeMedaNativeLayout.SupportedHeaderSize);
        }

        if (header.EntryStride != AbeMedaNativeLayout.SupportedEntryStride)
        {
            throw new AbeMedaNativeUnsupportedEntryStrideException(header.EntryStride, AbeMedaNativeLayout.SupportedEntryStride);
        }

        if (header.BlockSize == 0 || header.BlockSize > AbeMedaNativeLayout.MaxBlockSize)
        {
            throw new AbeMedaNativeInvalidBlockSizeException(header.BlockSize);
        }

        if (header.EntryCount > AbeMedaNativeLayout.MaxEntries)
        {
            throw new AbeMedaNativeEntryCountLimitException(header.EntryCount, AbeMedaNativeLayout.MaxEntries);
        }

        if (header.SectionOffset < header.HeaderSize)
        {
            throw new AbeMedaNativeSectionOverlapsHeaderException(header.SectionOffset, header.HeaderSize);
        }

        var sectionEnd = (ulong)header.SectionOffset + header.SectionLength;
        if (sectionEnd > (ulong)length)
        {
            throw new AbeMedaNativeSectionPastFileEndException(header.SectionOffset, sectionEnd, length);
        }

        var entryTableEnd = (ulong)header.HeaderSize + (ulong)header.EntryCount * header.EntryStride;
        if (entryTableEnd > header.SectionOffset)
        {
            throw new AbeMedaNativeEntryTableOverlapsSectionException(entryTableEnd, header.SectionOffset);
        }
    }

    private static string FormatSignature(ReadOnlySpan<byte> signature)
    {
        var text = new System.Text.StringBuilder(signature.Length);
        foreach (var value in signature)
        {
            text.Append(value is >= 0x20 and <= 0x7E ? (char)value : '.');
        }

        return $"'{text}' (0x{Convert.ToHexString(signature)})";
    }
}
