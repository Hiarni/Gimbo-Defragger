<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Änderungen

**Alle Neuerungen im Gimbo Defragger, die neueste Version zuerst.**

[Download](../../releases) · [README](README.md)

</div>

## 3.27.0

- **Neues Design „Warm“:** heller Grund in Leinen und Braun, für alle Fenster, die Laufwerkskarte, Hinweise, den Infobereich und das Berichtsfenster
- **Design wählbar:** Automatisch, Hell, Warm oder Dunkel; „Automatisch“ hieß bisher „Wie Windows“

## 3.26.0

- **Neue Oberfläche:** Im Stil von Gimbo Bench, dunkel und hell, auch Infobereich, Hinweise, Dialoge und Berichte
- **Seitenleiste nach Wahl:** Mit Beschriftung oder nur mit Symbolen, per Knopf in der Leiste oder in den Einstellungen
- **Infobereich:** Die Karte zeigt laufende Laufwerke mit Fortschritt und hat Knöpfe, das Symbol zeigt den Fortschritt als Ring
- **Verlauf und Updates:** Vier Kennzahlen über dem Verlauf; Updates installiert Gimbo selbst, meldet sie nur oder lässt sie dir ganz

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-62.svg" alt="62 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Mehr Schutz davor, dass andere Programme Ordner oder den Browser des Berichtsfensters unterschieben |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Große Dateien bleiben nach „Lücken schließen“ nicht mehr in zwei Stücken, wenn ein anderes Programm dazwischenkommt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Defragmentieren zählt gelöschte und schon zusammengefügte Dateien richtig |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Gewählte kleine und von Windows gepackte Dateien bekommen eine ehrliche Meldung |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Ein Dateisystemfehler nach einer Pause hält den Lauf an, Verschobenes steht im Verlauf |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eben frei gewordener Platz wird besser gemieden, bis Windows ihn freigibt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Schätzung für Startdateien stimmt, kaputte Zeitstempel brechen das Einlesen nicht ab |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Ausschlüsse und gewählte Dateien wirken auch bei Dateien mit mehreren Namen (harte Links) |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Optimieren verschiebt bei einem weiteren Lauf auf unveränderter Platte nicht mehr dieselben Dateien (fast volle Platten ab 90 % ausgenommen) |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | „Lücken schließen“: der Balken steht nicht mehr so früh voll und zählt auch Dateien vom Ende der Platte |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Zwei Windows-Konten optimieren dasselbe Laufwerk nicht mehr gleichzeitig, das zweite wartet |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Eine ganz verbrauchte SSD gilt nicht mehr als gesund |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Crucial MX500: kein falscher Alarm mehr wegen eines einzelnen „schwebenden Sektors“ |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | SSDs von WD und SanDisk zeigen nicht mehr immer 0 % Verschleiß |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Keine falschen SMART-Warnungen mehr bei einigen Seagate-, SK-hynix- und OCZ-Laufwerken, NVMe-Warnungen nennen den Grund |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Laufwerk prüfen: sagt, wenn Windows kleine Fehler gleich behoben hat, und nennt für exFAT den passenden Reparaturbefehl |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Von Windows gleich behobene Dateisystemfehler stehen auch im Verlauf |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach herunterfahren“ greift nicht mehr sofort, wenn der PC gerade erst aufgewacht ist |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wartet nach einem Lauf noch eine Danach-Aktion (z. B. Herunterfahren), bleibt sie sichtbar und lässt sich mit „Nichts“ aufheben |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Nach einer wegen Hitze nachgeholten Pflege beendet sich Gimbo wieder von selbst |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Der PC schläft nicht mehr ein, während „Danach herunterfahren“ auf ein abkühlendes Laufwerk wartet |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ist ein anderes Windows-Konto geöffnet und nicht gesperrt, schaltet Gimbo den PC nicht aus und startet keine Leerlauf-Pflege |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Leerlauf-Pflege beginnt nicht, solange eine Danach-Aktion auf Ruhe wartet |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Klickst du kurz vor der Pflege auf Analysieren, wartet sie die Analyse ab, statt das Laufwerk auszulassen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Danach: eine neue Wahl gilt auch, wenn schon ein Herunterfahren wartet, auch über den Infobereich |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine abgezogene USB-Platte bleibt in der Automatik gewählt |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wegen Hitze verschobene Pflege wird auch nach kurzem Abstecken nachgeholt |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle stoppen“ gilt auch für wartende unterbrochene Läufe |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle pausieren“ gilt auch für Laufwerke, die gerade erst vorbereitet werden, und wird von Akku- und Nutzungspausen nicht aufgehoben |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Zeitplan: Aufgaben eines gelöschten Kontos werden ersetzt, und Gimbo sagt es, wenn eine Aufgabe unter dem falschen Konto nie liefe |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle stoppen“ gilt auch für die wegen Hitze verschobene Pflege |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein kurz getrenntes Laufwerk wird weiter gepflegt, statt still auszufallen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine in Windows deaktivierte oder veränderte Zeitplan-Aufgabe wird erkannt und neu eingetragen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Lässt sich „Fortsetzen nach Neustart“ nicht eintragen, sagt Gimbo es |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Fortsetzen nach Neustart: ein beim Start gerade beschäftigtes Laufwerk kommt noch in derselben Sitzung dran |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Scheitert der Neustart nach einem nächtlichen Update, kommt eine Meldung statt eines wartenden Fensters |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Die Update-Suche läuft auch, wenn Gimbo tagelang offen ist |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Der Hinweis auf eine neue Version verschwindet nach dem Update |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Antwortet der Server beim Update gar nicht, bricht der Download nach kurzer Zeit ab und versucht es neu, statt bis zu 15 Minuten zu warten |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Nach einem Stromausfall mitten im Update ist die neue Version vollständig auf der Platte |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Eine Neuinstallation nach einem abgebrochenen Update wird nicht mehr durch alte Reste gestört |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Zersplitterte SSDs stehen im Bericht nicht mehr rot da, obwohl alles in Ordnung ist |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Auch später gespeicherte Nachtberichte öffnen sich |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Der Laufwerksbericht bleibt nach dem Neueinlesen beim gewählten Laufwerk |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Ein gescheiterter automatischer Lauf nennt im Verlauf, was schon verschoben wurde, auch bei gesetztem Probelauf |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Gesamtbericht: „alle gesund“ steht nur noch da, wenn es Gesundheitswerte gibt |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Ist der eingestellte Berichtsordner nicht nutzbar, sagt Gimbo es einmal, statt still den Standardordner zu nehmen |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Beenden wartet auf einen Bericht, der noch auf ein schlafendes Netzlaufwerk soll |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | „1 Datei“ statt „1 Dateien“ in der Karte |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Fenster schließen ohne Infobereich beendet Gimbo sauber, statt unsichtbar hängen zu bleiben |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Karte: der Hinweis am Kästchen zeigt nach einem Laufwerkswechsel nichts Falsches mehr |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Probelauf und Kästchengröße werden sofort gespeichert |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Deinstallieren beendet Gimbo auch bei einem zweiten angemeldeten Windows-Konto und lässt keine Dateien liegen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Befehlszeile mit --exit: Exit-Code 1, wenn ein Auftrag nicht oder nicht ganz ging |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Taskleiste: kein zweiter Knopf mehr neben dem angehefteten Symbol, ältere angeheftete Symbole werden angepasst |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Maximiertes Fenster: eine automatisch ausgeblendete Taskleiste kommt am Bildschirmrand wieder hervor |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Verlauf: in schmalen Fenstern bleiben alle Spalten sichtbar |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Karte am Infobereich passt auch bei vielen Laufwerken auf den Bildschirm |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Von Windows gesperrte Laufwerke (z. B. Xbox-Spiele): der Hinweis in der Karte ist ganz lesbar |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Strg+Klick auf das gewählte Laufwerk hebt die Auswahl nicht mehr auf |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Nach dem Umbenennen eines Laufwerks zeigt auch der Seitentitel den neuen Namen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Zeitplan: ein Unterstrich im Laufwerksnamen bleibt sichtbar |

</details>

## 3.25.1

- **Geschützter Start:** Zeitplan, Autostart, Startmenü und Deinstallieren laufen über einen kleinen Starter, der eingeschleuste .NET-Variablen entfernt
- **Große Dateien wie bei Windows:** Stücke ab 64 MB bleiben liegen, eine gewachsene VM-Datei wird nicht mehr ganz neu geschrieben
- **Zu warm? Später:** Ist eine Festplatte beim Termin zu warm, holt Gimbo die Pflege nach 45 Minuten nach
- **Herunterfahren ohne Zwang:** Andere Programme verlieren keine ungespeicherten Daten mehr, Updates kommen auch bei reinen Zeitplan-Starts an

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-148.svg" alt="148 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Umgebungsvariablen des Benutzers können den Browser des Berichtsfensters, der mit Adminrechten läuft, nicht mehr umlenken |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ein Programm ohne Adminrechte kann Gimbos Dateizugriffe im Benutzerprofil nicht mehr über einen Abzweig auf Systemdateien umlenken |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Deinstallieren löscht einen Datenordner nicht mehr, den ein anderes Programm vorab angelegt hat (das Löschen mit Adminrechten ließ sich dort umlenken) |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Zeitplan und Autostart gelten nicht mehr für einen Ordner unter „Programme“, den alle Benutzer ändern dürfen |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Die portable Fassung trägt für Autostart, Zeitplan und Fortsetzen nur noch die installierte Gimbo-EXE ein, nie ein Programm, das ein anderes Programm in eine Aufgabe geschrieben hat |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Das Update-Paket lässt sich zwischen Prüfung und Auspacken nicht mehr austauschen |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ein untergeschobener Bericht kann beim Öffnen nicht mehr von selbst den Browser starten |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Eine nach „Programme“ kopierte portable Version bekommt keine Aufgaben mit Adminrechten mehr (sie lädt Programmteile aus dem Temp-Ordner) |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Eine über die Installation entpackte portable Version bekommt keine Aufgaben mit Adminrechten mehr (sie lädt ihre Programmteile aus dem Temp-Ordner) |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Unter Windows 10 fehlt ein Schutz von Windows; Zeitplan, Autostart und Fortsetzen mit Adminrechten gibt es dort nicht mehr, Gimbo sagt warum |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Zeitplan, Autostart und Fortsetzen starten Gimbo über einen kleinen Starter, sodass andere Programme über .NET-Umgebungsvariablen nichts mehr mit Adminrechten anstellen können |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ein eigener Berichtsordner an einem nur für Administratoren beschreibbaren Ort wird nicht mehr genutzt |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ziehen von Dateien ins Fenster entfernt (Programme ohne Adminrechte konnten Gimbo darüber abstürzen lassen); einzelne Dateien gehen per Rechtsklick im Explorer |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Auch Starts über Startmenü, Desktop, Win+R, Explorer-Menü und Gimbos Neustart laufen über den Starter, der die .NET-Variablen des Benutzers entfernt |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Nach einem Update aus dem Programm starten auch Startmenü, Desktop und Win+R über den geschützten Starter |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Will Windows das Laufwerk reparieren (nach einem Absturz), verschiebt Gimbo nichts und sagt, wie man repariert; von Dateien belegte Cluster gelten nie als frei |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Nach einem Update aus dem Programm läuft auch das Deinstallieren über den Starter (ohne die .NET-Variablen des Benutzers) |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Deinstallieren entfernt den Explorer-Eintrag auch bei anderen angemeldeten Konten |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Bemerkt Windows mitten im Lauf Fehler im Dateisystem, hört Gimbo sofort auf zu verschieben |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Unter Windows 10 lässt sich der Schutz vor untergeschobenen Verknüpfungen nicht mehr über einen umgebogenen Benutzerordner umgehen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Nach dem Löschen einer kleinen Datei schreibt „Lücken schließen“ keine großen Dateien mehr neu, nur um ein paar KB Lücke zu füllen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | „Mit Gimbo defragmentieren“ mit sehr vielen gewählten Dateien beginnt ohne lange Wartezeit |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | „Startdateien nach vorn“ legt alle Startdateien nach vorn, auch wenn eine davon zersplittert weiter hinten lag |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | „Große Dateien nach hinten“ wirkt auch auf älteren HDDs, auf denen schon bis ans Ende gewöhnliche Dateien liegen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Defragmentieren legt zersplitterte große alte Dateien gleich ans Ende, statt sie vorn zusammenzufügen, die nachfolgende Optimierung schreibt sie nicht noch einmal |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Ein einziger Optimieren-Lauf bringt alle großen alten Dateien ans Ende, auch die, die erst nach dem Lücken schließen Platz finden |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Nach dem Löschen einer kleinen Datei schreibt Optimieren nicht mehr dutzende MB, weil Dateien dahinter nach hinten ausweichen und gleich wieder zurückkommen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Besteht ein Laufwerk knapp über 60 % aus großen alten Dateien, holt Optimieren sie nicht mehr nach vorn (und später wieder zurück) |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine große Datei am Ende des Laufwerks (z. B. eine VM), die einmal geändert wurde, wandert nicht mehr nach vorn und Wochen später wieder zurück |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine große Datei mit kleinem Rest woanders (z. B. eine gewachsene VM-Datei) wird nicht mehr ganz neu geschrieben und löst keine Pflege mehr aus |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Der Fortschrittsbalken beim Optimieren bleibt nicht mehr lange bei 96–98 % stehen und läuft nicht mehr zurück |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Große Dateien in großen Stücken werden nicht mehr ganz neu geschrieben, und die Nachtpflege läuft ihretwegen nicht mehr jede Nacht ohne Wirkung |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Hat ein anderes Programm seit der Analyse Platz belegt, scheitern die folgenden Dateien nicht mehr eine nach der anderen daran |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Auf sehr großen Festplatten (ab etwa 20 TB) stimmt der Fortschrittsbalken beim Optimieren wieder |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Boot-Optimieren verschiebt bei einem zweiten Lauf ohne Änderung nicht mehr dieselben Startdateien |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | „Lücken schließen“ nennt das Wachstum der Wiederherstellungspunkte als ungefähren Wert statt als Obergrenze, die nicht immer hielt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Der Fortschritt bei „Lücken schließen“ springt am Ende nicht mehr von etwa 60 % auf 100 % |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Große Dateien aus schnellen Ordnern kommen beim Optimieren gleich nach vorn, der nächste Lauf schreibt sie nicht noch einmal |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Optimieren schreibt große, alte Dateien nicht mehr zweimal im selben Lauf (weniger Schreiblast auf vollen Laufwerken) |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine defekte Stelle im freien Platz lässt nicht mehr jede Datei als gesperrt enden, die dorthin sollte |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Syslinux-Bootlader (ldlinux.sys) bleibt auch in Unterordnern liegen, der Stick startet weiter |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Die Zahl der Dateien und Ordner stimmt jetzt, auch kleine und leere Dateien zählen mit |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Wird ein USB-Stick während der Analyse abgezogen, meldet Gimbo das statt eines unvollständigen Ergebnisses |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Gimbo verschiebt nie etwas auf Platz, den ein zusätzlicher Datenstrom einer Datei belegt, auch wenn die Belegung nach einem Absturz falsch ist |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | „Dateien“ zählt jetzt wirklich auch die kleinen Dateien, die ganz in der MFT liegen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Stoppt Gimbo wegen Fehlern im Dateisystem mitten in einer Datei, stimmen Karte und freier Platz trotzdem |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Nach einem Absturz mit fehlerhafter Belegungstabelle schreibt Gimbo nicht mehr in die Stückliste stark zersplitterter Dateien oder in benannte Datenströme |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine stark zersplitterte Riesendatei auf fast voller Platte wird nicht mehr minutenlang ohne Fortschritt umgerechnet |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Gesunde Crucial- und Intel-SSDs gelten nicht mehr wegen herstellereigener SMART-Werte als „Auffällig“ |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | NVMe-SSDs in USB-Gehäusen ohne Zustandsdaten zeigen keine falsche Warnung zur Reserve mehr |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Antwortet eine angeschlagene Platte vor dem Lauf nicht, gilt ihre bekannte Warnung weiter und die Automatik schreibt nicht ungefragt darauf |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Der Hinweis auf verschlechterte SMART-Werte verspricht keine Rückfrage mehr, wenn „Gesundheit prüfen“ aus ist |
| <picture><img src="https://img.shields.io/badge/Laufwerkszustand-EF4444?style=flat-square" alt="Laufwerkszustand"></picture> | Eine gehaltene Laufwerkswarnung übernimmt die neue Temperatur und hängt bei Laufwerken ohne SMART-Werte nicht mehr fest |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach herunterfahren“ (oder Energiesparen) fällt nach kurzen Läufen und bei einer Wahl während des Laufs nicht mehr aus |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Unterbrochene Läufe gehen nach einem Neustart auch dann weiter, wenn beim Anmelden zuerst eine geplante Pflege oder eine eigene Aufgabe startet |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine während des Laufs gewählte Danach-Aktion (z. B. Herunterfahren) wartet wieder so lange auf Ruhe wie vorgesehen statt nur 2 Minuten |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach: Programm schließen“ schließt Gimbo nicht mehr, während ein Dialog offen ist (z. B. Regeln); die Eingabe bleibt, ein Hinweis sagt es |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wer „Mit Windows starten“ während eines Laufs ausschaltet, verliert das Weitermachen nach einem Neustart nicht mehr |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Autostart oder Zeitplan ausschalten meldet einen Fehler, wenn die Aufgabenplanung nicht antwortet, statt die Aufgabe still stehen zu lassen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Beim Öffnen einer Seite während der Analyse vor der Pflege bleibt keine überflüssige Aufgabe „Fortsetzen“ mehr zurück |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Meldet sich der Zeitplan, während Gimbo nur zum Fortsetzen läuft, fällt die Pflege nicht mehr still aus |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach“ im Infobereich, gewählt erst nach dem Ende des Laufs, wird nicht mehr zur dauerhaften Einstellung |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein unterbrochener Lauf geht nicht mehr verloren, wenn eine andere Platte denselben Laufwerksbuchstaben bekommt oder auf dem Laufwerk Dateien einzeln defragmentiert werden |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein TRIM-Lauf verdrängt kein unterbrochenes Optimieren desselben Laufwerks mehr |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein wartendes Herunterfahren oder ein wartender Ruhezustand fällt nicht mehr aus, weil ein unterbrochener Lauf fortgesetzt wird |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wird „Danach“ erst nach dem Stoppen eines Laufwerks gewählt, gilt die Wahl jetzt für die übrigen Laufwerke |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Leerlauf ab“ ist jetzt mindestens 2 Minuten, die Leerlauf-Pflege hält sich bei 1 Minute nicht mehr sofort selbst an |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wer von einer alten Version aktualisiert, behält Zeitplan und Autostart; fehlende Programmteile werden gleich zum Nachinstallieren angeboten |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Hatte die geplante Pflege nichts zu tun, bleibt „letzte Pflege“ danach richtig stehen (die Leerlauf-Pflege liest nicht am selben Tag alles neu ein) |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein einzeln pausiertes oder fortgesetztes Laufwerk wird nicht mehr von der Pause bei PC-Nutzung oder Akku überstimmt |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Nach dem Stoppen eines Laufwerks zählt nur eine neue Danach-Wahl für diesen Lauf, nicht eine Änderung auf der Einstellungsseite |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein für einen Lauf gewähltes Herunterfahren fällt nicht mehr aus, weil kurz danach die geplante Pflege startet |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Unterbrochene Läufe werden auch fortgesetzt, wenn Gimbo nur dafür startete, während eine Danach-Aktion noch wartete |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle stoppen“ verhindert auch ein aufgeschobenes „Danach“ (Gimbo schließt sich nicht mehr trotzdem) |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Schließen nach der wartenden Zeitplan-Pflege übergeht deren Herunterfahren nicht mehr |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Nachgeholtes Herunterfahren wartet wie sonst auf Ruhe und zeigt die Berichte des Laufs von Hand, wenn es ausfällt |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Zeitplan-Start ohne Arbeit beendet sich nicht mehr, bevor unterbrochene Läufe weitergehen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein fortgesetzter Lauf, dessen Laufwerk kurz belegt war, wird in derselben Sitzung erneut versucht |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Im Akkubetrieb pausiert die Akku-Prüfung von Hand fortgesetzte Läufe nicht gleich wieder |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Die Aufgabe „Fortsetzen“ wird beim Start angelegt, wenn sie fehlt (sonst ging nach einem Neustart nichts weiter) |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach: Herunterfahren“ schließt andere Programme nicht mehr ohne Speichern; lehnt Windows ab, meldet Gimbo das |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein zweites Admin-Konto löscht oder übernimmt Zeitplan und Autostart des ersten nicht mehr; Gimbo sagt, wem die Aufgabe gehört |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Startet während des Wartens auf einen späten Bericht ein neuer Lauf, fährt Gimbo nicht mitten hinein herunter |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Der Hinweis bei offenem Dialog nennt „Danach: Programm beenden“ wie das Menü |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Hält ein Programm das Herunterfahren auf, meldet Gimbo das beim nächsten Start und zeigt die Berichte |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Energiesparen und Ruhezustand nach einem Lauf warten eine fällige Zeitplan-Pflege ab, statt sie ausfallen zu lassen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Startet die geplante Pflege, bevor der Infobereich bereit ist, bleibt Gimbo nicht mehr danach offen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Die Grenze der Automatik nimmt keine ungültige Eingabe mehr an |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Die Pflege läuft nicht mehr zweimal kurz hintereinander (nachgeholter Termin kurz vor dem nächsten, Leerlauf über Mitternacht) |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Notebook im Akkubetrieb verpasst den geplanten Termin nicht mehr; Gimbo wartet mit der Pause bei Akku selbst auf Netzstrom |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ist ein Laufwerk beim Termin zu warm, holt Gimbo die Pflege nach 45 Minuten nach (bis zu 6 Stunden lang), statt sie bis zum nächsten Termin ausfallen zu lassen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach: Herunterfahren“ (oder Ruhezustand, Beenden) nach einer Zeitplan-Pflege wartet, bis eine wegen Hitze verschobene Nachholung erledigt ist |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach: Herunterfahren“ nach einem Lauf von Hand wartet ebenfalls, bis eine wegen Hitze verschobene Pflege nachgeholt ist |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Danach: Programm beenden“ schließt Stunden später nicht mehr das Fenster, in dem gerade gearbeitet wird |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wartet „Danach“ nach einem Lauf von Hand auf eine Nachholung wegen Hitze, sagt Gimbo das und zeigt die Berichte gleich |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Eine fertige Version bekommt keine Beta mehr als Update angeboten |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Das automatische Update startet Gimbo nicht mehr neu, während jemand im Fenster arbeitet; dann erscheint nur der Hinweis |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Eine ältere Installation ohne Programmteile neben der EXE sieht „Programmteile nachinstallieren“ statt „Neue Version verfügbar“ für die Version, die schon läuft |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Gimbo löscht neben der portablen EXE keine fremden Sicherungsdateien („*.dll.old“) mehr |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Eine künftige Beta verdeckt für fertige Versionen kein Update mehr |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Das automatische Update startet Gimbo nicht mehr neu, während „Danach“ noch auf Ruhe wartet oder ein Dialog offen ist |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Die portable Fassung fasst beim Update keine fremden DLL-Dateien in ihrem Ordner (z. B. „Downloads“) mehr an |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Die Setup-Fassung wird auch erkannt, wenn sie über einen anderen Pfad gestartet wurde (z. B. ein subst-Laufwerk) |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Eine Testversion mit unbekanntem Zusatz gilt nicht mehr als fertige Version (Beta-Nutzer bleiben nicht darauf hängen) |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Automatische Updates werden nachgeholt, sobald niemand arbeitet, statt erst am nächsten Tag |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Scheitert nach einem automatischen Update der Neustart, versucht Gimbo es nicht mehr jede Stunde erneut |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Bricht ein Update mitten im Austausch ab (z. B. Stromausfall), werden die restlichen Programmteile beim nächsten Start nachgezogen |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Ein neueres Release ohne gültige Signatur blockiert spätere signierte Updates nicht mehr |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Scheitert der Neustart nach einem Update, gilt die gewählte Danach-Aktion (z. B. Herunterfahren) weiter |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Mit „Updates automatisch“ kommen neue Versionen auch an, wenn Gimbo nur über den Zeitplan startet |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Ein automatisches Update startet Gimbo nicht mehr neu, während eine Nachholung wegen Hitze oder ein zurückgehaltenes Herunterfahren wartet |
| <picture><img src="https://img.shields.io/badge/Updates-10B981?style=flat-square" alt="Updates"></picture> | Ein Update vor dem Herunterfahren oder Beenden kommt zuverlässig an, und Beenden bricht keinen laufenden Download mehr ab |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Der Hinweis „in wenige große Stücke zusammengelegt“ steht im Optimieren-Bericht nur noch einmal |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Berichte in Ordnern mit „%“ im Namen öffnen richtig (im Browser) statt als leeres oder falsches Fenster |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Eine Datei, die erst keinen Platz fand und dann in wenige große Stücke gelegt wurde, steht im Bericht nicht mehr zugleich als übersprungen |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Im schmalen Berichtsfenster (z. B. halber Bildschirm) ist die ganze Werkzeugleiste erreichbar, Ordner und Browser werden nicht mehr abgeschnitten |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Im schmalen Berichtsfenster verdrängt der Hinweis nach dem PDF-Speichern keine Knöpfe mehr |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Liegt der Berichtsordner auf einem schlafenden Netzlaufwerk, friert das Fenster nach einem Lauf nicht mehr über eine Minute ein, sondern meldet es |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Im Bericht steht ein SMART-Hinweis jetzt blau wie in der App statt grün wie „OK“ |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Schläft das Netzlaufwerk mit den Berichten, sagt die Berichtsseite das statt „keine Berichte“, nichts friert mehr ein, und nachts wird der Bericht trotzdem gespeichert |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Bei einem Bericht oder einem Laufwerk steht jetzt „1 Bericht“ und „1 Laufwerk“ |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Ein Nachtbericht für ein schlafendes Netzlaufwerk geht nicht mehr verloren, wenn Gimbo danach endet oder den PC ausschaltet |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Öffnen, Anzeigen und Löschen in der Berichtsliste frieren bei schlafendem Netzlaufwerk nicht mehr ein |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Die Prognose rät nicht mehr zu „nichts zu tun“, wenn das Laufwerk schon über der Schwelle liegt |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Befehl mit --exit (z. B. aus einer eigenen Aufgabe) schließt Gimbo nicht mehr, wenn man das Fenster inzwischen geöffnet hat |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein zweiter Auftrag „Mit Gimbo defragmentieren“ für ein Laufwerk, das gerade arbeitet, meldet das jetzt, statt still zu verschwinden |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Befehl mit --exit und „Danach herunterfahren“ beendet Gimbo erst, nachdem die Aktion ausgeführt oder ausgelassen wurde |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Relative Pfade bei --files gelten wieder ab dem Ordner, aus dem Gimbo aufgerufen wurde |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Befehlszeile: Hilfe, Fortschritt und Ergebnis erscheinen wieder in der Konsole |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Fehlt das Programm, meldet der Start das, statt still nichts zu tun |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Nach dem Deinstallieren bleibt kein Starter im Programmordner zurück |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Schließen der Konsole oder Strg+C beendet Gimbo nicht mehr mitten in einem Befehlszeilen-Lauf |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Einstellungen nennen die Grenze von 500 Läufen im Verlauf |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Zieht das Setup aus einem alten Ordner um, bleiben dort keine Update-Reste mehr liegen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Skripte mit --exit warten nicht mehr auf Update-Suche und Download |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Das Setup löscht eine alte Kopie außerhalb von „Programme“ nicht mehr selbst (ein anderes Konto hätte das umlenken können), sondern bittet darum |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Laufwerke neu laden“ friert das Fenster nicht mehr ein, wenn eine Platte erst anlaufen muss |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Fenstergröße ändern ruckelt auf großen Laufwerken nicht mehr, die Clusterkarte wird nur noch bei Bedarf neu aufgebaut |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Wer Gimbo öffnet, während es sich gerade beendet und zugleich der Zeitplan kommt, sieht danach das Fenster |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Das Infobereich-Menü zeigt beim Einlesen vor einer Pflege nicht mehr „Bereit“ und bietet Stopp an |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Design wie Windows“ folgt auch nach dem Start im Infobereich dem aktuellen Windows-Design und bleibt bei den dunklen Designs Glow und Captured Motion dunkel |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Das Infobereich-Menü zählt eine Analyse von Hand neben einer laufenden Pflege nicht mehr mit |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Dunkle Kontrastdesigns: Berichtsfenster und Dialoge bleiben dunkel |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Ein maximiertes Fenster kommt aus dem Infobereich maximiert zurück |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Nach einem Explorer-Absturz bleibt das geholte Fenster nach einem Zeitplan-Lauf offen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Startet Gimbo bei der Anmeldung im Infobereich, bleibt kein zusätzlicher Taskleistenknopf mehr stehen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Nach dem Beenden bleibt kein Update-Hinweis stehen, dessen Knopf nichts mehr tut |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Balken und Restzeit bei „Lücken schließen“ und „Optimieren“ springen am Ende nicht mehr von etwa 50 % auf 100 % |

</details>

## 3.0.6

- **Installierte Fassung abgeschottet:** Programmteile nur noch aus „Programme“, nicht aus dem Temp-Ordner; ihr Update bringt sie mit
- **Verlässlicher bei fremden Löschungen:** löscht ein anderes Programm Dateien, gelten andere nicht mehr als gesperrt

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-8.svg" alt="8 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Die installierte Fassung lud Programmteile mit Adminrechten aus dem Temp-Ordner, den jedes Programm des Benutzers verändern kann; sie liegen jetzt unter „Programme“, und ihr Update bringt sie mit |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Eine Umgebungsvariable des Benutzers konnte fremden Code in das mit Adminrechten laufende Programm laden |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Löschte ein anderes Programm kurz vor oder während des Laufs Dateien, galten viele andere fälschlich als gesperrt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Sehr stark zerstückelte große Dateien brauchten beim Verschieben viel Speicher |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | „Vor dem ersten Optimieren prüfen“ galt je Laufwerksbuchstabe; eine neue Platte unter demselben Buchstaben wird jetzt wieder zuerst geprüft |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Der Fragmentierungsverlauf bekam doppelte Punkte, und der Stand zeigte die Zeit von jetzt statt der letzten echten Messung |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Wer während der Frage „Neu starten?“ im Infobereich „Beenden“ wählte, bekam trotzdem einen Neustart |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Beim Einstecken einer anlaufenden USB-Platte fror das Fenster kurz ein |

</details>

## 3.0.4

- **Berichtsfenster abgeschottet:** Browserdaten nur für Administratoren, lädt nichts aus dem Internet
- **Bericht passend zur Danach-Aktion:** Schlafen oder Ausschalten lässt Berichte zu, ein Update behält die Aktion

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-14.svg" alt="14 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Beim Beiseitelegen einer kaputten Einstellungsdatei und beim Wiederherstellen einer Sicherung konnte Gimbo über eine Datei-Verknüpfung in fremde Dateien schreiben |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Programme ohne Adminrechte konnten die Browserdaten des Berichtsfensters verändern, das mit Adminrechten läuft; sie liegen jetzt in einem Ordner nur für Administratoren unter ProgramData |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Beim Verwerfen einer bereitgelegten Wiederherstellung ließ sich das Löschen mit Adminrechten in fremde Ordner umlenken |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Das Berichtsfenster lädt keine eingebetteten Seiten und nichts aus dem Internet mehr, nur den Bericht selbst |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Berichte gingen beim Beenden, bei einem Update oder vor dem Herunterfahren auf |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Nach Datei-Aufträgen und vor „Programm schließen“ gingen Berichte auf; bei mehreren Laufwerken zeigt Gimbo jetzt die Seite Berichte statt vieler Fenster, und fällt der Ruhezustand aus, weil jemand am PC arbeitet, gehen die Berichte doch auf |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Leiste „Danach:“ und Tray zeigten bei TRIM, Prüfen, Leerlauf und Fortsetzen eine falsche Aktion |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Update mitten im Lauf vergaß, was danach geschehen soll (Ruhezustand, Herunterfahren …) |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Update nahm auch ein Paket an, dessen Name die Version nur enthielt, etwa eine Beta unter dem fertigen Tag |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Neuerungen eines Updates, das nur Fehler behebt, zeigten „Keine Versionshinweise“ |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Deinstallieren ließ Reste abgebrochener Updates im Programmordner liegen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Beim Lückenschließen blieb eine Datei für den ganzen Durchgang liegen, wenn Windows gerade frei gewordene Cluster noch nicht hergab; Gimbo wartet jetzt so lange wie beim Zusammenfügen der MFT und versucht es später erneut |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Bei einer unvollständig gelesenen Belegungstabelle hätten belegte Bereiche als frei gegolten; Gimbo liest das Laufwerk dann über die Ordner ein |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | War ein Verlauf beschädigt und die Sicherung half aus, konnte das nächste Speichern die neuere, beschädigte Fassung ohne Spur verdrängen; sie wird jetzt beiseitegelegt |

</details>

## 3.0.3

- **Bericht nach dem Lauf:** Öffnet nach selbst gestarteten Läufen, nicht nach Zeitplan, Leerlauf oder `--exit`

## 3.0.2

- **Neuerungen beim Update:** *Einstellungen → Über* zeigt die Hauptneuerungen und wie viele Fehler behoben sind
- **Changelog in der App:** Alle Versionen zum Aufklappen unter *Einstellungen → Über*, auch ohne Internet
- **Icon ohne G:** Das Gimbo-Symbol ist ruhiger und auf einen Blick zu erkennen

## 3.0.1

- **Signierte Updates:** Gimbo installiert nur Updates, deren Signatur zum Gimbo-Schlüssel des Entwicklers passt

## 3.0.0

- **Gründlich überprüft:** Über 100 Fehler behoben, 250 Tests
- **Sicherer mit Adminrechten:** Geschützte Aufträge, Zeitplan und Autostart starten nur Gimbo unter „Programme“
- **Portable Version ohne Zeitplan:** Zeitplan, Autostart und Fortsetzen gibt es nur noch mit dem Setup
- **Große, alte Dateien bleiben hinten:** Lücken schließen und Defragmentieren holen sie nicht mehr nach vorn
- **Ein Maß für die Fragmentierung:** Gezählt wird nur, was sich beheben lässt
- **Befehlszeile mit `--exit`:** Keine Rückfragen, im Zweifel bleibt das Laufwerk unangetastet

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-30.svg" alt="30 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle stoppen“ und Beenden hielten wartende Pflege und spätere Aufträge nicht zuverlässig an |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Nach einem Neustart oder Update gingen Zeitplan-Starts und Aufträge verloren, die in der Zwischenzeit kamen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein abgebrochenes Herunterfahren ließ Gimbo ohne Symbol und Fenster zurück |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Die Nachtpflege arbeitete mit einer Analyse von vor Tagen, wenn das Fenster offen geblieben war |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Scheiterte die Analyse eines Laufwerks, wurde es still übergangen oder nach altem Stand gepflegt |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Laufwerk, das nicht eingelesen werden konnte, wurde nicht gemeldet, wenn andere Laufwerke liefen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Alle Laufwerke“ wurde zur festen Liste, sobald ein USB-Stick nicht angehakt war |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Fehlte die Windows-Aufgabe des Zeitplans, merkte Gimbo es nicht |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Fortsetzen nach einem Neustart konnte auf einem anderen Laufwerk mit demselben Buchstaben weitermachen oder ewig stehen bleiben |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Lücken schließen holte große, alte Dateien vom Ende nach vorn, das nächste Optimieren schob sie wieder zurück |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Ausnahmen und schnelle Ordner ohne Laufwerksbuchstaben oder mit „\“ am Ende griffen nicht |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Muster wie *.bak trafen auch Ordner und schlossen damit deren ganzen Inhalt aus |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Optimieren zerlegte manche Dateien zweimal, Nacharbeit zählte sie doppelt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine gelöschte oder geänderte Datei galt für den Rest des Laufs als gesperrt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Auf einem schreibgeschützten Datenträger wartete der Lauf bei jeder Datei erneut |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Boot-Optimierung brachte die Ladereihenfolge durcheinander, wenn eine Datei schon vorn lag |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Eine stark zerstreute MFT ließ sich nicht vollständig einlesen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Die Windows-Analyse gesperrter Laufwerke wurde nur auf Deutsch und Englisch verstanden |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ein Programm ohne Adminrechte konnte über Verknüpfungen in Gimbos Ordnern Dateien anderswo überschreiben oder löschen lassen |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ein Programm ohne Adminrechte konnte sich als laufendes Gimbo ausgeben und Aufträge annehmen |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Ohne Rückfrage (Befehlszeile mit --exit) startete Lücken schließen trotz Wiederherstellungspunkten |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Wiederherstellen spielte kaputte oder fremde Verlaufsdateien ein, das Programm stürzte danach ab |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Sichern speicherte still einen alten Stand, wenn die aktuellen Einstellungen nicht gespeichert werden konnten |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Deinstallieren ließ angehaltene Läufe und Reste eines Updates zurück |
| <picture><img src="https://img.shields.io/badge/Gesundheit-14B8A6?style=flat-square" alt="Gesundheit"></picture> | Temperatur und Verschleiß wurden auf der Laufwerksseite nach anderen Grenzen gefärbt als im SMART-Fenster |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Der Berichtsordner wuchs ohne Ende; jetzt räumt Gimbo alte, automatisch gespeicherte Laufwerksberichte auf |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Fremde HTML-Dateien im Berichtsordner erschienen in der Berichtsliste |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Bestens in Ordnung“ erschien auch über der Grenze der Automatik |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Eine gestoppte Analyse beim Pflegen meldete „Alles in Ordnung“ |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Schalter und Felder der Einstellungen hatten keinen Namen für die Sprachausgabe |

</details>

## 2.3.4

- **Update und Zeitplan ohne Temp-Dateien:** Nichts läuft mehr über Dateien, die andere Programme ändern könnten
- **Aufträge nur von Gimbo selbst:** Sie zählen nur, wenn ein Programm mit Adminrechten sie angelegt hat

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-13.svg" alt="13 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein Zeitplan-Start oder Auftrag, der während eines Neustarts kam, ging in den letzten Sekunden davor noch verloren |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Kam während eines Update-Neustarts der Zeitplan, beendete sich Gimbo nach der Pflege und verschwand aus dem Infobereich |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein beim Start fortgesetzter Lauf kam der geplanten Pflege in die Quere; nachts wartete dann eine Rückfrage auf Antwort |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Dauerte die Analyse beim Start über 5 Minuten, fiel die große Platte aus der geplanten Pflege |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ließ sich beim Wiederherstellen eine Datei nicht überschreiben, blieb ein halber Stand ohne Hinweis zurück |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Auf Laufwerken mit gesperrter Belegungsabfrage (z. B. Xbox-Spiele) scheiterte das Zusammenfügen der MFT immer wieder mit „bitte neu analysieren“ |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Nach geänderten Ausschlüssen stand das Fenster beim Start eines Laufs auf großen Laufwerken einige Sekunden still |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Partitionen derselben Festplatte wurden gleichzeitig analysiert und brauchten zusammen länger |
| <picture><img src="https://img.shields.io/badge/Gesundheit-14B8A6?style=flat-square" alt="Gesundheit"></picture> | Eine NVMe-SSD mit Reserve genau auf der Grenze (oft 0 % / 0 %) galt als kritisch und wurde nicht mehr gepflegt |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Schalter „Pause bei PC-Nutzung“ im Infobereich und auf der Seite Zeitplan zeigten Verschiedenes |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Nach geänderten Laufwerksregeln blieb die Empfehlung bis zum Seitenwechsel veraltet |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Legende der Karte ging nur mit der Maus, Symbolknöpfe hatten keinen Namen für die Sprachausgabe |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Karte zeichnete während eines Laufs ständig das ganze Bild neu, auch bei minimiertem Fenster |

</details>

## 2.3.3

- **Wiederherstellen sicherer:** Beschädigter Verlauf stört nicht, neuere Einstellungen werden nie überschrieben
- **Berichtsfenster ohne Skripte:** Fremde HTML-Dateien können nichts ausführen und keine Websites öffnen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-10.svg" alt="10 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Nach dem Wiederherstellen setzte Gimbo Läufe fort, die beim Sichern gerade liefen |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Kam während eines Neustarts (Sprache, Wiederherstellen, Update) ein Zeitplan-Start oder ein Auftrag aus dem Explorer, ging er verloren |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Nächster Lauf“ blieb auf Windows in anderen Sprachen als Deutsch und Englisch leer |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Hielt ein Virenscanner eine Verlaufsdatei kurz fest, ging der neueste Eintrag im Verlauf verloren |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Dateien, die zwischen Analyse und Lauf gelöscht wurden (z. B. Papierkorb geleert), zählten als gesperrt, und ihr Platz blieb belegt |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Auf Laufwerken mit Millionen Dateien hing die Oberfläche kurz, wenn „Lücken schließen“ begann |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Bei voller Platte entstanden bis zu 99 leere Berichtsdateien statt einer Fehlermeldung |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Ein Bericht, dessen Fenster schon beim Laden geschlossen wurde, öffnete sich trotzdem im Browser |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Scheiterte das Berichtsfenster einmal, öffneten sich alle weiteren Berichte bis zum Neustart nur im Browser |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Unterstriche in Datei- und Ordnernamen fehlten im Klickmenü der Laufwerkskarte |

</details>

## 2.3.2

- **Helles Design mit mehr Kontrast:** Dunklere Schrift, klare Ränder, freier Platz auf der Karte besser sichtbar
- **Schärfere Schrift:** Kleine Schrift ist in allen Fenstern schärfer

## 2.3.1

- **Update repariert:** Das Update auf 2.3.0 schlug fehl; 2.3.1 enthält alle Neuerungen von 2.3.0

## 2.3.0

- **Einstellungen sichern und wiederherstellen:** Einstellungen, Zeitplan, Regeln und Verlauf in einer Datei
- **Berichte im eigenen Fenster:** Mit Suche, Zoom, Drucken und PDF; abschaltbar für den Browser
- **Berichte bei den übrigen Daten:** Jetzt unter `%APPDATA%\GimboDefragger\reports`, alte ziehen selbst um

## 2.2.3

- **Neues Icon sofort sichtbar:** Startmenü und Taskleiste zeigen nach einem Update gleich das neue Icon

## 2.2.2

- **Neues App-Icon:** Gold mit großer Cluster-Karte, auf einen Blick von den anderen Gimbo-Apps zu unterscheiden
- **Kleines Symbol ohne „G“:** Pixelgenau für Taskleiste und Infobereich, klar auch bei 16 Pixeln

## 2.2.1

- **Setup repariert:** „Gimbo Defragger starten“ am Ende der Installation funktioniert jetzt

## 2.2.0

- **Setup als Hauptdownload:** Installiert unter „Programme“, mit Startmenü und Eintrag unter „Apps“
- **Portable Fassung bleibt:** Dieselbe ZIP wie bisher, entpacken und starten
- **winget installiert das Setup:** `winget install Hiarni.GimboDefragger`
- **Sauberes Deinstallieren:** Zeitplan, Autostart und Explorer-Menü verschwinden, Windows-Optimierung wieder an

## 2.1.5

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-24.svg" alt="24 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine „Danach“-Wahl (z. B. Herunterfahren) blieb nach einem abgebrochenen Start unsichtbar stehen und griff später bei der nächtlichen Pflege |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Wurde Gimbo beendet oder Windows heruntergefahren, während die Automatik noch analysierte, galt die Pflege trotzdem als erledigt und ruhte die ganze Frist |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Ein vergessener Haken bei „Probelauf“ ließ auch Zeitplan und Leerlauf nur planen statt pflegen; der Probelauf gilt jetzt nur für Läufe von Hand |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine gerade abgezogene USB-Platte fiel beim Ändern der Laufwerksauswahl der Automatik still heraus |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Herunterfahren nach einem Lauf wartete nicht, wenn gerade eine weitere Pflege vorbereitet wurde |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Eine nebenbei abgebrochene Analyse verhinderte die gewählte „Danach“-Aktion des laufenden Durchgangs |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Jetzt automatisch pflegen“ tat während eines Laufs still nichts; jetzt kommt ein Hinweis |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Auf Windows in anderen Sprachen (z. B. Französisch) galten abgeschaltete Aufgaben anderer Defragmentierer und von Windows als eingeschaltet |
| <picture><img src="https://img.shields.io/badge/Sicherheit-8B5CF6?style=flat-square" alt="Sicherheit"></picture> | Bei noch nicht analysierten Laufwerken fehlte die Rückfrage zu Wiederherstellungspunkten vor „Lücken schließen“ |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Hatte Windows seit der Analyse in die gewählte Lücke geschrieben, blieb die Datei zersplittert, statt eine andere Lücke zu nehmen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | Dateien galten als gesperrt, wenn NTFS gerade erst frei gewordenen Platz noch zurückhielt, und blieben für den ganzen Lauf liegen |
| <picture><img src="https://img.shields.io/badge/Optimieren-F59E0B?style=flat-square" alt="Optimieren"></picture> | TRIM und Windows-Optimierung lesen die Fehlerausgabe gleichzeitig mit, damit defrag.exe nicht hängen bleiben kann |
| <picture><img src="https://img.shields.io/badge/Gesundheit-14B8A6?style=flat-square" alt="Gesundheit"></picture> | Seagate-Platten über 55–60 °C galten als „kritisch“, weil ihr Temperaturwert unter die Herstellergrenze fiel; jetzt zählt das als Hitze und die Pflege wird nur verschoben |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Start während des Beendens (Startmenü, Zeitplan) ging verloren, das Fenster blitzte kurz auf; jetzt startet Gimbo danach neu |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Das automatische Update holte das Fenster nach Neustart in den Vordergrund, obwohl es im Infobereich versteckt war |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein maximiertes Fenster kam nicht maximiert wieder, wenn Gimbo minimiert beendet wurde |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Danach „Ruhezustand“: ein Fehlschlag konnte als Erfolg gelten, der Hinweis zum abgeschalteten Ruhezustand fehlte dann |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Doppelklick auf den Papierkorb in der Berichtsliste öffnete und löschte zusätzlich den nächsten Bericht |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Alle auswählen“ wählte bei teilweiser Auswahl alles ab statt alles an |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Fenster „Alle SMART-Werte“ und „Lizenzen“ schließen jetzt mit Esc |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Nach dem Einstecken eines anderen Laufwerks zeigten Name und freier Platz in der Laufwerksliste teils den alten Stand |
| <picture><img src="https://img.shields.io/badge/Berichte-0EA5E9?style=flat-square" alt="Berichte"></picture> | Der Laufbericht zählte gestoppte TRIM-Läufe als erledigte TRIM-Läufe |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Die Prognose nannte sinkende Fragmentierung „bleibt praktisch gleich“ statt „wird eher weniger“ |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Der Hinweis zur Windows-Optimierung schickte „unten“ zum Leerlauf, der aber oben steht |

</details>

## 2.1.4

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-10.svg" alt="10 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Fiel die Pflege im Leerlauf aus (Laufwerk zu warm, keines angeschlossen, nicht lesbar), zählte sie trotzdem: bei „wöchentlich“ oder „monatlich“ ruhte die Pflege dann die ganze Frist. Jetzt folgt nach zwei Stunden ein neuer Versuch |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | Der Hinweis zur Windows-Laufwerksoptimierung versprach TRIM für SSDs, auch wenn „SSDs per TRIM pflegen“ aus war |
| <picture><img src="https://img.shields.io/badge/Automatik-3B82F6?style=flat-square" alt="Automatik"></picture> | „Höchstens“ im Leerlauf erklärt jetzt, dass auch von Hand gestartete Automatik-Läufe mitzählen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Gruppenkästen zeigten eine doppelte Linie, wenn die erste Zeile ausgeblendet war, und einen leeren Rahmen, wenn alle Zeilen ausgeblendet waren |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Ausgegraute Optionen zeigten ihre ausführliche Erklärung (ⓘ) nicht, gerade dort, wo sie sagt, warum die Option aus ist |
| <picture><img src="https://img.shields.io/badge/Laufwerkskarte-10B981?style=flat-square" alt="Laufwerkskarte"></picture> | „Frei“ oder „MFT-Reserve“ in der Legende hervorzuheben färbte die ganze Karte grau, statt den Platz zu zeigen |
| <picture><img src="https://img.shields.io/badge/Laufwerkskarte-10B981?style=flat-square" alt="Laufwerkskarte"></picture> | Mit festgehaltener Legende blieben die abgedunkelten Kästchen während eines Laufs auf dem alten Stand |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Im Verlauf riet ein Filter ohne Treffer dazu, erst einmal zu optimieren; jetzt kommt der Tipp, Filter oder Zeitraum zu ändern |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Die Meldung beim Ändern während eines Laufs nannte „Große Dateien ab“ statt „Groß ab“ |
| <picture><img src="https://img.shields.io/badge/Texte-64748B?style=flat-square" alt="Texte"></picture> | Verweise auf die Einstellungen (Dialog „Regeln“, Zeitplan) nennen jetzt den Reiter, in dem die Option steht |

</details>

## 2.1.3

- **Laufwerksregeln im neuen Stil:** Der Dialog „Regeln für dieses Laufwerk“ sieht aus wie die Einstellungen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Einstellungen öffneten nach einem Neustart beim zuletzt benutzten Reiter statt bei „Allgemein“ |

</details>

## 2.1.1

- **Knopf „Ursprüngliche Größe“:** Setzt das Fenster auf 1320 × 860 und mittig auf den Bildschirm

## 2.1.0

- **Einstellungen in fünf Reitern:** Gimbo merkt sich den zuletzt geöffneten
- **Ruhigere Optionen:** Gruppenkästen mit kurzem Satz, Details beim Zeigen, abhängige Optionen ausgegraut
- **Höchstbreite für alle Seiten:** Auf Breitbild-Monitoren stehen sie mittig

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Auf breiten Monitoren zogen sich Laufwerke, Verlauf, Berichte und Einstellungen über die ganze Fensterbreite, Schalter standen weit weg von ihrem Text |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | In der Auswahl der MFT-Reserve war „etwa 200 MB (Standard)“ abgeschnitten |

</details>

## 2.0.2

- **Leerlauf-Pflege seltener:** Wahlweise höchstens einmal am Tag, pro Woche oder im Monat
- **Herkunft im Verlauf:** Zeigt, ob ein automatischer Lauf vom Zeitplan oder vom Leerlauf kam
- **Grund bei zersplittertem freiem Platz:** Verlauf und Ergebnis nennen, warum eine HDD trotzdem optimiert wurde

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Pflege im Leerlauf lief jeden Tag gleich nach Mitternacht, auch wenn der Zeitplan nur monatlich pflegen sollte; die Beschreibung sagte nicht, dass sie zusätzlich zum Zeitplan läuft |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Beschreibung von „HDDs optimieren ab“ verschwieg, dass auch eine HDD mit stark zersplittertem freiem Platz optimiert wird |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Im Verlauf ließ sich nicht erkennen, ob ein automatischer Lauf vom Zeitplan oder vom Leerlauf kam |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Eine HDD mit 0 % Fragmentierung wurde automatisch optimiert, ohne dass Verlauf oder Ergebnis den Grund nannten |

</details>

## 2.0.1

- **Windows-Optimierung unter Zeitplan:** Der Schalter zeigt, ob sie läuft und wer gerade pflegt
- **Neue Warnung:** Wenn kein Laufwerk mehr automatisch gepflegt wird oder SSDs kein TRIM bekommen
- **Klarere Beschreibungen:** Einstellungen und Zeitplan in klaren Worten statt Fachbegriffen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-6.svg" alt="6 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Der Hinweis zur Windows-Laufwerksoptimierung versprach, dass Gimbo übernimmt, auch wenn Gimbos eigener Zeitplan und Leerlauf aus waren; dann pflegte niemand mehr |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Der Schalter für die Windows-Laufwerksoptimierung stand doppelt da, unter Zeitplan und unter Einstellungen, jeweils mit anderem Text |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Bei anderen Defragmentierern war unklar, ob der Schalter an „darf laufen“ oder „abschalten“ bedeutet |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die Erklärung zur MFT-Reserve erschien erst, nachdem man den Wert geändert hatte |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Einige Optionen hatten gar keine Beschreibung, etwa „Große Dateien ab“ und „Selten genutzt nach“ |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | „Beim Start alle Laufwerke analysieren“ beschrieb nur, was passiert, wenn die Option aus ist |

</details>

## 2.0.0

- **Neue Kartenfarben:** Klarer unterscheidbar, wahlweise farbenblind-freundlich; die Legende hebt Arten hervor
- **Kopfzeile mit Überblick:** Gesundheitswarnungen und nächster geplanter Lauf auf einen Klick
- **Ergebnis als Leiste:** Fragmentierung vorher → nachher, Dateien, Dauer und Übersprungene
- **Aufgeräumte Listen:** Laufwerksliste, rechte Spalte und Verlauf mit Spalten und Filtern

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-9.svg" alt="9 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | „Optimiert“ und „Große Dateien“ hatten in der Karte fast dieselbe Farbe und waren kaum zu unterscheiden |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Legende war eine lange, ungeordnete Liste ohne Bezug zur Karte |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Kacheln mit Zahlen hatten im hellen Modus wenig Kontrast, eine hohe Fragmentierung fiel dort nicht auf |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Das Ergebnis eines Laufs stand als langer Satz da und ließ sich bis zum nächsten Lauf nicht wegklicken |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Der Hinweis unter der Laufwerksliste stand immer da, auch wenn nichts ausgewählt war |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Ohne Auswahl gab es keinen schnellen Weg, alle Laufwerke auf einmal neu zu analysieren |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Die Gesundheit eines Laufwerks war erst nach dem Scrollen in der rechten Spalte zu sehen |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Der Hinweis zu Wiederherstellungspunkten nahm als langer Kasten viel Platz ein, jetzt eine kurze Zeile mit Details beim Zeigen |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Im Verlauf standen alle Angaben eines Laufs in einem langen Text und Probleme waren schwer zu finden |

</details>

## 1.2.0

- **Zeitplan geschützt:** Pflegt nur bei fälligem Termin und trägt eine veraltete Windows-Aufgabe neu ein
- **Automatik bei Gesundheitswarnungen:** Wahlweise auch auffällige Laufwerke pflegen, kritische nie
- **Verlauf mit Zeitraum:** 7 bis 365 Tage oder alle Läufe, auf Wunsch automatisch gelöscht
- **Sparsamer im Hintergrund:** Weniger Rechenarbeit im Infobereich, Arbeitsspeicher geht an Windows zurück

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-141.svg" alt="141 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Stark zersplitterte Dateien werden in wenigen großen Schritten statt Stück für Stück verschoben, das geht viel schneller und schreibt weniger Verwaltungsdaten |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Fehlt einer großen Datei nur ein kleines Stück, wird nur dieses Stück daneben gesetzt, statt die ganze Datei umzuschreiben |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Schreibt Windows während eines Laufs in eine freie Lücke, gilt nur der wirklich belegte Teil als belegt, nicht die ganze Lücke |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Soll eine Datei in gerade frei gewordenen Platz, wartet Gimbo kurz, statt sie für den ganzen Lauf als gesperrt zu überspringen |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Dateien, die während eines Laufs gelöscht werden, gelten nicht mehr als gesperrt, ihr Platz wird sofort wieder genutzt |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Eine Datei, die nur kurz in Benutzung war, wird beim nächsten Lauf wieder versucht und nicht für immer übergangen |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Ein Laufwerk, das auf die Platte wartet, lässt sich mit Stopp einzeln aus der Warteschlange nehmen, ohne alle Läufe abzubrechen |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Einzelne Dateien auf einem gesperrten Laufwerk werden als „Nicht möglich“ gemeldet statt als „Gestoppt“ |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Netzwerkpfade ohne Laufwerksbuchstaben werden klar als „Pfad ohne Laufwerk“ gemeldet |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Auf einer SSD ohne TRIM (z. B. im USB-Gehäuse) fragt „Optimieren“ nach und fügt nur stark zersplitterte Dateien zusammen, statt wie auf einer Festplatte umzusortieren |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Große, selten genutzte Dateien werden nur noch einmal geschrieben, direkt ans Ende, statt erst nach vorn und dann nach hinten |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | „Lücken schließen“ funktioniert wieder mit „Große Dateien nach hinten“, findet für ausweichende Dateien auch weiter vorn Platz, und der freie Platz liegt danach am Stück |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Lücken schließen und „nach vorn“ verschieben weniger: kein Umzug für fast keinen Gewinn, bei gleich großen Dateien wandert die hinterste |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Auf FAT/exFAT-Sticks bleiben Systemdateien und Bootlader (z. B. ldlinux.sys von Rufus) liegen, Boot-Sticks starten danach weiter |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Auch beim Einlesen über die Ordner wird der Inhalt von „System Volume Information“ nicht mehr verschoben (z. B. BitLocker To Go) |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Lehnt Windows das Verschieben der MFT ab, bleibt die MFT-Reserve geschützt, und spätere Läufe legen keine Dateien hinein |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Startet Optimieren mit einer Analyse, bleibt das Laufwerk durchgehend beschäftigt: kein doppelter Start mehr, und Stopp erreicht den Lauf immer |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Ein Probelauf verändert die angezeigte Fragmentierung, den gemerkten Stand und den Verlauf nicht mehr |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | TRIM startet sofort, ohne die SSD vorher komplett einzulesen, und ein gestoppter TRIM heißt „TRIM abgebrochen“ statt „nicht möglich“ |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Der Fortschritt von TRIM und Windows-Optimierung springt nicht mehr auf falsche Werte und steht auf 100 %, solange Windows das Ergebnis nachmisst |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Die Analyse nach der Windows-Optimierung lässt sich stoppen, ein gelungener Lauf gilt nicht mehr als Fehler, und bei Fehlschlägen steht der Grund im Verlauf |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Ein Probelauf auf einem von Windows gesperrten Laufwerk verändert nichts mehr |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Nach einer Windows-Optimierung ohne Nachmessung gilt die Fragmentierung als unbekannt statt alt |
| <picture><img src="https://img.shields.io/badge/Optimierung-8B5CF6?style=flat-square" alt="Optimierung"></picture> | Hat sich die MFT seit der Analyse geändert, heißt es nicht mehr fälschlich, Windows verbiete das Verschieben |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Analyse und „Mit Gimbo defragmentieren“ aus dem Explorer sind auf großen Laufwerken schneller, und das Fenster friert dabei nicht mehr ein |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Eine Analyse lässt sich mit Stopp und „Alle stoppen“ abbrechen, auch auf großen exFAT- und USB-Laufwerken |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Die Analyse großer Laufwerke braucht weniger Speicher, und die Statistik während eines Laufs bremst Oberfläche und Verschieben nicht mehr |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | „Laufwerk prüfen“ erkennt Dateisystemfehler auch bei deutscher Ausgabe und auf FAT/exFAT-Sticks, die Begründung zeigt den Befund statt der Sektorstatistik |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Dateien mit vielen Hardlinks zeigen ihren langen Namen statt des DOS-Kurznamens, Ausschlüsse und Startdateien passen wieder |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Lässt sich die MFT wegen eines Lesefehlers nicht lesen, erklärt ein Hinweis das langsamere Einlesen und empfiehlt „Laufwerk prüfen“ |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Die Zersplitterung des freien Platzes zählt die MFT-Reserve nicht mehr mit und löst so keine unnötigen Läufe aus |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Die Prognose direkt nach dem Optimieren rechnet mit dem letzten Zyklus und unterschätzt das Wachstum nicht mehr |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Eine Analyse lässt sich jetzt auch direkt am Laufwerk stoppen |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Der Hinweis „Analyse abgebrochen“ verschwindet nach der nächsten gelungenen Analyse |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Danach-Auswahl in Leiste und Infobereich gilt für den laufenden Durchgang, die Einstellung für Zeitplan-Läufe; was sie anzeigt, wird auch ausgeführt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Danach-Aktionen wie Herunterfahren greifen nicht mehr nach Leerlauf-Läufen, fortgesetzten Läufen, einzelnen Dateien, Prüfungen, TRIM oder „Alle stoppen“ |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Energiesparen, Ruhezustand oder Herunterfahren nach dem Lauf wird ausgelassen, solange der PC benutzt wird oder ein Programm im Vollbild läuft |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Scheitern Energiesparen, Ruhezustand oder Herunterfahren, nennt ein Hinweis den richtigen Grund |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Unterbrochene Läufe gehen nach einem Neustart ohne erneute Rückfrage weiter, auch wenn das Laufwerk beim Start noch analysiert wird oder fehlt; Ausgelassenes wird gemeldet |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Einstellungen werden sofort fest auf die Platte geschrieben, deshalb geht ein unterbrochener Lauf auch nach einem Stromausfall zuverlässig weiter |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Läufe, die beim Beenden noch regulär fertig wurden, laufen nach dem Neustart nicht noch einmal |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Aufgabe „Fortsetzen“ bleibt nach sehr kurzen Läufen nicht mehr in der Aufgabenplanung stehen und wird beim Beenden nicht mehr halb angelegt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Während eine Rückfrage offen ist, startet die Leerlauf-Automatik nicht mehr dazwischen, und Fortsetzungsdaten gehen nicht verloren |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Alle stoppen“ und Beenden wirken auch während der Vorbereitung (Vorab-Analyse, Start-Layout): danach startet kein Lauf mehr und kein Laufwerk wird mehr eingelesen |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ausgeschlossene, gesperrte oder komprimierte Dateien lösen nicht mehr bei jedem Termin einen automatischen Lauf aus |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die automatische Pflege beachtet „Wiederherstellungspunkte schonen“, liest SSDs nicht unnötig ein und startet kein wirkungsloses Optimieren wegen verstreutem freiem Platz |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Fortsetzen“ und „Alle fortsetzen“ heben eine automatische Pause (PC in Benutzung, Akku) dauerhaft auf, statt nach einer Sekunde wieder zu pausieren |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Wer „Pause bei PC-Nutzung“ oder „Pause bei Akku“ ausschaltet, lässt angehaltene Läufe sofort weiterlaufen |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Pausierte Läufe halten den PC nicht mehr wach, im Akkubetrieb kann er wieder in den Energiesparmodus |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ausdrücklich angehakte externe Laufwerke und Wechseldatenträger werden gepflegt, auch wenn alle Laufwerke angehakt sind |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ist keines der gewählten Laufwerke da, heißt es „Keine Pflege möglich“ statt „Alles in Ordnung · 0 Laufwerke“, und wer alle abwählt, bekommt einen Hinweis |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Seite Zeitplan zeigt nächsten und letzten automatischen Lauf immer aktuell, und beide Schalter der Windows-Laufwerksoptimierung zeigen denselben Stand |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Eine eingetippte Uhrzeit wird auch bei Enter oder beim Schließen des Fensters übernommen, nicht erst beim Verlassen des Feldes |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Pause bei Akku oder PC-Nutzung greift auch bei Läufen, die gerade erst vorbereitet werden oder später starten |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Unterbrochene Läufe werden nur auf demselben Laufwerk fortgesetzt, nicht auf einem anderen mit gleichem Buchstaben |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ein Lauf zum Fortsetzen geht nicht mehr verloren, wenn er beim Start nicht losgehen konnte |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Bei unlesbaren Einstellungen bleibt die Windows-Aufgabe des Zeitplans erhalten und pflegt weiter |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Fällt ein Zeitplan-Termin nur wegen eines zu warmen Laufwerks aus, gilt er nicht als erledigt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Nach einer vorgestellten und wieder zurückgestellten Uhr bleibt der Zeitplan nicht mehr gesperrt |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Zeitplan-Aufgabe und Prüfung lesen die Uhrzeit gleich, ungültige Wochentage werden bereinigt |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Wird ein Laufwerk während eines Laufs oder einer Analyse abgezogen, endet der Vorgang sauber mit Fehlermeldung statt „fertig“, und keine Datei gilt fälschlich als gesperrt |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Ein abgezogenes Laufwerk bleibt nicht als Geist in der Liste, und beim Wiedereinstecken geht der unterbrochene Lauf ohne veraltete Daten von selbst weiter |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Auf Xbox-Spielelaufwerken kostet eine nicht verschiebbare Datei keine Wartezeit und keine freien Lücken mehr, sie wird als gesperrt erkannt |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Gesperrte Laufwerke (z. B. Xbox) ohne Wert von Windows zeigen „Fragmentierung unbekannt“ statt 0 %, auch im Verlauf und im Vorher/Nachher der Windows-Optimierung |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | SUBST-Laufwerke erscheinen nicht mehr als eigene Laufwerke, und ein Laufwerk mit mehreren Buchstaben steht nur einmal in der Liste |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | Nach „Laufwerke neu einlesen“ oder dem Abziehen eines angekreuzten Laufwerks stimmen „N ausgewählt“, der Knopf „Pflegen“ und das Kopf-Kästchen wieder |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Vor jedem Lauf werden die SMART-Werte frisch gelesen; eine vorübergehend warme Platte gilt nicht als angeschlagen, die Pflege wartet nur, solange sie zu warm ist |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Temperatur und Verschleiß kommen direkt von der Platte, statt von Nullwerten aus Windows verdrängt zu werden |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | „Geschrieben“ stimmt jetzt auch bei Intel- und Samsung-SSDs, der Verschleiß erscheint auch bei SandForce-SSDs |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Crucial- und Intel-SSDs werden wegen Attribut 183 (SATA-Herabschaltungen) nicht mehr als auffällig gemeldet |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Die kritische Warnung einer NVMe-SSD wird im Klartext erklärt, eine reine Temperaturwarnung gilt nicht mehr als kritisch |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Steigende Defektzähler werden auch nach lückenhafter Messung gemeldet; baugleiche Platten ohne Seriennummer vermischen ihren Verlauf nicht und warnen nicht mehr falsch |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Der Knopf „Alle SMART-Werte“ erscheint nicht mehr vom vorigen Laufwerk, solange SMART noch gelesen wird |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Die Schätzung des Wachstums vor „Lücken schließen“, „Startdateien nach vorn“ und beim Optimieren einer SSD zählt nur, was wirklich verschoben wird |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Wiederherstellungspunkte werden auch geschont, wenn die Art der Platte unbekannt ist (RAID, Speicherpools) oder sich die Punkte nicht abfragen lassen |
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | Hat Windows wegen des Laufs ältere Punkte gelöscht, meldet das Ergebnis nicht mehr „kaum gewachsen“, sondern dass der Speicher am Limit ist |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ein unbekannter Wert, etwa nach dem Wechsel auf eine ältere Version, setzt nicht mehr alles zurück; Ausschlüsse, Regeln je Laufwerk und Zeitplan bleiben erhalten |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Eine unlesbare Einstellungsdatei wird als Kopie aufgehoben, die gute Sicherung bleibt erhalten, und Gimbo sagt, ob zurückgesetzt oder aus der Sicherung geholt wurde |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Hält ein anderes Programm die Einstellungsdatei kurz fest, liest Gimbo sie erneut statt sie zurückzusetzen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Handbearbeitete Einstellungen mit Komma am Ende, Kommentaren oder leeren Listen werden gelesen, statt beim Start einen Fehler auszulösen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ausschlüsse und schnelle Ordner werden auch während eines Laufs gespeichert und gelten beim nächsten Lauf, auch nach abgebrochener Analyse und ohne Neueinlesen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ausschlüsse und schnelle Ordner mit abschließendem „\“ oder „/“ (z. B. „D:\VMs\“) werden einheitlich gespeichert und wirken auf alles darunter |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Geänderte Laufwerksregeln gelten auch für Läufe, die schon warten, ohne das Laufwerk neu einzulesen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | „Große Dateien ab“ wirkt sofort auf Karte, Legende und nächste Optimierung |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die MFT-Reserve wird richtig gelesen, auch zweistellige Werte, und zeigt die tatsächliche Größe (etwa 200 bis 800 MB) statt Prozentwerten |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die Seiten Zeitplan und Einstellungen frieren beim Öffnen, beim Anklicken der Wochentage und beim Umschalten von MFT-Reserve oder Windows-Optimierung nicht mehr ein |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Ein abgeschalteter fremder Defrag-Dienst bekommt beim Wiedereinschalten seinen früheren Starttyp zurück, auch nach einem Neustart |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Der Schalter für das Explorer-Menü geht wieder aus, wenn Windows den Eintrag verweigert |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Zahlenfelder zeigen nach dem Speichern den Wert, der wirklich gilt, wenn ein unzulässiger Wert begrenzt wurde |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Textfelder werden auch beim Wechsel in ein anderes Fenster übernommen und gespeichert, auch mehrzeilige |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Eine beim Start nur gesperrte Einstellungsdatei wird vor dem Überschreiben gesichert |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Restzeit wird erst geschätzt, wenn der Lauf wirklich vorankommt; lange Restzeiten erscheinen als Tage und Stunden, ein späteres Ende mit Wochentag oder Datum |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Wartende Laufwerke zeigen kein Tempo und keine Restzeit vom vorigen Lauf mehr und zählen nicht mehr mit 100 % |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Fortschrittsbalken springt beim Optimieren nicht mehr, und bei großen Dateien bewegt er sich auch während des Verschiebens |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Das Ergebnis zählt jede Datei nur einmal, zeigt übersprungene Dateien, nennt nach dem Stoppen das Erledigte und schreibt auch im Verlauf „1 Datei“ statt „1 Dateien“ |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bei gewählten Dateien nennt der Hinweis den echten Grund (NTFS-komprimiert, gesperrt, ausgeschlossen oder Systemdatei) statt pauschal „gesperrt oder ausgeschlossen“ |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bewertung und Empfehlung richten sich nach der Fragmentierung, die ein Lauf beheben kann, und beachten Regeln je Laufwerk und schonenden Modus; der Rest steht getrennt |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Hinweis zu Wiederherstellungspunkten und die Empfehlung passen sich sofort an geänderte Einstellungen an |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Schwellenlinie im Fragmentierungsdiagramm und die Prognose folgen sofort der eingestellten Schwelle der Automatik |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Karte bleibt auch nach Änderungen von außen stimmig und zeigt freien Platz nicht zu klein |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Kästchen-Tooltip sucht erst, wenn die Maus kurz ruht, leere Kästchen lösen keine Suche aus; die Oberfläche ruckelt nicht mehr und Läufe werden nicht gebremst |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Kartentooltip folgt der Maus zuverlässig und zeigt das richtige Kästchen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Im Klickmenü der Karte sind Bootlader-Dateien als nicht verschiebbar gekennzeichnet |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Kästchenkarte passt sich an, wenn das Fenster auf einen Bildschirm mit anderer Skalierung gezogen wird, statt zu groß oder zu klein gezeichnet zu werden |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Ein Wechsel von Kästchengröße oder -stil baut die Karte nur noch einmal oder gar nicht neu auf und ist dadurch schneller |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bei „Wie Windows“ folgen Karte und Legende einem Wechsel zwischen hell und dunkel |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Bei mehreren parallelen Läufen ruckelt die Oberfläche weniger, weil nicht gewählte Laufwerke seltener neu berechnet werden |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Neustart nach Update oder Sprachwechsel behält die aktuelle Fensterposition und -größe |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Auf Laptops mit 125–175 % Skalierung passt das Fenster auf den Bildschirm, die Titelleiste bleibt erreichbar |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Die Leiste mit „Alle stoppen“ verschwindet nach dem Ende eines Durchgangs sofort |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Der Tooltip von „Mehr …“ nennt genau die Aktionen, die im Menü stehen |
| <picture><img src="https://img.shields.io/badge/Oberfl%C3%A4che-EC4899?style=flat-square" alt="Oberfläche"></picture> | Eine geänderte Grenze für große Dateien färbt die Karte sofort richtig |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Pause/Fortsetzen im Menü zeigt und tut dasselbe wie im Fenster und ist bei TRIM gesperrt, das sich nicht anhalten lässt |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Die Karte zeigt „Pausiert · Akkubetrieb“ mit dem Hinweis, dass es am Netz von selbst weitergeht, statt eines veralteten „PC in Benutzung“ |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Fällt das Symbol weg (Explorer abgestürzt), erscheint das Fenster minimiert in der Taskleiste, damit Läufe erreichbar bleiben |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Der Tooltip des Symbols nennt den Fortschritt in Prozent und die Zahl der Laufwerke |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Das Symbol bleibt nach einer Änderung der Skalierung scharf |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Der Menüpunkt heißt jetzt „Jetzt automatisch pflegen“ und sagt, dass nur gewählte Laufwerke gepflegt werden |
| <picture><img src="https://img.shields.io/badge/Infobereich-E5A00D?style=flat-square" alt="Infobereich"></picture> | Der Infobereich zeigt den letzten Lauf unabhängig vom gewählten Zeitraum im Verlauf |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein Update lässt sich nicht mehr doppelt starten und meldet nicht mehr fälschlich „Update fehlgeschlagen“ |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Wird der Neustart nach dem Update abgelehnt, bleibt die laufende Version sauber erhalten und das Update wird später wieder angeboten |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die Update-Suche hängt nicht mehr minutenlang, und Fehler bei Suche und Download (Abfragegrenze, keine Verbindung, keine Antwort) erscheinen als verständlicher Text |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Eine noch gesperrte alte Version blockiert keine weiteren Updates mehr |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Das automatische Update startet Gimbo nicht neu, wenn gerade ein Zeitplan-Lauf beginnt |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Der Start wartet nicht mehr auf die Aufgabenplanung, Autostart und Explorer-Menü werden im Hintergrund eingerichtet |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Beenden oder Neustart während einer Analyse fragt nach, und das Fenster verschwindet sofort, statt bis zu 10 s zu hängen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | --files und Aufträge mit relativen Pfaden wie „spiel.bin“ oder „.\Ordner“ treffen den richtigen Ort, auch wenn Gimbo schon läuft |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Fehlermeldungen und Hinweise der Befehlszeile erscheinen in der eingestellten Sprache statt in der Sprache von Windows |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Hängende Windows-Werkzeuge (Aufgabenplanung, fsutil, sc) werden nach einer Zeitgrenze beendet, die Meldung dazu erscheint auch auf Englisch |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Meldungen von Windows-Werkzeugen und der Windows-Laufwerksoptimierung erscheinen auch auf Windows in anderen Sprachen mit richtigen Zeichen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Scheitert der Neustart beim Update, gehen angehaltene Läufe gleich weiter |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Befehlszeile: „--files D:“ meint das ganze Laufwerk |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Verlauf, Fragmentierungs- und SMART-Verlauf überstehen Stromausfälle: es gibt eine Sicherungskopie, defekte Dateien werden beiseitegelegt statt überschrieben |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Einträge einer neueren Version gehen nach einem Downgrade nicht mehr verloren |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | „Verlauf löschen“ entfernt auch beiseitegelegte beschädigte Kopien |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Laufwerksprüfungen verfälschen die Fragmentierungswerte in Laufbericht und Verlauf nicht mehr, und die Meldung zeigt nicht mehr „0 % → 0 %“ |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Die Spalte Fragmentierung je Laufwerk im Bericht zählt nur Läufe mit bekanntem Ausgangswert |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Berichte zeigen für nicht analysierte Laufwerke den letzten bekannten Stand oder „nicht analysiert“ statt einer falschen Entwarnung |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | „Alle Läufe“ lässt sich im Laufbericht wieder auswählen und springt nicht mehr auf „Heute“ zurück |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Prüfergebnisse und feste Hinweise im Verlauf erscheinen in der eingestellten Sprache |
| <picture><img src="https://img.shields.io/badge/Verlauf_und_Berichte-64748B?style=flat-square" alt="Verlauf und Berichte"></picture> | Verlauf und Meldung zeigen bei der Windows-Optimierung ohne Messung kein „x % → x %“ mehr |

</details>

## 1.1.4

- **Wiederherstellungspunkte strenger geschont:** Optimieren fügt dort nur noch zersplitterte Dateien zusammen
- **Wachstum der Punkte:** Schätzung vor dem Lauf, Rückfrage bei zu wenig Speicher, Ergebnis im Verlauf

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Wiederherstellungspunkte-0EA5E9?style=flat-square" alt="Wiederherstellungspunkte"></picture> | War der Speicher der Wiederherstellungspunkte ohne Grenze eingestellt, wurden sie gar nicht erkannt, und Gimbo arbeitete dort nicht schonend |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Trotz „Wiederherstellungspunkte schonen“ wurden Startdateien und schnelle Ordner nach vorn sortiert |
| <picture><img src="https://img.shields.io/badge/Pr%C3%BCfung-10B981?style=flat-square" alt="Prüfung"></picture> | Ein abgebrochenes „Laufwerk prüfen“ konnte selten als fertige Prüfung gemeldet werden |

</details>

## 1.1.3

- **Ausführliche Laufwerksliste:** Modell, freier Platz und Gesundheitswerte brechen sauber um

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Liste-8B5CF6?style=flat-square" alt="Liste"></picture> | In der ausführlichen Liste wurden lange Modellnamen und Gesundheitswerte mit „…“ abgeschnitten |

</details>

## 1.1.2

- **Pause auch beim Prüfen:** „Laufwerk prüfen“ lässt sich anhalten, die Laufzeit steht dann still
- **Laufwerke sofort erkannt:** Eingesteckte oder entfernte Laufwerke erscheinen auch während eines Laufs
- **Info folgt der Maus:** Die Info zu einem Kästchen der Karte wandert mit etwas Abstand mit

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-5.svg" alt="5 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Pause während „Laufwerk prüfen“ tat nichts: chkdsk lief weiter und das Laufwerk blieb ausgelastet |
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Der Pause-Knopf zeigte nie „Fortsetzen“, und „Alle pausieren“ blieb gleich beschriftet |
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Die Laufzeit lief in der Pause weiter, dadurch stimmten Tempo und Restzeit danach nicht |
| <picture><img src="https://img.shields.io/badge/Laufwerke-F59E0B?style=flat-square" alt="Laufwerke"></picture> | „Laufwerke neu einlesen“ ging während eines Laufs nicht, neu eingesteckte Laufwerke fehlten bis zum Ende |
| <picture><img src="https://img.shields.io/badge/Karte-EC4899?style=flat-square" alt="Karte"></picture> | Die Info zu einem Kästchen blieb dort stehen, wo sie aufging, statt der Maus zu folgen |

</details>

## 1.1.1

- **Fortschritt beim Prüfen:** „Laufwerk prüfen“ zeigt Laufzeit und aktuellen Schritt

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Pr%C3%BCfung-10B981?style=flat-square" alt="Prüfung"></picture> | „Laufwerk prüfen“ (auch vor dem ersten Optimieren) konnte bei 0 % hängen bleiben: Gimbo las die beiden Ausgaben von chkdsk nacheinander statt gleichzeitig, und viel Fortschritt auf der zweiten hielt chkdsk an |
| <picture><img src="https://img.shields.io/badge/Ablauf-3B82F6?style=flat-square" alt="Ablauf"></picture> | Stoppen einer laufenden Prüfung wirkt sofort, auch wenn Windows chkdsk erst nach dem aktuellen Schritt beendet |

</details>

## 1.1.0

- **Erste fertige Version:** Gimbo Defragger ist keine Beta mehr
- **Unterbrochene Läufe gehen weiter:** Nach Neustart, Update oder Absturz macht Gimbo dort weiter
- **Neue Werkzeuge:** Laufwerk prüfen, Dateien zusammenfügen, schnelle Ordner, Regeln je Laufwerk, Befehlszeile
- **Mehr im Blick:** Wiederherstellungspunkte, Fragmentierung mit Prognose und SMART-Verlauf mit Warnungen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ein Start durch den Zeitplan wartete bis zu 5 Minuten auf eine Analyse, die seit 1.0.3 gar nicht mehr von selbst startet |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Geänderte Ausschlüsse ließen alle Laufwerke neu einlesen, auch schlafende Festplatten; jetzt nur die schon analysierten |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Neu zugewiesene und schwebende Sektoren konnten bei manchen Festplatten riesige Fantasiewerte zeigen, weil Hersteller die oberen Bytes anders nutzen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die Kopfzeile der README nannte das Programm noch Alpha |

</details>

## 1.0.3-beta

- **Analyse erst auf Knopfdruck:** Schont schlafende Festplatten, bis dahin zeigt die Liste den letzten Stand
- **Neuer Schalter:** „Beim Start alle Laufwerke analysieren“, standardmäßig aus

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | „Am stärksten zersplittert“ zeigte „Keine fragmentierten Dateien“, obwohl das Laufwerk noch gar nicht analysiert war |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die README nannte das Programm noch Alpha-Version |

</details>

## 1.0.2-beta

- **Infobereich per Klick:** Die Fortschrittskarte erscheint per Linksklick, Doppelklick öffnet das Fenster
- **Fokusrahmen:** Nur an Bedienelementen und im runden Windows-11-Stil

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Nach Alt+Tab oder einem Klick ins Leere erschien ein gestrichelter Rahmen um Fenster, Seite oder Liste |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Navigationsleiste, Wochentage, Ansichts-Umschalter und Listeneinträge hatten bei Tastaturbedienung den alten gestrichelten Rahmen |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Die Karte am Infobereich ging auf, sobald die Maus nur darüberstrich, und blitzte vor dem Öffnen des Fensters kurz auf |

</details>

## 1.0.1-beta

- **Zeitplan in voller Breite:** Links, wann gepflegt wird, rechts, was die Automatik tut

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Pausieren, solange jemand am PC arbeitet“, „Auch bei Spielen und Filmen pausieren“ und „Automatische Läufe schonend“ wurden erst beim Beenden gespeichert |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Die Einstellungen standen um 2 Pixel versetzt zu den anderen Seiten |
| <picture><img src="https://img.shields.io/badge/Berichte-EC4899?style=flat-square" alt="Berichte"></picture> | Die Überschrift „Bericht erstellen“ hatte keinen Abstand nach oben und war leicht eingerückt |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Auswahllisten und Zahlenfelder in Zeitplan und Einstellungen sind einheitlich breit, Felder mit Einheit stehen genau untereinander |

</details>

## 1.0.0-beta

- **Version 1.0 als Beta:** Ab jetzt jede Version als Release auf GitHub, mit allem aus 0.9.1-beta

## 0.9.1-beta

- **Erste Beta:** Gründlich durchgeprüft, 30 Fehler behoben
- **Schneller:** Optimieren plant um ein Vielfaches schneller, die Analyse überspringt kleine MFT-Dateien
- **Neue Seite „Berichte“:** Gesamt-, Laufwerks- und Laufbericht, gespeicherte Berichte in einer Liste
- **Bericht nach jedem Lauf:** Auf Wunsch automatisch je Laufwerk, auch bei Zeitplan und Leerlauf

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-de-30.svg" alt="30 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Erweiterungsdatensätze der MFT selbst wurden als eigene Dateien gelesen, die Karte zeigte dadurch falsche Teile |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Sehr zersplitterte Dateien mit ausgelagerter Attributliste werden jetzt vollständig erfasst |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Ein beschädigter MFT-Datensatz bricht die Analyse nicht mehr ab, er wird übersprungen |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Ist das direkte Lesen gesperrt, wechselt die Analyse bei jedem Fehler auf das Einlesen über die Ordner |
| <picture><img src="https://img.shields.io/badge/Analyse-10B981?style=flat-square" alt="Analyse"></picture> | Hardlinks werden beim Einlesen über die Ordner nur noch einmal gezählt |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Verschlüsselte Dateien (EFS) lassen sich verschieben; eine nicht verschiebbare Datei sperrt nicht mehr den freien Platz dahinter |
| <picture><img src="https://img.shields.io/badge/Defragmentierung-3B82F6?style=flat-square" alt="Defragmentierung"></picture> | Ordner auf FAT- und exFAT-Laufwerken werden nicht mehr angefasst |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Die SMART-Ausfallvorhersage wird jetzt sicher der richtigen Platte zugeordnet |
| <picture><img src="https://img.shields.io/badge/Gesundheit-EF4444?style=flat-square" alt="Gesundheit"></picture> | Verschleiß ab 90 % und Temperatur aus SMART oder NVMe lösen die Warnung jetzt auch aus, eine voll verbrauchte SSD zeigt nicht mehr „gut“ |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die Aktion „Danach“ (Ruhezustand, Herunterfahren …) läuft nur noch, wenn wirklich etwas erledigt wurde, nicht nach Stopp oder „nichts zu tun“ |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Ein Durchgang endet nicht mehr zu früh oder doppelt, wenn ein Laufwerk zwischendurch neu eingelesen wird |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | „Jetzt pflegen“ und „Alle Laufwerke pflegen“ im Infobereich pausieren nicht mehr sofort, weil der PC benutzt wird |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Der PC schläft während eines Laufs nicht mehr ein |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Die geplante Aufgabe beendet Gimbo nicht mehr nach 12 Stunden |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Zeitplan mit gesperrtem Laufwerk (Xbox) wartet nicht mehr 5 Minuten, und ein unsichtbarer Start beendet sich auch, wenn nichts zu tun ist |
| <picture><img src="https://img.shields.io/badge/Automatik-14B8A6?style=flat-square" alt="Automatik"></picture> | Nach einem Stopp setzen Akku- und Benutzungspause beim nächsten Lauf wieder richtig ein; von Hand pausierte Läufe bleiben pausiert |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Optimieren und die anderen Knöpfe bleiben nutzbar, während auf einer anderen Platte schon ein Lauf läuft |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Beenden, Neustart und Abmelden halten Läufe sauber an und tragen sie in den Verlauf ein; Neustart fragt vorher |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Boot-Optimierung und ein anderer Lauf auf C: kommen sich nicht mehr in die Quere |
| <picture><img src="https://img.shields.io/badge/Programm-D946EF?style=flat-square" alt="Programm"></picture> | Ein gesperrtes Laufwerk bleibt nicht mehr dauerhaft bei „Analyse“ hängen |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Alle Schalter und Felder der Einstellungen werden sofort gespeichert, unsinnige Werte werden begrenzt |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Eine beschädigte Einstellungsdatei wird aus der Sicherung gelesen und entfernt nicht mehr den Autostart |
| <picture><img src="https://img.shields.io/badge/Einstellungen-0EA5E9?style=flat-square" alt="Einstellungen"></picture> | Dezimalzahlen mit Komma (z. B. 2,5 %) werden angenommen |
| <picture><img src="https://img.shields.io/badge/Update-E5A00D?style=flat-square" alt="Update"></picture> | Updates kennen Alpha, Beta und fertige Versionen; Vorabversionen werden nur angeboten, solange selbst eine läuft |
| <picture><img src="https://img.shields.io/badge/Update-E5A00D?style=flat-square" alt="Update"></picture> | Ein Auto-Update startet nie mitten in einen geplanten Lauf hinein |
| <picture><img src="https://img.shields.io/badge/Berichte-EC4899?style=flat-square" alt="Berichte"></picture> | Zwei Berichte in derselben Sekunde überschreiben sich nicht mehr, ein nicht erreichbarer Berichtsordner wird gemeldet |
| <picture><img src="https://img.shields.io/badge/Verlauf-8B5CF6?style=flat-square" alt="Verlauf"></picture> | Boot-Optimierung, Lücken schließen und MFT zusammenfügen stehen im Verlauf jetzt mit ihrem Namen statt als „Analyse“ |
| <picture><img src="https://img.shields.io/badge/Hinweise-F59E0B?style=flat-square" alt="Hinweise"></picture> | Zeitangaben wie „1 min 26 s“ werden nicht mehr zwischen Zahl und Einheit umbrochen |
| <picture><img src="https://img.shields.io/badge/Hinweise-F59E0B?style=flat-square" alt="Hinweise"></picture> | Die Meldung beim Herunterfahren nennt jetzt Gimbo Defragger |
| <picture><img src="https://img.shields.io/badge/Hinweise-F59E0B?style=flat-square" alt="Hinweise"></picture> | Zeitplan-Meldungen von Windows erscheinen mit richtigen Umlauten |

</details>

## 0.9.0-alpha

- **Erste Alpha:** Live-Kästchen-Karte nach Kategorien, Optimieren für HDDs, TRIM für SSDs
- **Mehrere Laufwerke:** Einzeln oder gemeinsam pflegen, mit Fortschritt, Pause und Danach-Aktion
- **Gesundheit und Zeitplan:** SMART-Werte für SATA und NVMe, Zeitplan und Pflege im Leerlauf
- **Berichte und mehr:** HTML-Bericht je Laufwerk, Verlauf, Updates, helles und dunkles Design, zweisprachig
