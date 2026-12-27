using System.Net;
using System.Net.Http.Headers;
using GimboDefragger.Core.Model;
using GimboDefragger.Core.Util;
using GimboDefragger.Core.Volumes;

namespace GimboDefragger.Core.Tests;

/// <summary>Rechnungen über rohe Antworten von Windows und vom Server, die die Simulationstests nicht berühren: Bitmap, MFT über ihre Lage, Download in Teilstücken.</summary>
public class LowLevelTests
{
    private static byte[] Reply(long startLcn, long bits, params byte[] data)
    {
        var r = new byte[16 + data.Length];
        BitConverter.GetBytes(startLcn).CopyTo(r, 0);
        BitConverter.GetBytes(bits).CopyTo(r, 8);
        data.CopyTo(r, 16);
        return r;
    }

    [Fact]
    public void Bitmap_chunks_land_at_their_place_and_stop_at_the_end()
    {
        var bitmap = new byte[4]; // 32 Cluster
        Assert.Equal(16, WindowsVolume.CopyBitmapChunk(Reply(0, 32, 0x01, 0x80), bitmap)); // Antwort reicht nur für 16 Bits
        Assert.Equal(32, WindowsVolume.CopyBitmapChunk(Reply(16, 16, 0xFF, 0x0F), bitmap));
        Assert.Equal(new byte[] { 0x01, 0x80, 0xFF, 0x0F }, bitmap);
        Assert.Equal(-1, WindowsVolume.CopyBitmapChunk(Reply(32, 0), bitmap)); // keine Bits mehr
        // ragt über das Ende hinaus: nur bis zum letzten Byte kopieren
        Assert.Equal(48, WindowsVolume.CopyBitmapChunk(Reply(24, 64, 0xAA, 0xBB, 0xCC), bitmap));
        Assert.Equal(0xAA, bitmap[3]);
    }

    [Fact]
    public void Used_ranges_with_skipped_words_match_bit_by_bit()
    {
        var rnd = new Random(7);
        for (int round = 0; round < 300; round++)
        {
            var data = new byte[64];
            // lange leere und volle Strecken, dazwischen einzelne Bits
            for (int b = 0; b < data.Length; b++)
                data[b] = rnd.Next(4) switch { 0 => 0, 1 => 0xFF, 2 => (byte)rnd.Next(256), _ => data[Math.Max(0, b - 1)] };
            long start = rnd.Next(0, 3) * 64;
            var reply = Reply(start, data.Length * 8, data);
            long lcn = start + rnd.Next(0, 200), count = rnd.Next(1, (int)(start + data.Length * 8 - lcn) + 1);
            foreach (bool first in new[] { false, true })
            {
                var expect = new List<LcnRange>();
                long run = -1;
                for (long c = lcn; c < lcn + count; c++)
                {
                    long i = c - start;
                    bool set = (data[i >> 3] & (1 << (int)(i & 7))) != 0;
                    if (set && run < 0) run = c;
                    else if (!set && run >= 0) { expect.Add(new LcnRange(run, c - run)); run = -1; }
                    if (first && run >= 0) break;
                }
                if (run >= 0) expect.Add(new LcnRange(run, (first ? run + 1 : lcn + count) - run));
                Assert.Equal(expect, WindowsVolume.UsedFromReply(reply, lcn, count, first)!);
            }
        }
    }

    [Fact]
    public void Used_ranges_from_a_reply_include_the_last_cluster_and_unaligned_starts()
    {
        // Antwort ab Cluster 8: belegt sind 9, 10 und 23 (das letzte Bit der Antwort)
        var reply = Reply(8, 16, 0b0000_0110, 0b1000_0000);
        Assert.Equal([new LcnRange(9, 2), new LcnRange(23, 1)], WindowsVolume.UsedFromReply(reply, 8, 16, firstOnly: false)!);
        Assert.Equal([new LcnRange(10, 1)], WindowsVolume.UsedFromReply(reply, 10, 5, firstOnly: true)!);
        Assert.Empty(WindowsVolume.UsedFromReply(reply, 11, 12, firstOnly: false)!);
        Assert.Null(WindowsVolume.UsedFromReply(reply, 7, 2, firstOnly: false)); // vor dem Anfang der Antwort
        Assert.Null(WindowsVolume.UsedFromReply(reply, 20, 8, firstOnly: false)); // über das Ende hinaus
    }

    [Fact]
    public unsafe void Mft_reads_follow_the_runs_and_partial_clusters()
    {
        const int cluster = 4096;
        var disk = new byte[16 * cluster];
        for (int i = 0; i < disk.Length; i++) disk[i] = (byte)(i * 7 % 251);
        // MFT selbst zersplittert: VCN 0 liegt auf LCN 5, VCN 1 auf LCN 2
        var runs = new List<Extent> { new(0, 5, 1), new(1, 2, 1) };
        MftScanner.RawRead read = (offset, dest, length) => disk.AsSpan((int)offset, length).CopyTo(new Span<byte>(dest, length));
        var buf = new byte[2 * cluster];
        fixed (byte* p = buf)
        {
            MftScanner.ReadVirtual(runs, cluster, read, 0, p, 2 * cluster);
            Assert.True(buf.AsSpan(0, cluster).SequenceEqual(disk.AsSpan(5 * cluster, cluster)));
            Assert.True(buf.AsSpan(cluster, cluster).SequenceEqual(disk.AsSpan(2 * cluster, cluster)));

            // 1-KB-Datensatz mitten im Cluster, über die Grenze in den nächsten Abschnitt
            MftScanner.ReadVirtual(runs, cluster, read, 3 * 1024, p, 2048, allowPartialCluster: true);
            Assert.True(buf.AsSpan(0, 1024).SequenceEqual(disk.AsSpan(5 * cluster + 3 * 1024, 1024)));
            Assert.True(buf.AsSpan(1024, 1024).SequenceEqual(disk.AsSpan(2 * cluster, 1024)));

            byte* q = p;
            Assert.Throws<InvalidDataException>(() => MftScanner.ReadVirtual(runs, cluster, read, 1024, q, 1024));
            Assert.Throws<InvalidDataException>(() => MftScanner.ReadVirtual(runs, cluster, read, 2 * cluster, q, 1024));
        }
    }

    /// <summary>Server mit Teilbereichen; die erste Anfrage nach einem späteren Teil bricht nach der Hälfte ab.</summary>
    private sealed class RangeServer(byte[] data, bool ranges, long claimLength = -1) : HttpMessageHandler
    {
        public int Truncated;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var range = request.Headers.Range?.Ranges.Single();
            if (!ranges || range == null)
            {
                var all = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(data), RequestMessage = request };
                if (claimLength >= 0) all.Content.Headers.ContentLength = claimLength;
                return Task.FromResult(all);
            }
            long from = range.From!.Value, to = Math.Min(range.To ?? data.Length - 1, data.Length - 1);
            int len = (int)(to - from + 1);
            if (from > 0 && len > 2 && Interlocked.CompareExchange(ref Truncated, 1, 0) == 0) len /= 2; // Verbindung reißt ab
            var resp = new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = new ByteArrayContent(data, (int)from, len), RequestMessage = request };
            resp.Content.Headers.ContentRange = new ContentRangeHeaderValue(from, to, data.Length);
            return Task.FromResult(resp);
        }
    }

    private sealed class SilentServer : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new HttpResponseMessage();
        }
    }

    [Fact]
    public async Task Download_gives_up_when_the_server_never_answers()
    {
        var before = Download.IdleTimeout;
        Download.IdleTimeout = TimeSpan.FromMilliseconds(200);
        try
        {
            using var http = new HttpClient(new SilentServer());
            var run = Download.DownloadAsync(http, new Uri("https://example.invalid/x.zip"), Path.Combine(Path.GetTempPath(), "gimbo-nie"));
            Assert.Same(run, await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(20))));
            await Assert.ThrowsAsync<IOException>(() => run);
        }
        finally { Download.IdleTimeout = before; }
    }

    [Fact]
    public async Task Download_in_parts_resumes_a_broken_part_and_single_download_detects_a_short_body()
    {
        var data = new byte[20 * 1024 * 1024 + 123];
        new Random(7).NextBytes(data);
        string file = Path.Combine(Path.GetTempPath(), "gimbo-download-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var server = new RangeServer(data, ranges: true);
            using (var http = new HttpClient(server))
                await Download.DownloadAsync(http, new Uri("https://example.invalid/x.zip"), file);
            Assert.Equal(1, server.Truncated);
            Assert.True(File.ReadAllBytes(file).AsSpan().SequenceEqual(data));

            // ohne Teilbereiche: kürzer als angekündigt gilt nicht als fertig
            using var plain = new HttpClient(new RangeServer(data[..1000], ranges: false, claimLength: 2000));
            await Assert.ThrowsAsync<IOException>(() => Download.DownloadAsync(plain, new Uri("https://example.invalid/y.zip"), file));
        }
        finally { File.Delete(file); }
    }
}
