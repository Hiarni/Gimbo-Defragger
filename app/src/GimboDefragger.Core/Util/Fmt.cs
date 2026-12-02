namespace GimboDefragger.Core.Util;

public static class Fmt
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB"];

    public static System.Globalization.CultureInfo De => L.Culture;

    public static string Size(double bytes) => double.IsNaN(bytes) || bytes <= 0 ? "-" : Bytes((long)bytes);

    public static string Time(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0 || seconds > 359999) return "--:--:--";
        var s = (long)Math.Floor(seconds);
        return $"{s / 3600:00}:{s % 3600 / 60:00}:{s % 60:00}";
    }

    public static string Bytes(long bytes)
    {
        if (bytes < 0) bytes = 0;
        double v = bytes;
        int u = 0;
        while (v >= 1024 && u < Units.Length - 1) { v /= 1024; u++; }
        string num = u == 0 ? v.ToString("0", L.Culture) : v.ToString(v >= 100 ? "0" : v >= 10 ? "0.0" : "0.00", L.Culture);
        return $"{num} {Units[u]}";
    }

    public static string Number(long n) => n.ToString("N0", L.Culture);

    public static string Percent(double fraction, int decimals = 1) =>
        (fraction * 100).ToString(decimals == 0 ? "0" : "0." + new string('0', decimals), L.Culture) + " %";

    /// <summary>Dauer kurz, mit geschützten Leerzeichen (Zahl und Einheit werden nie getrennt umbrochen).</summary>
    public static string Duration(TimeSpan t)
    {
        const char nb = '\u00A0';
        if (t.TotalSeconds < 1) return $"<{nb}1{nb}s";
        if (t.TotalMinutes < 1) return $"{(int)t.TotalSeconds}{nb}s";
        if (t.TotalHours < 1) return $"{(int)t.TotalMinutes}{nb}min{nb}{t.Seconds:00}{nb}s";
        return $"{(int)t.TotalHours}{nb}h{nb}{t.Minutes:00}{nb}min";
    }

    public static string Speed(double bytesPerSecond) => Bytes((long)bytesPerSecond) + "/s";
}
