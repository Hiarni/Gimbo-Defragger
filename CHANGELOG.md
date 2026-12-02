<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Änderungen

**Alle Neuerungen im Gimbo Defragger, die neueste Version zuerst.**

[Download](../../releases) · [README](README.md)

</div>

## 0.9.0-alpha

- Erste Alpha-Version: Kästchen-Karte in Farben nach Kategorien, die sich während des Laufs live mitbewegt, mit Infos beim Darüberfahren und fünf wählbaren Stilen (Standard flach)
- Optimieren für HDDs: Defragmentieren, Startdateien und Ordner nach vorn, große selten genutzte Dateien nach hinten, Lücken schließen
- Weitere Aktionen: nur defragmentieren, freien Platz zusammenfassen, Boot-Optimierung in Ladereihenfolge und MFT optimieren
- SSDs: TRIM über Windows, Defragmentieren nur bei sehr zersplitterten Dateien; von Windows gesperrte Laufwerke (z. B. Xbox) über die Windows-Laufwerksoptimierung
- Mehrere Laufwerke in einer Liste (kompakt, normal, ausführlich), einzeln oder gemeinsam pflegen, verschiedene Platten gleichzeitig
- Fortschritt mit Laufzeit, Tempo und geschätzter Restzeit, Pause und Stopp, wählbar was danach passiert (beenden, Energie sparen, Ruhezustand, Herunterfahren)
- Gesundheit (SMART) mit allen Werten für SATA und NVMe, jeder Wert mit Erklärung beim Darüberfahren, Rückfrage vor dem Optimieren bei auffälligen Werten
- Zeitplan über die Windows-Aufgabenplanung und Pflege im Leerlauf, mit Pause bei PC-Nutzung, schonender Hintergrund-Priorität und wählbarer Prozesspriorität
- Windows-eigene Laufwerksoptimierung und andere Defragmentierer lassen sich abschalten, damit nur noch Gimbo pflegt
- Bericht je Laufwerk als HTML mit Karte, Kennzahlen, SMART-Werten und den am stärksten zersplitterten Dateien
- Infobereich mit Karte und Menü, Start mit Windows, Windows-Benachrichtigungen, Verlauf, Update von GitHub oder über winget, helles und dunkles Design, Deutsch und Englisch, Lizenzen im Programm einsehbar
