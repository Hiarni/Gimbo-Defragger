using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GimboDefragger.Core.Util;

/// <summary>Stage: alpha &lt; beta &lt; rc &lt; fertig, wichtig bei gleicher Nummer. LocalFile: statt Download (Tests von <see cref="AppUpdate.PrepareAsync"/>).
/// Signed: Prüfsumme trägt die Gimbo-Signatur, ohne sie wird ein Download nicht installiert.</summary>
public sealed record AppRelease(Version Version, Uri? ZipUrl = null, string? LocalFile = null, string? Sha256 = null, int Stage = AppUpdate.Final,
    bool Signed = false, string? Notes = null)
{
    public string VersionText => Version.ToString(3) + AppUpdate.StageSuffix(Stage);
}

public static partial class AppUpdate
{
    public const string Repo = "Hiarni/Gimbo-Defragger";
    public const string ExeName = "Gimbo Defragger.exe";
    public const string OldExeName = "GimboDefragger.exe";

    /// <summary>
    /// Setup-Fassung: native DLLs neben der EXE, statt sie nach %TEMP% zu entpacken, wo jedes Programm des Benutzers sie tauschen
    /// könnte. Ihr Update bringt sie im Update-Paket mit; welche, sagt das Paket (ein älterer Updater kennt künftige DLLs nicht).
    /// </summary>
    public static bool HasNativeFiles(string exePath) => SetupFolder(exePath) && NativeBeside(exePath);

    /// <summary>
    /// Liegen die DLLs neben der EXE und lädt sie sie auch von dort? Eine portable EXE, die über das Setup entpackt wurde, hat sie
    /// daneben, lädt aber ihre eigenen aus %TEMP%; das zeigt nur das laufende Programm (geladenes Modul), sonst zählt die Datei.
    /// </summary>
    public static bool NativeBeside(string exePath)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(exePath)) is not { Length: > 0 } dir || !File.Exists(Path.Combine(dir, NativeMarker))) return false;
        if (RunningExe is not { } run || !SameFile(exePath, run)) return true;
        return LoadedFrom(exePath, NativeMarker) != false;
    }

    /// <summary>Hat dieses Programm das Modul aus dem Ordner der EXE geladen? null: nicht geladen.</summary>
    internal static bool? LoadedFrom(string exePath, string module)
    {
        try
        {
            using var p = Process.GetCurrentProcess();
            foreach (ProcessModule m in p.Modules)
                if (string.Equals(m.ModuleName, module, StringComparison.OrdinalIgnoreCase))
                    return SameFile(m.FileName, Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exePath))!, module));
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException) { }
        return null;
    }

    /// <summary>DLL-Reste nur, wo Gimbos DLLs liegen oder gerade eingespielt werden: neben der portablen EXE (z. B. in „Downloads“)
    /// gehören „*.dll.old“ und „runtimes\“ anderen Programmen.</summary>
    private static bool OwnsNativeFiles(string exePath) =>
        HasNativeFiles(exePath) || (Path.GetDirectoryName(exePath) is { Length: > 0 } dir && SetupFolder(exePath)
            && (File.Exists(Path.Combine(dir, NativeMarker + ".new")) || File.Exists(Path.Combine(dir, NativeMarker + ".old"))));

    /// <summary>Für das laufende Programm zählt nur der Ordner des Setups: dieselbe WPF-DLL eines anderen Programms neben der
    /// portablen EXE machte sie sonst zur Setup-Fassung. Andere Pfade (Tests) entscheidet allein die Datei.</summary>
    private static bool SetupFolder(string exePath) =>
        RunningExe is not { } run || !SameFile(exePath, run) || (Automation.WindowsTasks.InstallDir() is { } setup && SameFile(exePath, Path.Combine(setup, ExeName)));

    /// <summary>Über die aufgelösten Pfade: auch über einen 8.3-Namen, ein subst-Laufwerk oder „C:\\Programme“ gestartet dieselbe Datei.</summary>
    public static bool SameFile(string a, string b) =>
        string.Equals(ProcessGuard.FinalPath(Path.GetFullPath(a)), ProcessGuard.FinalPath(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

    /// <summary>Pfad des laufenden Programms; über eine Verknüpfung gestartet der aufgelöste (setzt der Start).</summary>
    public static string? RunningExe { get; set; } = Environment.ProcessPath;

    // immer dabei: WPF zeichnet damit
    internal const string NativeMarker = "wpfgfx_cor3.dll";

    /// <summary>DLLs mit dieser Endung neben der EXE und unter runtimes\, sonst nirgends; nur wo Gimbos DLLs liegen (<see cref="OwnsNativeFiles"/>).</summary>
    private static List<string> NativeWith(string exePath, string suffix)
    {
        var found = new List<string>();
        if (Path.GetDirectoryName(exePath) is not { Length: > 0 } dir || !Directory.Exists(dir) || !OwnsNativeFiles(exePath)) return found;
        found.AddRange(Directory.GetFiles(dir, "*.dll" + suffix));
        var rt = Path.Combine(dir, "runtimes");
        if (Directory.Exists(rt)) found.AddRange(Directory.GetFiles(rt, "*.dll" + suffix, SearchOption.AllDirectories));
        return found;
    }

    [GeneratedRegex(@"v?(?<v>\d+\.\d+(?:\.\d+)?)", RegexOptions.IgnoreCase)]
    private static partial Regex VersionRx();

    public static Version? ParseVersion(string? text)
    {
        var m = VersionRx().Match(text ?? "");
        return m.Success && Version.TryParse(m.Groups["v"].Value, out var v) ? Norm(v) : null;
    }

    public static Version Norm(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));

    public const int Alpha = 0, Beta = 1, Rc = 2, Final = 3;

    [GeneratedRegex(@"\d+\.\d+(?:\.\d+)?-(?<s>[A-Za-z]+)", RegexOptions.IgnoreCase)]
    private static partial Regex StageRx();

    /// <summary>"0.9.1-beta+abc" → Beta; ohne Zusatz die fertige Version; ein unbekannter Zusatz ("-test") gilt als Alpha, nie als fertig.</summary>
    public static int ParseStage(string? text)
    {
        var m = StageRx().Match(text ?? "");
        if (!m.Success) return Final;
        return m.Groups["s"].Value.ToLowerInvariant() switch
        {
            "alpha" => Alpha,
            "beta" => Beta,
            "rc" => Rc,
            _ => Alpha,
        };
    }

    public static string StageSuffix(int stage) => stage switch
    {
        Alpha => "-alpha",
        Beta => "-beta",
        Rc => "-rc",
        _ => "",
    };

    /// <summary>Bei gleicher Nummer zählt die Stufe: 0.9.1 &gt; 0.9.1-beta &gt; 0.9.1-alpha.</summary>
    public static bool IsNewer(Version v, int stage, Version current, int currentStage)
    {
        int c = Norm(v).CompareTo(Norm(current));
        return c > 0 || (c == 0 && stage > currentStage);
    }

    /// <summary>Höchstens alle 20 h suchen; ein Zeitpunkt in der Zukunft (Uhr war falsch gestellt) sperrt die Suche nicht.</summary>
    public static bool SearchDue(DateTime last, DateTime now) => now - last > TimeSpan.FromHours(20) || last > now + TimeSpan.FromHours(1);

    public static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("GimboDefragger");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    /// <summary>Immer die Liste: ein neueres unsigniertes Release (gekapertes Konto) darf ein späteres signiertes nicht verdecken.</summary>
    public static readonly Uri ReleasesUrl = new($"https://api.github.com/repos/{Repo}/releases?per_page=100");

    /// <summary>Nur die Suche; der Client wartet für Downloads bis zu 15 Minuten.</summary>
    public static TimeSpan CheckTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <param name="package">Update-Paket mit den DLLs (Setup-Fassung) statt der portablen ZIP</param>
    /// <param name="includePrerelease">auch Vorabversionen: solange das Programm selbst eine ist, sollen Updates ankommen</param>
    public static Task<AppRelease?> CheckGitHubAsync(HttpClient http, CancellationToken ct = default, bool includePrerelease = true, bool package = false) =>
        CheckGitHubAsync(http, ReleasePublicKey, ct, includePrerelease, package);

    internal static async Task<AppRelease?> CheckGitHubAsync(HttpClient http, string publicKey, CancellationToken ct, bool includePrerelease, bool package)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(CheckTimeout);
        string json;
        try
        {
            using var resp = await http.GetAsync(ReleasesUrl, limit.Token).ConfigureAwait(false);
            if (resp.StatusCode == HttpStatusCode.NotFound)
                throw new InvalidOperationException(L.T("Auf GitHub ist keine Version abrufbar (Seite nicht öffentlich oder noch kein Release).",
                                                        "No version can be fetched from GitHub (page not public or no release yet)."));
            if (resp.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                throw new InvalidOperationException(RateLimitText(ResetTime(resp)));
            resp.EnsureSuccessStatusCode();
            json = await resp.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException(TimeoutText);
        }
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
        return doc.RootElement.EnumerateArray()
            .Select(e => ParseGitHub(e.GetRawText(), allowPrerelease: includePrerelease, publicKey, package))
            .Where(r => r is { Signed: true })
            .OrderByDescending(r => r!.Version)
            .ThenByDescending(r => r!.Stage)
            .FirstOrDefault();
    }

    private static string TimeoutText => L.T("GitHub antwortet nicht (Zeitüberschreitung).", "GitHub does not respond (timeout).");

    /// <summary>X-RateLimit-Reset (Unix-Zeit) in Ortszeit.</summary>
    private static DateTime? ResetTime(HttpResponseMessage resp)
    {
        if (resp.Headers.TryGetValues("X-RateLimit-Reset", out var values)
            && long.TryParse(values.FirstOrDefault(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var unix)
            && unix > 0 && unix < 253402300799)
            return DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime;
        return null;
    }

    private static string RateLimitText(DateTime? reset) => reset is { } r
        ? L.T($"GitHub-Abfragegrenze erreicht, bitte ab {r.ToString("HH:mm", L.Culture)} Uhr erneut versuchen.",
              $"GitHub request limit reached, please try again after {r.ToString("HH:mm", L.Culture)}.")
        : L.T("GitHub-Abfragegrenze erreicht, bitte in einer Stunde erneut versuchen.",
              "GitHub request limit reached, please try again in an hour.");

    /// <summary>Zweisprachig statt der englischen .NET-Texte; ct: ein Abbruch durch den Nutzer gilt nicht als Zeitüberschreitung.</summary>
    public static string Describe(Exception ex, CancellationToken ct = default)
    {
        if (ex is AggregateException { InnerExceptions.Count: 1 } agg) ex = agg.InnerExceptions[0];
        return ex switch
        {
            HttpRequestException { StatusCode: HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests } => RateLimitText(null),
            HttpRequestException { StatusCode: { } code } => L.T($"GitHub meldet Fehler {(int)code}.", $"GitHub reports error {(int)code}."),
            HttpRequestException => L.T("Keine Verbindung zu GitHub. Bitte Internetverbindung prüfen.", "No connection to GitHub. Please check the internet connection."),
            TimeoutException => TimeoutText,
            OperationCanceledException when !ct.IsCancellationRequested => TimeoutText,
            _ => ex.Message,
        };
    }

    /// <summary>
    /// ECDSA P-256, für alle Gimbo-Apps. Der private Schlüssel bleibt beim Maintainer: ein übernommenes GitHub-Konto allein
    /// kann so kein Update verteilen.
    /// </summary>
    internal const string ReleasePublicKey =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEY17IkfehibhVpfmGC4h0kt1b6QXaCzVynZzdr0Ibz7iSvvnkT+8VSGMuR5zUBccxXTsyIMCxtP+lw90BXVDVWg==";

    /// <summary>
    /// Unsichtbarer Block am Ende der Release-Notizen, je Paket „&lt;Name&gt; &lt;Signatur base64&gt;“,
    /// signiert über „&lt;Name&gt;\n&lt;sha256 klein&gt;“.
    /// </summary>
    internal static bool IsSigned(string? notes, string assetName, string sha256, string publicKey)
    {
        if (string.IsNullOrEmpty(notes)) return false;
        var match = Regex.Match(notes, $@"^{Regex.Escape(assetName)} ([A-Za-z0-9+/]+={{0,2}})\s*$", RegexOptions.Multiline);
        if (!match.Success) return false;
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
            return key.VerifyData(System.Text.Encoding.UTF8.GetBytes($"{assetName}\n{sha256.ToLowerInvariant()}"),
                Convert.FromBase64String(match.Groups[1].Value), HashAlgorithmName.SHA256);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return false;
        }
    }

    public static AppRelease? ParseGitHub(string json, bool allowPrerelease = false, string publicKey = ReleasePublicKey, bool package = false)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) return null;
        if (!allowPrerelease && root.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True) return null;
        string? tagName = root.TryGetProperty("tag_name", out var tag) ? tag.GetString() : null;
        // ab 1.0 markiert der Workflow auch „v3.1.0-beta“ nicht als Vorabversion: am Tag erkennen
        if (!allowPrerelease && ParseStage(tagName) < Final) return null;
        var version = ParseVersion(tagName);
        if (version is null || !root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        // nur ein Paket genau dieser Version: keine alte signierte ZIP unter neuem Tag, keine Vorabversion derselben Nummer
        // („…-v3.1.0-beta.zip“ unter „v3.1.0“), deren EXE sich ebenfalls als 3.1.0 meldet
        // „Update-…“ steht nach Namen sortiert hinter der portablen ZIP: Updater bis 3.0.4 nehmen die erste ZIP
        string wanted = package ? $"Update-Gimbo-Defragger-{tagName}.zip" : $"Gimbo-Defragger-{tagName}.zip";
        JsonElement? pick = null;
        foreach (var e in assets.EnumerateArray())
        {
            var name = e.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
            if (name.Equals(wanted, StringComparison.OrdinalIgnoreCase)) { pick = e; break; }
            // portabel: sonst die erste ZIP (unsigniert, abgelehnt mit Hinweis); die Setup-Fassung braucht ihre DLLs
            if (!package) pick ??= e;
        }
        if (pick is { } a)
        {
            var name = a.GetProperty("name").GetString() ?? "";
            var url = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) uri = null;
            var digest = a.TryGetProperty("digest", out var g) ? g.GetString() : null;
            var sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..].ToLowerInvariant() : null;
            var notes = root.TryGetProperty("body", out var b) ? b.GetString() : null;
            bool signed = sha is { Length: 64 } && name.Equals(wanted, StringComparison.OrdinalIgnoreCase) && IsSigned(notes, name, sha, publicKey);
            if (uri != null) return new AppRelease(version, ZipUrl: uri, Sha256: sha, Stage: ParseStage(tagName), Signed: signed, Notes: notes);
        }
        return null;
    }

    public static Version? ExeVersion(string exe)
    {
        try
        {
            var info = FileVersionInfo.GetVersionInfo(exe);
            return ParseVersion(info.ProductVersion) ?? ParseVersion(info.FileVersion);
        }
        catch
        {
            return null;
        }
    }

    public static AppRelease? NewerThan(Version current, int currentStage, params AppRelease?[] found) =>
        found.Where(r => r is not null && IsNewer(r.Version, r.Stage, current, currentStage))
             .OrderByDescending(r => r!.Version).ThenByDescending(r => r!.Stage).FirstOrDefault();

    public static async Task<string> PrepareAsync(HttpClient? http, AppRelease release, string exePath, IProgress<double>? progress = null, CancellationToken ct = default, IProgress<string>? detail = null)
    {
        if (release.LocalFile is null && !release.Signed)
            throw new InvalidOperationException(L.T($"Das Update {release.VersionText} hat keine gültige Gimbo-Signatur und wird darum nicht installiert. Es wurde nichts geändert. Bitte später erneut versuchen.",
                                                    $"Update {release.VersionText} has no valid Gimbo signature and is therefore not installed. Nothing was changed. Please try again later."));
        var dir = Path.GetDirectoryName(exePath)!;
        var newExe = exePath + ".new";
        var download = Path.Combine(dir, $".gimbo-update-{Guid.NewGuid().ToString("N")[..6]}.zip");
        try
        {
            Discard(exePath);
            string source;
            if (release.LocalFile is { } local)
            {
                source = local;
            }
            else if (release.ZipUrl is { } url && http is not null)
            {
                await Download.DownloadAsync(http, url, download, st =>
                {
                    if (st.Fraction >= 0) progress?.Report(Math.Min(0.9, st.Fraction * 0.9));
                    detail?.Report(st.Text);
                }, ct: ct).ConfigureAwait(false);
                source = download;
            }
            else
            {
                throw new InvalidOperationException(L.T("Keine Quelle für das Update.", "No source for the update."));
            }

            DeleteFile(newExe);
            // einmal öffnen und bis nach dem Auspacken gegen Schreiben sperren: sonst ließe sich das geprüfte Paket dazwischen tauschen
            await using (var fs = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                // ohne Prüfsumme (nur lokale Testdateien) entscheidet die Versionsprüfung unten
                if (release.Sha256 is { Length: 64 } expected)
                {
                    string actual = Convert.ToHexString(await SHA256.HashDataAsync(fs, ct).ConfigureAwait(false)).ToLowerInvariant();
                    if (actual != expected)
                        throw new InvalidOperationException(L.T("Das heruntergeladene Update ist beschädigt (Prüfsumme stimmt nicht). Es wurde nichts geändert.",
                                                                "The downloaded update is damaged (checksum mismatch). Nothing was changed."));
                    fs.Position = 0;
                }
                using var zip = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: true);
                // nur das Programm selbst, keine beliebige andere .exe im Paket
                var entry = zip.Entries.FirstOrDefault(e => e.Name.Equals(ExeName, StringComparison.OrdinalIgnoreCase))
                            ?? zip.Entries.FirstOrDefault(e => e.Name.Equals(OldExeName, StringComparison.OrdinalIgnoreCase))
                            ?? throw new InvalidOperationException(L.T("Im Update fehlt das Programm.", "The update does not contain the program."));
                entry.ExtractToFile(newExe);
                ExtractNativeFiles(zip, exePath);
            }
            // eine schreibgeschützte Quelle vererbt das Attribut; die EXE ließe sich beim nächsten Update nicht löschen
            ClearReadOnly(newExe);
            FlushToDisk(newExe);

            CheckExe(newExe);
            var got = ExeVersion(newExe);
            if (got is null || got < Norm(release.Version))
                throw new InvalidOperationException(L.T($"Das Update hat nicht die erwartete Version {release.VersionText} (gefunden: {got?.ToString(3) ?? "keine"}). Es wurde nichts geändert.",
                                                        $"The update does not have the expected version {release.VersionText} (found: {got?.ToString(3) ?? "none"}). Nothing was changed."));
            progress?.Report(1);
            return newExe;
        }
        catch
        {
            try { Discard(exePath); } catch { }
            throw;
        }
        finally
        {
            try { DeleteFile(download); } catch { }
        }
    }

    /// <summary>Vor dem Tausch wirklich auf die Platte: das Umbenennen überlebt einen Stromausfall sonst eher als der Inhalt, und statt Gimbo läge eine leere Datei da.</summary>
    private static void FlushToDisk(string file)
    {
        using var h = File.OpenHandle(file, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
        RandomAccess.FlushToDisk(h);
    }

    private static void ClearReadOnly(string file)
    {
        try
        {
            var a = File.GetAttributes(file);
            if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(file, a & ~FileAttributes.ReadOnly);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Auch schreibgeschützte (sonst bliebe eine .exe.old liegen, und jedes weitere Update scheiterte).</summary>
    private static void DeleteFile(string file)
    {
        if (!File.Exists(file)) return;
        ClearReadOnly(file);
        File.Delete(file);
    }

    /// <summary>
    /// DLLs aus dem Update-Paket als „.new“ neben die EXE (nur dort und unter runtimes\). Ohne DLLs nur für die portable Fassung,
    /// sonst liefe die neue EXE mit den alten DLLs der Setup-Fassung.
    /// </summary>
    private static void ExtractNativeFiles(ZipArchive? zip, string exePath)
    {
        var dir = Path.GetDirectoryName(exePath)!;
        var written = new List<string>();
        try
        {
            ExtractNativeFiles(zip, exePath, dir, written);
        }
        catch
        {
            // eigene Reste selbst entfernen: das Aufräumen danach kennt ohne die Marker-DLL keine fremden von eigenen
            foreach (var f in written) try { DeleteFile(f); } catch { }
            throw;
        }
    }

    private static void ExtractNativeFiles(ZipArchive? zip, string exePath, string dir, List<string> written)
    {
        int found = 0;
        bool marker = false;
        foreach (var e in zip?.Entries ?? (IEnumerable<ZipArchiveEntry>)[])
        {
            var rel = e.FullName.Replace('/', '\\');
            if (!rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
            var parts = rel.Split('\\');
            if (Path.IsPathRooted(rel) || parts.Any(p => p is "" or "." or "..") || parts.Length > 1 && !parts[0].Equals("runtimes", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(L.T("Das Update enthält eine Datei an falscher Stelle. Es wurde nichts geändert.",
                                                        "The update contains a file in the wrong place. Nothing was changed."));
            var path = Path.Combine(dir, rel) + ".new";
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // vorher merken und überschreiben: ein abgebrochenes Entpacken räumt sonst ohne Marker-DLL niemand mehr weg
            written.Add(path);
            e.ExtractToFile(path, overwrite: true);
            ClearReadOnly(path);
            FlushToDisk(path);
            using (var fs = File.OpenRead(path))
                if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z')
                    throw new InvalidOperationException(L.T("Das Update ist unvollständig.", "The update is incomplete."));
            found++;
            marker |= parts.Length == 1 && rel.Equals(NativeMarker, StringComparison.OrdinalIgnoreCase);
        }
        if (found == 0 && HasNativeFiles(exePath))
            throw new InvalidOperationException(L.T("Dieses Paket ist für die portable Fassung. Für die installierte bitte das Setup verwenden. Es wurde nichts geändert.",
                                                    "This package is for the portable version. Please use the setup for the installed one. Nothing was changed."));
        if (found != 0 && !marker)
            throw new InvalidOperationException(L.T("Das Update ist unvollständig.", "The update is incomplete."));
    }

    /// <summary>Vorbereitetes, nicht eingespieltes Update verwerfen (EXE und DLLs „.new“).</summary>
    public static void Discard(string exePath)
    {
        DeleteFile(exePath + ".new");
        foreach (var p in NativeWith(exePath, ".new")) DeleteFile(p);
    }

    public static void CheckExe(string file)
    {
        var fi = new FileInfo(file);
        if (!fi.Exists || fi.Length < 1_000_000)
            throw new InvalidOperationException(L.T("Das Update ist unvollständig.", "The update is incomplete."));
        using var fs = fi.OpenRead();
        if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z')
            throw new InvalidOperationException(L.T("Das Update ist kein Windows-Programm.", "The update is not a Windows program."));
    }

    // DLLs, die das letzte Swap neu hinzugefügt hat (Setup ohne DLLs aus älteren Versionen): Unswap entfernt sie wieder
    private static readonly List<string> _added = new();

    /// <summary>EXE und vorbereitete DLLs tauschen; scheitert eine, kommt alles Getauschte zurück.</summary>
    public static void Swap(string exePath, string newExe)
    {
        var files = new List<(string Target, string New)> { (exePath, newExe) };
        files.AddRange(NativeWith(exePath, ".new").Select(n => (n[..^4], n)));
        var done = new List<string>();
        lock (_added) _added.Clear();
        try
        {
            foreach (var (target, next) in files)
            {
                SwapOne(target, next);
                done.Add(target);
            }
        }
        catch
        {
            foreach (var t in done) try { UnswapOne(t); } catch { }
            throw;
        }
    }

    private static void SwapOne(string target, string next)
    {
        if (!File.Exists(target))
        {
            File.Move(next, target);
            lock (_added) _added.Add(target);
            return;
        }
        var old = target + ".old";
        MoveAsideOld(old);
        File.Move(target, old);
        try
        {
            File.Move(next, target);
        }
        catch
        {
            File.Move(old, target);
            throw;
        }
    }

    /// <summary>Nicht löschbar (läuft noch, Virenscanner): eindeutig umbenennen, das geht auch bei laufender EXE; sonst scheiterte jedes
    /// weitere Update. <see cref="CleanupOld"/> räumt später auf.</summary>
    private static void MoveAsideOld(string old)
    {
        try
        {
            DeleteFile(old);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            File.Move(old, old + "." + Guid.NewGuid().ToString("N")[..6]);
        }
    }

    /// <summary>Macht <see cref="Swap"/> rückgängig; scheitert der zweite Schritt, kommt die neue Datei zurück, damit nie gar keine EXE dasteht.</summary>
    public static void Unswap(string exePath)
    {
        // EXE zuerst: scheitert sie, bleiben die neuen DLLs bei der neuen EXE
        UnswapOne(exePath);
        string[] added;
        lock (_added) added = [.. _added];
        foreach (var p in NativeWith(exePath, ".old").Select(o => o[..^4]).Concat(added)) try { UnswapOne(p); } catch { }
    }

    private static void UnswapOne(string target)
    {
        bool added;
        lock (_added) added = _added.Remove(target);
        var old = target + ".old";
        if (added)
        {
            DeleteFile(target);
            return;
        }
        if (!File.Exists(old)) return;
        var next = target + ".new";
        DeleteFile(next);
        File.Move(target, next);
        try
        {
            MoveWithRetry(old, target);
        }
        catch
        {
            // sonst fehlte die Datei, und nach dem Beenden startete nichts mehr
            try { MoveWithRetry(next, target); } catch { }
            throw;
        }
        try { DeleteFile(next); } catch { }
    }

    private static void MoveWithRetry(string from, string to, int attempts = 4)
    {
        for (var i = 1; ; i++)
        {
            try
            {
                File.Move(from, to);
                return;
            }
            catch (Exception ex) when (i < attempts && ex is IOException or UnauthorizedAccessException)
            {
                // Virenscanner oder Explorer halten die Datei oft nur kurz fest
                Thread.Sleep(150 * i);
            }
        }
    }

    public static void CleanupOld(string exePath)
    {
        // Tausch abgebrochen, nachdem die EXE schon neu war (Absturz, Strom weg): die restlichen DLLs nachziehen statt sie zu löschen,
        // sonst bliebe die neue EXE bis zum nächsten Release bei alten DLLs (diese Sitzung hat die alten schon geladen, ab dem nächsten Start passt es)
        // nur wenn die EXE schon getauscht ist (Swap beginnt mit ihr, die .exe.new ist dann weg); liegt noch eine .exe.new, sind die
        // .dll.new ein nie eingespieltes nächstes Update und die .old ein Rest von früher
        if (File.Exists(exePath + ".old") && !File.Exists(exePath + ".new"))
            try
            {
                foreach (var n in NativeWith(exePath, ".new"))
                    try { SwapOne(n[..^4], n); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        foreach (var f in new[] { exePath + ".old", exePath + ".new" })
        {
            try { DeleteFile(f); } catch { }
        }
        try
        {
            foreach (var f in NativeWith(exePath, ".old").Concat(NativeWith(exePath, ".new")).Concat(NativeWith(exePath, ".old.*")))
                try { DeleteFile(f); } catch { }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        // Reste abgebrochener Downloads und umbenannte alte Versionen („<exe>.old.xxxxxx“); eine gerade geschriebene Datei ist gesperrt und bleibt
        try
        {
            if (Path.GetDirectoryName(exePath) is { Length: > 0 } dir && Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, ".gimbo-update-*").Concat(Directory.GetFiles(dir, ".gimbo-schreibtest-*"))
                                           .Concat(Directory.GetFiles(dir, Path.GetFileName(exePath) + ".old.*")))
                {
                    try { DeleteFile(f); } catch { }
                }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    public static bool CanWrite(string exePath)
    {
        try
        {
            var test = Path.Combine(Path.GetDirectoryName(exePath)!, $".gimbo-schreibtest-{Guid.NewGuid().ToString("N")[..6]}");
            File.WriteAllText(test, "");
            File.Delete(test);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
