using System.Buffers.Binary;
using System.Text;
using GimboDefragger.Core.Model;

namespace GimboDefragger.Core.Volumes;

/// <summary>Ein nicht-residenter Teil (Segment) eines NTFS-Attributs mit seiner Lage.</summary>
internal sealed class MftStream
{
    public uint Type;
    public string Name = "";
    public long StartVcn;
    public ushort Flags;
    public long DataSize = -1;
    /// <summary>Lauflisten; ParseAttribute setzt sie immer (keine leere Liste vorab, das wären Millionen unnütze Objekte).</summary>
    public List<Extent> Runs = null!;
}

/// <summary>Was aus einem MFT-Datensatz gelesen wurde.</summary>
internal sealed class MftRecord
{
    public long Index;
    public ushort Sequence;
    public bool IsDirectory;
    public long BaseIndex;
    /// <summary>Folgenummer im Verweis auf den Basisdatensatz (0 = unbekannt): ein veralteter Erweiterungsdatensatz zeigt auf eine frühere Belegung.</summary>
    public ushort BaseSeq;
    /// <summary>Erweiterungsdatensatz einer anderen Datei (Verweis auf den Basisdatensatz ≠ 0, auch für die MFT selbst mit Index 0).</summary>
    public bool IsExtension;
    public string? Name;
    public byte NameSpace = 255;
    public long ParentRef;
    public uint Attributes;
    public long Modified;
    public long ResidentDataSize = -1;
    public bool HasAttributeList;
    public List<(uint Type, long Segment, long StartVcn)>? AttributeList;
    /// <summary>Nicht-residente Attributliste (sehr zersplitterte Dateien, etwa die MFT selbst): Lage und Größe.</summary>
    public List<Extent>? AttributeListRuns;
    public long AttributeListSize;
    public List<MftStream> Streams = new();
}

/// <summary>Liest NTFS-Datensätze (FILE-Records) direkt: Korrektur der Sektorenden, Attribute, Lauflisten.</summary>
internal static class MftParser
{
    public const uint AttrStandardInfo = 0x10;
    public const uint AttrAttributeList = 0x20;
    public const uint AttrFileName = 0x30;
    public const uint AttrData = 0x80;
    public const uint AttrIndexAllocation = 0xA0;
    public const uint AttrBitmap = 0xB0;
    public const uint AttrEnd = 0xFFFFFFFF;

    /// <summary>Spielt die Update-Sequenz zurück (die letzten zwei Bytes jedes Sektors). false = Datensatz beschädigt.</summary>
    public static bool ApplyFixup(Span<byte> rec)
    {
        if (rec.Length < 48 || rec[0] != (byte)'F' || rec[1] != (byte)'I' || rec[2] != (byte)'L' || rec[3] != (byte)'E') return false;
        int usaOfs = BinaryPrimitives.ReadUInt16LittleEndian(rec[4..]);
        int usaCount = BinaryPrimitives.ReadUInt16LittleEndian(rec[6..]);
        if (usaCount < 2 || usaOfs + usaCount * 2 > rec.Length) return false;
        int stride = rec.Length / (usaCount - 1);
        if (stride < 256) return false;
        ushort usn = BinaryPrimitives.ReadUInt16LittleEndian(rec[usaOfs..]);
        for (int i = 1; i < usaCount; i++)
        {
            int end = i * stride - 2;
            if (end + 2 > rec.Length) return false;
            if (BinaryPrimitives.ReadUInt16LittleEndian(rec[end..]) != usn) return false;
            rec[end] = rec[usaOfs + i * 2];
            rec[end + 1] = rec[usaOfs + i * 2 + 1];
        }
        return true;
    }

    /// <summary>
    /// Schnelle Vorprüfung ohne Auswertung: lohnt sich der Datensatz? Kleine Dateien, die ganz in der MFT liegen, braucht
    /// die Analyse nicht (das sind meist die meisten), Ordner, Erweiterungen und Dateien mit Lauflisten schon.
    /// </summary>
    public static bool Interesting(ReadOnlySpan<byte> rec, long index)
    {
        if (rec.Length < 48) return false;
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(rec[0x16..]);
        if ((flags & 1) == 0) return false;
        if ((flags & 2) != 0 || index < 24) return true;
        if (BinaryPrimitives.ReadUInt64LittleEndian(rec[0x20..]) != 0) return true;
        int used = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(rec[0x18..]), (uint)rec.Length);
        int limit = used > 0 ? used : rec.Length;
        int pos = BinaryPrimitives.ReadUInt16LittleEndian(rec[0x14..]);
        for (int guard = 0; pos + 16 <= limit && guard < 512; guard++)
        {
            uint type = BinaryPrimitives.ReadUInt32LittleEndian(rec[pos..]);
            if (type == AttrEnd) break;
            uint len = BinaryPrimitives.ReadUInt32LittleEndian(rec[(pos + 4)..]);
            if (len < 16 || len > (uint)(limit - pos)) return true; // ungewöhnlich: lieber genau auswerten
            if (rec[pos + 8] != 0 || type == AttrAttributeList) return true;
            pos += (int)len;
        }
        return false;
    }

    /// <summary>Wertet einen (bereits korrigierten) Datensatz aus; null, wenn er nicht benutzt wird oder ungültig ist.</summary>
    public static MftRecord? Parse(ReadOnlySpan<byte> rec, long index)
    {
        if (rec.Length < 48) return null;
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(rec[0x16..]);
        if ((flags & 1) == 0) return null;
        ulong baseRef = BinaryPrimitives.ReadUInt64LittleEndian(rec[0x20..]);
        var r = new MftRecord
        {
            Index = index,
            Sequence = BinaryPrimitives.ReadUInt16LittleEndian(rec[0x10..]),
            IsDirectory = (flags & 2) != 0,
            BaseIndex = (long)(baseRef & 0xFFFFFFFFFFFF),
            BaseSeq = (ushort)(baseRef >> 48),
            IsExtension = baseRef != 0,
        };
        int used = (int)BinaryPrimitives.ReadUInt32LittleEndian(rec[0x18..]);
        int limit = Math.Min(rec.Length, used > 0 ? used : rec.Length);
        int pos = BinaryPrimitives.ReadUInt16LittleEndian(rec[0x14..]);
        int guard = 0;
        while (pos + 16 <= limit && guard++ < 512)
        {
            uint type = BinaryPrimitives.ReadUInt32LittleEndian(rec[pos..]);
            if (type == AttrEnd) break;
            uint len = BinaryPrimitives.ReadUInt32LittleEndian(rec[(pos + 4)..]);
            if (len < 16 || len > (uint)(limit - pos)) break;
            var a = rec.Slice(pos, (int)len);
            ParseAttribute(a, type, r);
            pos += (int)len;
        }
        return r;
    }

    private static void ParseAttribute(ReadOnlySpan<byte> a, uint type, MftRecord r)
    {
        bool nonResident = a[8] != 0;
        int nameLen = a[9];
        int nameOfs = BinaryPrimitives.ReadUInt16LittleEndian(a[10..]);
        ushort aflags = BinaryPrimitives.ReadUInt16LittleEndian(a[12..]);
        string name = nameLen > 0 && nameOfs + nameLen * 2 <= a.Length
            ? Encoding.Unicode.GetString(a.Slice(nameOfs, nameLen * 2))
            : "";

        if (!nonResident)
        {
            if (a.Length < 24) return;
            uint vlen32 = BinaryPrimitives.ReadUInt32LittleEndian(a[16..]);
            int vofs = BinaryPrimitives.ReadUInt16LittleEndian(a[20..]);
            // Länge als vorzeichenlos prüfen: ein beschädigter Wert ≥ 2^31 darf nicht negativ durchrutschen
            if (vofs > a.Length || vlen32 > (uint)(a.Length - vofs)) return;
            int vlen = (int)vlen32;
            var v = a.Slice(vofs, vlen);
            switch (type)
            {
                case AttrStandardInfo when v.Length >= 36:
                    r.Modified = BinaryPrimitives.ReadInt64LittleEndian(v[8..]);
                    r.Attributes = BinaryPrimitives.ReadUInt32LittleEndian(v[32..]);
                    break;
                case AttrFileName when v.Length >= 66:
                    {
                        int n = v[64];
                        byte ns = v[65];
                        if (66 + n * 2 > v.Length) break;
                        // Win32- oder POSIX-Name dem kurzen DOS-Namen (Namensraum 2) vorziehen
                        bool better = r.Name == null || (r.NameSpace == 2 && ns != 2);
                        if (better)
                        {
                            r.Name = Encoding.Unicode.GetString(v.Slice(66, n * 2));
                            r.NameSpace = ns;
                            r.ParentRef = BinaryPrimitives.ReadInt64LittleEndian(v);
                        }
                        break;
                    }
                case AttrData when name.Length == 0:
                    r.ResidentDataSize = vlen;
                    break;
                case AttrAttributeList:
                    r.HasAttributeList = true;
                    r.AttributeList = ParseAttributeList(v);
                    break;
            }
            return;
        }

        if (a.Length < 64) return;
        if (type == AttrAttributeList)
        {
            r.HasAttributeList = true;
            int listRunOfs = BinaryPrimitives.ReadUInt16LittleEndian(a[32..]);
            if (BinaryPrimitives.ReadInt64LittleEndian(a[16..]) == 0 && listRunOfs < a.Length)
            {
                r.AttributeListRuns = DecodeRuns(a[listRunOfs..], 0);
                r.AttributeListSize = BinaryPrimitives.ReadInt64LittleEndian(a[48..]);
            }
            return;
        }
        var s = new MftStream
        {
            Type = type,
            Name = name,
            Flags = aflags,
            StartVcn = BinaryPrimitives.ReadInt64LittleEndian(a[16..]),
        };
        int runOfs = BinaryPrimitives.ReadUInt16LittleEndian(a[32..]);
        if (s.StartVcn == 0) s.DataSize = BinaryPrimitives.ReadInt64LittleEndian(a[48..]);
        s.Runs = runOfs < a.Length ? DecodeRuns(a[runOfs..], s.StartVcn) : [];
        r.Streams.Add(s);
    }

    internal static List<(uint, long, long)> ParseAttributeList(ReadOnlySpan<byte> v)
    {
        var list = new List<(uint, long, long)>();
        int p = 0;
        while (p + 26 <= v.Length)
        {
            uint t = BinaryPrimitives.ReadUInt32LittleEndian(v[p..]);
            int len = BinaryPrimitives.ReadUInt16LittleEndian(v[(p + 4)..]);
            if (len < 26) break;
            long startVcn = BinaryPrimitives.ReadInt64LittleEndian(v[(p + 8)..]);
            long seg = (long)(BinaryPrimitives.ReadUInt64LittleEndian(v[(p + 16)..]) & 0xFFFFFFFFFFFF);
            list.Add((t, seg, startVcn));
            p += len;
        }
        return list;
    }

    /// <summary>Dekodiert eine NTFS-Laufliste (mapping pairs).</summary>
    public static List<Extent> DecodeRuns(ReadOnlySpan<byte> runs, long startVcn)
    {
        var list = new List<Extent>();
        int p = 0;
        long vcn = startVcn, lcn = 0;
        while (p < runs.Length)
        {
            byte h = runs[p];
            if (h == 0) break;
            int lenSize = h & 0xF, offSize = h >> 4;
            if (lenSize == 0 || lenSize > 8 || offSize > 8 || p + 1 + lenSize + offSize > runs.Length) break;
            long length = 0;
            for (int i = 0; i < lenSize; i++) length |= (long)runs[p + 1 + i] << (8 * i);
            if (length <= 0 || length > long.MaxValue - vcn) break;
            if (offSize == 0)
            {
                list.Add(new Extent(vcn, -1, length));
            }
            else
            {
                long off = 0;
                for (int i = 0; i < offSize; i++) off |= (long)runs[p + 1 + lenSize + i] << (8 * i);
                int shift = 64 - 8 * offSize;
                off = (off << shift) >> shift; // Vorzeichen erweitern
                lcn += off;
                if (lcn < 0) break; // beschädigt: wäre sonst still eine Lücke ohne Speicher (-1 bedeutet sparse)
                list.Add(new Extent(vcn, lcn, length));
            }
            vcn += length;
            p += 1 + lenSize + offSize;
        }
        return list;
    }

    /// <summary>Schreibt eine Laufliste (für Tests).</summary>
    public static byte[] EncodeRuns(IEnumerable<Extent> extents)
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
}
