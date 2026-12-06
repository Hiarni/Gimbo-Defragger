using GimboDefragger.Core.Util;

namespace GimboDefragger.Core.Health;

/// <summary>Was ein SMART-Wert bedeutet und ab wann er bedenklich ist (für Tooltips).</summary>
public static class SmartExplain
{
    public static string Ata(int id) => id switch
    {
        1 => L.T("Wie oft beim Lesen ein Fehler korrigiert werden musste. Bei vielen Herstellern (z. B. Seagate) ist der Rohwert ein interner Zähler und für sich allein nicht aussagekräftig; wichtig ist der normierte Wert gegenüber der Grenze.",
                 "How often errors had to be corrected while reading. With many vendors (e.g. Seagate) the raw value is an internal counter and meaningless on its own; what matters is the normalised value against the threshold."),
        3 => L.T("Wie lange die Platte braucht, bis sie auf Drehzahl ist. Steigt der Wert deutlich an, kann der Motor nachlassen.", "How long the disk takes to spin up. A clear rise can mean the motor is weakening."),
        4 => L.T("Wie oft der Motor gestartet und gestoppt wurde. Normaler Verschleißzähler.", "How often the motor started and stopped. A normal wear counter."),
        5 => L.T("Defekte Sektoren, die die Platte durch Reservesektoren ersetzt hat. Sollte 0 sein. Steigt der Wert, verschlechtert sich die Oberfläche: Daten sichern und die Platte beobachten.",
                 "Bad sectors the disk has replaced with spare ones. Should be 0. If it rises, the surface is degrading: back up and keep an eye on the disk."),
        7 => L.T("Fehler beim Positionieren des Lesekopfs. Wie bei der Lesefehlerrate zählt bei vielen Herstellern nur der normierte Wert.", "Errors positioning the read head. As with the read error rate, many vendors only make the normalised value meaningful."),
        9 => L.T("Wie viele Stunden die Platte insgesamt eingeschaltet war. Zeigt das Alter, kein Fehler.", "Total hours the drive has been powered on. Shows its age, not an error."),
        10 => L.T("Wie oft der Motor einen zweiten Anlauf brauchte. Sollte 0 sein; mehr deutet auf Probleme mit Motor oder Stromversorgung.", "How often the motor needed a second attempt to spin up. Should be 0; more points to motor or power problems."),
        12 => L.T("Wie oft das Laufwerk eingeschaltet wurde.", "How often the drive was powered on."),
        170 or 180 => L.T("Wie viele Reserveblöcke noch frei sind, um verschlissene Speicherzellen zu ersetzen. Sinkt der normierte Wert stark, nähert sich die SSD ihrem Ende.", "How many spare blocks are left to replace worn cells. If the normalised value drops a lot, the SSD is nearing its end."),
        171 or 175 => L.T("Wie oft das Beschreiben einer Speicherzelle fehlschlug. Sollte 0 sein.", "How often programming a memory cell failed. Should be 0."),
        181 => L.T("Wie oft das Beschreiben einer Speicherzelle fehlschlug. Sollte 0 sein. Bei Crucial C300/m4 zählt der Wert stattdessen nicht 4K-ausgerichtete Zugriffe (kein Defekt).",
                   "How often programming a memory cell failed. Should be 0. On Crucial C300/m4 it counts non-4K-aligned accesses instead (not a defect)."),
        172 or 182 => L.T("Wie oft das Löschen eines Blocks fehlschlug. Sollte 0 sein.", "How often erasing a block failed. Should be 0."),
        173 or 177 => L.T("Wie gleichmäßig die SSD ihre Zellen abnutzt bzw. wie oft sie im Mittel gelöscht wurden. Der normierte Wert sinkt mit dem Verschleiß.", "How evenly the SSD wears its cells or how often they were erased on average. The normalised value drops with wear."),
        174 or 192 => L.T("Wie oft der Strom ohne ordnungsgemäßes Herunterfahren weg war. Kein Defekt, kann aber Daten kosten.", "How often power was lost without a proper shutdown. Not a defect, but it can cost data."),
        179 => L.T("Wie viele Reserveblöcke bereits verbraucht sind. Sollte niedrig bleiben.", "How many spare blocks are already used. Should stay low."),
        183 => L.T("Blöcke, die im Betrieb als defekt erkannt wurden. Sollte 0 sein. Bei Intel- und Crucial/Micron-SSDs zählt der Wert stattdessen, wie oft die SATA-Verbindung langsamer geschaltet wurde (kein Defekt).",
                   "Blocks found to be bad during operation. Should be 0. On Intel and Crucial/Micron SSDs it counts how often the SATA link was downshifted instead (not a defect)."),
        184 => L.T("Fehler auf dem Weg der Daten durch den Zwischenspeicher der Platte. Sollte 0 sein; mehr ist ein ernstes Warnzeichen.", "Errors in the data path through the drive's cache. Should be 0; more is a serious warning sign."),
        187 => L.T("Fehler, die die Platte selbst nicht mehr korrigieren konnte. Sollte 0 sein; jeder Wert darüber kann bedeuten, dass Daten nicht mehr lesbar waren.", "Errors the drive could not correct itself. Should be 0; anything above can mean data could not be read."),
        188 => L.T("Abgebrochene Befehle wegen Zeitüberschreitung. Einzelne sind meist harmlos, viele deuten auf Kabel, Netzteil oder Platte.", "Commands aborted due to timeouts. A few are usually harmless, many point to cable, power supply or drive."),
        189 => L.T("Schreibvorgänge, bei denen der Kopf zu hoch flog (Erschütterung, Verschleiß).", "Writes where the head flew too high (vibration, wear)."),
        190 or 194 => L.T("Temperatur der Platte. HDDs fühlen sich bei 30–45 °C wohl, SSDs bis etwa 60 °C; dauerhaft mehr verkürzt die Lebensdauer.", "Drive temperature. HDDs like 30–45 °C, SSDs up to about 60 °C; permanently higher shortens their life."),
        191 => L.T("Erkannte Erschütterungen oder Stöße.", "Detected shocks or vibration."),
        193 or 225 => L.T("Wie oft die Köpfe geparkt und wieder geladen wurden. Laufwerke sind meist für 300 000 bis 600 000 Zyklen ausgelegt.", "How often the heads were parked and loaded again. Drives are usually rated for 300,000 to 600,000 cycles."),
        195 => L.T("Fehler, die die Fehlerkorrektur der Platte beheben konnte. Hoher Rohwert ist bei vielen Herstellern normal.", "Errors fixed by the drive's error correction. A high raw value is normal with many vendors."),
        196 => L.T("Wie oft die Platte versucht hat, Sektoren umzulagern. Sollte 0 sein.", "How often the drive tried to remap sectors. Should be 0."),
        197 => L.T("Sektoren, die beim Lesen Probleme machten und auf Umlagerung warten. Sollte 0 sein; solche Sektoren können unlesbar sein. Daten sichern!", "Sectors that had read problems and are waiting to be remapped. Should be 0; such sectors may be unreadable. Back up your data!"),
        198 => L.T("Sektoren, die bei der Selbstprüfung nicht korrigiert werden konnten. Sollte 0 sein; ein ernstes Warnzeichen.", "Sectors that could not be corrected during self-test. Should be 0; a serious warning sign."),
        199 => L.T("Übertragungsfehler zwischen Platte und PC. Fast immer Kabel oder Anschluss, nicht die Platte selbst.", "Transfer errors between drive and PC. Almost always the cable or port, not the drive itself."),
        200 => L.T("Fehler beim Schreiben. Sollte niedrig bleiben.", "Errors while writing. Should stay low."),
        202 or 231 or 232 or 233 => L.T("Verbleibende bzw. verbrauchte Lebensdauer der Speicherzellen laut Hersteller. Der normierte Wert zählt meist von 100 abwärts.", "Remaining or used life of the memory cells according to the vendor. The normalised value usually counts down from 100."),
        220 => L.T("Verschiebung der Scheiben gegenüber der Achse, etwa nach einem Stoß.", "Shift of the platters relative to the spindle, e.g. after a shock."),
        222 or 240 => L.T("Stunden, in denen die Köpfe über den Scheiben arbeiteten.", "Hours the heads were working over the platters."),
        230 => L.T("Herstellerspezifisch (bei WD/SanDisk-SSDs Lebensdauerschutz, bei HDDs Kopfsignal).", "Vendor specific (drive life protection on WD/SanDisk SSDs, head amplitude on HDDs)."),
        234 or 235 => L.T("Herstellerspezifische Zähler zum Verschleiß der Speicherzellen.", "Vendor-specific counters on memory cell wear."),
        241 => L.T("Insgesamt geschriebene Datenmenge. Je nach Hersteller in Sektoren, GB oder anderen Einheiten.", "Total amount of data written. Depending on the vendor in sectors, GB or other units."),
        242 => L.T("Insgesamt gelesene Datenmenge (Einheit je nach Hersteller).", "Total amount of data read (unit depends on the vendor)."),
        _ => L.T("Herstellerspezifischer Wert ohne einheitliche Bedeutung. Wichtig ist nur, dass der normierte Wert über der Grenze bleibt.", "Vendor-specific value without a standard meaning. What matters is that the normalised value stays above the threshold."),
    };

    public static string Columns => L.T(
        "Wert: normiert vom Hersteller (meist 100 oder 200 = bestens, sinkt mit Verschleiß). Tiefst: schlechtester je gemessener Wert. Grenze: fällt der Wert darauf oder darunter, gilt das Attribut als ausgefallen. Rohwert: der tatsächliche Zähler (z. B. Stunden, Sektoren, °C).",
        "Value: normalised by the vendor (usually 100 or 200 = best, drops with wear). Worst: lowest value ever measured. Threshold: if the value reaches it or falls below, the attribute counts as failed. Raw: the actual counter (e.g. hours, sectors, °C).");

    public static string Nvme(string key) => key switch
    {
        "warning" => L.T("Meldet die SSD selbst einen kritischen Zustand (zu wenig Reserve, Temperatur, nur noch lesbar, Sicherungskondensator). Muss „keine“ sein.", "Whether the SSD itself reports a critical state (low spare, temperature, read-only, backup capacitor). Must be “none”."),
        "temp" => L.T("Aktuelle Temperatur. NVMe-SSDs drosseln meist ab etwa 70–80 °C.", "Current temperature. NVMe SSDs usually throttle from about 70–80 °C."),
        "spare" => L.T("Anteil der noch freien Reserveblöcke. Fällt er unter die Grenze, ist die SSD am Ende ihrer Lebensdauer.", "Share of spare blocks still available. If it falls below the threshold, the SSD is at the end of its life."),
        "used" => L.T("Geschätzter Verschleiß laut Hersteller: 100 % heißt, die zugesagte Schreibmenge ist erreicht (die SSD läuft oft noch weiter).", "Estimated wear according to the vendor: 100 % means the rated write volume has been reached (the SSD often keeps working)."),
        "read" => L.T("Insgesamt gelesene Datenmenge.", "Total amount of data read."),
        "written" => L.T("Insgesamt geschriebene Datenmenge. Vergleiche mit der TBW-Angabe des Herstellers.", "Total amount of data written. Compare with the vendor's TBW rating."),
        "hours" => L.T("Stunden, die die SSD eingeschaltet war.", "Hours the SSD has been powered on."),
        "cycles" => L.T("Wie oft die SSD eingeschaltet wurde.", "How often the SSD was powered on."),
        "unsafe" => L.T("Wie oft der Strom ohne Herunterfahren weg war (Absturz, Stromausfall, Taste gedrückt). Kein Defekt, aber ein Risiko für Daten.", "How often power was lost without shutting down (crash, outage, power button). Not a defect, but a risk for data."),
        "media" => L.T("Nicht behebbare Daten- oder Integritätsfehler. Sollte 0 sein; mehr ist ein ernstes Warnzeichen.", "Unrecoverable data or integrity errors. Should be 0; more is a serious warning sign."),
        "errlog" => L.T("Einträge im Fehlerprotokoll der SSD. Oft harmlose Befehlsfehler, nur bei schnellem Anstieg prüfen.", "Entries in the SSD's error log. Often harmless command errors; only check if it rises fast."),
        "warntime" => L.T("Minuten über der Warntemperatur. Sollte 0 oder sehr niedrig sein; sonst Kühlung prüfen.", "Minutes above the warning temperature. Should be 0 or very low; otherwise check cooling."),
        "crittime" => L.T("Minuten über der kritischen Temperatur. Sollte 0 sein.", "Minutes above the critical temperature. Should be 0."),
        _ => "",
    };
}
