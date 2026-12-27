using System.Buffers.Binary;
using System.Text;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

public class MftParserTests
{
    /// <summary>Schreibt eine Laufliste (Gegenstück zu MftParser.DecodeRuns).</summary>
    private static byte[] EncodeRuns(IEnumerable<Extent> extents)
    {
        var bytes = new List<byte>();
        long prev = 0;
        foreach (var e in extents)
        {
            var len = Le(e.Length, false);
            if (e.IsVirtual)
            {
                bytes.Add((byte)len.Length);
                bytes.AddRange(len);
                continue;
            }
            var off = Le(e.Lcn - prev, true);
            prev = e.Lcn;
            bytes.Add((byte)(len.Length | (off.Length << 4)));
            bytes.AddRange(len);
            bytes.AddRange(off);
        }
        bytes.Add(0);
        return bytes.ToArray();

        static byte[] Le(long v, bool signed)
        {
            var b = new List<byte>();
            do
            {
                b.Add((byte)(v & 0xFF));
                v >>= 8;
            }
            while (signed
                ? !((v == 0 && (b[^1] & 0x80) == 0) || (v == -1 && (b[^1] & 0x80) != 0))
                : v != 0);
            return b.ToArray();
        }
    }

    [Fact]
    public void Runs_roundtrip_with_negative_offsets_and_sparse()
    {
        Extent[] e = [new(0, 5000, 16), new(16, 1200, 300), new(316, -1, 64), new(380, 900_000_000, 3), new(383, 7, 1)];
        var bytes = EncodeRuns(e);
        var back = MftParser.DecodeRuns(bytes, 0);
        Assert.Equal(e, back);
    }

    [Fact]
    public void Parses_synthetic_file_record()
    {
        var rec = BuildRecord(sequence: 3, directory: false, name: "Bericht.pdf", parent: 1234, runs: [new(0, 4096, 10), new(10, 100, 5)], dataSize: 61000);
        Assert.True(MftParser.ApplyFixup(rec));
        var r = MftParser.Parse(rec, 777)!;
        Assert.NotNull(r);
        Assert.Equal(3, r.Sequence);
        Assert.Equal("Bericht.pdf", r.Name);
        Assert.Equal(1234, r.ParentRef & 0xFFFFFFFFFFFF);
        var data = Assert.Single(r.Streams);
        Assert.Equal(MftParser.AttrData, data.Type);
        Assert.Equal(61000, data.DataSize);
        Assert.Equal([new Extent(0, 4096, 10), new Extent(10, 100, 5)], data.Runs);
        Assert.Equal(2, Extents.CountFragments(data.Runs.ToArray()));
    }

    [Fact]
    public void Broken_fixup_is_rejected()
    {
        var rec = BuildRecord(1, false, "x", 5, [new(0, 10, 1)], 100);
        rec[510] ^= 0xFF; // Sektorende passt nicht mehr zur Update-Sequenz
        Assert.False(MftParser.ApplyFixup(rec));
    }

    [Fact]
    public void Extension_record_of_the_mft_itself_is_recognized()
    {
        // Erweiterung der MFT: Basisdatensatz 0 mit Folgenummer 1 – nur der maskierte Index ist 0
        var rec = BuildRecord(2, false, "x", 5, [new(0, 10, 1)], 100);
        BinaryPrimitives.WriteUInt64LittleEndian(rec.AsSpan(0x20), 1UL << 48);
        Assert.True(MftParser.ApplyFixup(rec));
        var r = MftParser.Parse(rec, 40)!;
        Assert.True(r.IsExtension);
        Assert.Equal(0, r.BaseIndex);
        Assert.True(MftParser.Interesting(rec, 40));

        var normal = BuildRecord(2, false, "y", 5, [new(0, 10, 1)], 100);
        Assert.True(MftParser.ApplyFixup(normal));
        Assert.False(MftParser.Parse(normal, 41)!.IsExtension);
    }

    [Fact]
    public void Corrupt_value_length_does_not_throw()
    {
        var rec = BuildRecord(1, false, "kaputt.txt", 5, [new(0, 10, 1)], 100);
        // Länge des $FILE_NAME-Werts auf einen Wert ≥ 2^31 setzen (wäre als int negativ)
        int pos = 0x38;
        while (BinaryPrimitives.ReadUInt32LittleEndian(rec.AsSpan(pos)) != MftParser.AttrFileName)
            pos += (int)BinaryPrimitives.ReadUInt32LittleEndian(rec.AsSpan(pos + 4));
        BinaryPrimitives.WriteUInt32LittleEndian(rec.AsSpan(pos + 16), 0x8000_0010);
        Assert.True(MftParser.ApplyFixup(rec));
        var r = MftParser.Parse(rec, 50);
        Assert.NotNull(r);
        Assert.Null(r!.Name);
        Assert.Single(r.Streams);
    }

    [Fact]
    public void Small_resident_files_are_skipped_early()
    {
        var b = new byte[1024];
        Encoding.ASCII.GetBytes("FILE").CopyTo(b, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0x14), 0x38);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0x16), 1);
        int pos = Resident(b, 0x38, MftParser.AttrStandardInfo, new byte[48]);
        pos = Resident(b, pos, MftParser.AttrData, new byte[20]);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pos), MftParser.AttrEnd);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(0x18), (uint)(pos + 8));
        Assert.False(MftParser.Interesting(b, 100));
        Assert.True(MftParser.Interesting(b, 5));   // Systemdatensätze immer
        b[0x16] = 3;                                // Ordner immer (für die Pfade)
        Assert.True(MftParser.Interesting(b, 100));
    }

    /// <summary>Baut einen 1024-Byte-FILE-Datensatz mit $STANDARD_INFORMATION, $FILE_NAME und nicht-residentem $DATA.</summary>
    internal static byte[] BuildRecord(ushort sequence, bool directory, string name, long parent, Extent[] runs, long dataSize, params (string Name, long Parent, byte NameSpace)[] more)
    {
        var b = new byte[1024];
        Encoding.ASCII.GetBytes("FILE").CopyTo(b, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(4), 0x30); // Update-Sequenz-Offset
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(6), 3);    // 1 + 2 Sektoren
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0x10), sequence);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0x14), 0x38); // erstes Attribut
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0x16), (ushort)(1 | (directory ? 2 : 0)));
        int pos = 0x38;

        // $STANDARD_INFORMATION (resident, 48 Bytes)
        pos = Resident(b, pos, MftParser.AttrStandardInfo, new byte[48]);
        // $FILE_NAME (1 = Win32, 2 = DOS)
        foreach (var (n, dir, ns) in more.Prepend((name, parent, (byte)1)))
        {
            var fn = new byte[66 + n.Length * 2];
            BinaryPrimitives.WriteInt64LittleEndian(fn, dir | (1L << 48));
            fn[64] = (byte)n.Length;
            fn[65] = ns;
            Encoding.Unicode.GetBytes(n).CopyTo(fn, 66);
            pos = Resident(b, pos, MftParser.AttrFileName, fn);
        }
        if (runs.Length == 0)
        {
            // ganz in der MFT
            pos = Resident(b, pos, MftParser.AttrData, new byte[dataSize]);
            return Finish(b, pos);
        }
        // $DATA nicht-resident
        var rl = EncodeRuns(runs);
        int len = (64 + rl.Length + 7) & ~7;
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pos), MftParser.AttrData);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pos + 4), (uint)len);
        b[pos + 8] = 1;
        BinaryPrimitives.WriteInt64LittleEndian(b.AsSpan(pos + 16), 0);
        BinaryPrimitives.WriteInt64LittleEndian(b.AsSpan(pos + 24), runs.Sum(r => r.Length) - 1);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(pos + 32), 64);
        BinaryPrimitives.WriteInt64LittleEndian(b.AsSpan(pos + 48), dataSize);
        rl.CopyTo(b, pos + 64);
        pos += len;
        return Finish(b, pos);
    }

    private static byte[] Finish(byte[] b, int pos)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pos), MftParser.AttrEnd);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(0x18), (uint)(pos + 8));

        // Update-Sequenz: Sektorenden sichern und durch die Kennung ersetzen
        ushort usn = 0x4242;
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0x30), usn);
        for (int i = 1; i <= 2; i++)
        {
            int end = i * 512 - 2;
            b[0x30 + i * 2] = b[end];
            b[0x30 + i * 2 + 1] = b[end + 1];
            BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(end), usn);
        }
        return b;
    }

    private static int Resident(byte[] b, int pos, uint type, byte[] value)
    {
        int len = (24 + value.Length + 7) & ~7;
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pos), type);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pos + 4), (uint)len);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pos + 16), (uint)value.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(pos + 20), 24);
        value.CopyTo(b, pos + 24);
        return pos + len;
    }
}
