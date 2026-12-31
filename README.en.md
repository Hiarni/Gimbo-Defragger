<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="Gimbo Defragger">

# Gimbo Defragger

**Defragments and organizes drives, made for HDDs, gentle on SSDs.**

Colourful block map · several drives at once · boot optimization and MFT · schedule and idle automation · all SMART values with history · reports · command line · TRIM for SSDs

![Version](https://img.shields.io/github/v/release/Hiarni/Gimbo-Defragger?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![License](https://img.shields.io/badge/License-MIT-f5a623)

[**Download**](../../releases/latest) · [**All versions**](../../releases) · [**Changelog**](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · setup or portable ZIP · NTFS, FAT32, exFAT · English and German · light, warm and dark</sub>

</div>

![Drives](docs/screenshots/en/start.png)

> Analysis and moving have been tested on real drives and a test disk (checksums of all files before and after, `chkdsk`).
> Still: back up important data before the first optimization and start with a **dry run**.

## Quick start

1. Run the **setup** (recommended) from [Releases](../../releases), or unzip the **portable ZIP** and start `Gimbo Defragger.exe`. Both need administrator rights.
2. Pick a drive on the left and press **Analyse**.
3. **Optimize** (hard disk) or **Run TRIM** (SSD); tick several drives and press **Maintain**.
4. Under **Schedule**, let maintenance run automatically.

> If Windows shows a SmartScreen warning: *More info* → *Run anyway*.

## Features

| Area | What it does |
|---|---|
| **Block map** | The whole drive in colour; hovering shows the files, a click offers actions. Five block styles, colours also colour-blind friendly |
| **Drive list** | Compact, normal or detailed with model, health and temperature; newly connected drives appear by themselves |
| **Interface** | Light, warm, dark or automatically like Windows; sidebar with labels or icons only |
| **Optimize (HDD)** | Joins files, moves boot files and folders to the front, large old files to the end, closes the gaps |
| **More actions** | Defragment only, consolidate free space, boot optimization, optimize the MFT and enlarge its reserve, check drive; a **dry run** only plans and moves nothing |
| **Your own rules** | Fast folders (such as games) move to the front, excluded files and folders stay put; plus separate switches and exclusions per drive |
| **SSD** | TRIM instead of moving; only heavily split files are joined |
| **Several drives** | Different disks at the same time, with progress, time left and "afterwards" (exit, sleep, hibernate, shut down) |
| **Health (SMART)** | All SATA and NVMe values with explanations and history; warns when something gets worse and asks before optimizing when values look suspicious |
| **Automation** | Schedule via Windows Task Scheduler, maintenance when idle, resume after a restart or update, make up for drives that were too warm |
| **Considerate** | The automation pauses while someone is working on the PC or a game or film runs full screen; on battery all runs pause |
| **Other defragmenters** | Windows' own optimization and other programs with their own schedule can be switched off, so two don't work against each other |
| **Reports** | Overall, drive and runs as HTML in a window of its own, with search, zoom, printing and PDF; saved after every run if you like |
| **History** | All runs with results and key figures, filtered by drive and period; per drive a fragmentation chart with forecast |
| **Notification area** | Progress as a ring in the icon; the card shows running drives and pauses with a click |
| **Notifications** | When a run is done, a drive needs attention or an update is available |
| **Explorer** | Defragment files, folders and drives by right-click |
| **Command line** | `--optimize D:`, `--maintain --all`, `--boot`, `--check`, `--files`, `--analyze`; `--exit` without questions; `/?` lists all |
| **Backup** | Settings, schedule, drive rules and history in one file, for example for a new PC |
| **Updates** | Searched daily on GitHub: install automatically, just tell you or manual only; changelog in the app |

## What works and what doesn't

- NTFS is read straight from the MFT, FAT32 and exFAT through the folders. ReFS and network drives are not optimized.
- Page file, hibernation file, NTFS metadata, shadow copies and locked files stay where they are; the MFT only on request.
- On drives with restore points Gimbo only joins files, so Windows does not delete restore points.
- Like Windows, large files made of pieces of 64 MB or more do not count as fragmented; Gimbo only appends their small rest.
- Windows locks Xbox game drives against other programs; Gimbo maintains them through Windows' drive optimizer.
- Schedule, start with Windows and resuming are only available with the setup and from Windows 11; on Windows 10 and with the portable version, you start Gimbo by hand.

## What you can rely on

- **Moving only through Windows itself** (`FSCTL_MOVE_FILE`): NTFS copies first and switches over afterwards, so every file stays valid even on power loss.
- **Check first, then move:** before every step Gimbo reads the real position of the file and whether the target is free.
- **No needless writing:** the automation only optimizes above an adjustable fragmentation or when free space is badly scattered, and never writes to drives with critical SMART values.
- **No hot disks:** if a hard drive is 60 °C or warmer, the automation does not write and makes up the maintenance later.
- **Protected start:** the installed version only starts with admin rights through a small starter that removes injected .NET variables.
- **Clean uninstall:** schedule, autostart and Explorer menu disappear, Windows' own optimization is switched back on; your settings stay.
- **Only genuine updates:** every release is signed; Gimbo only installs when signature and checksum match.

## Connections

Gimbo only talks to **GitHub**: `api.github.com` for the update check (once a day, can be turned off) and GitHub's download servers for the update itself. No telemetry, no accounts. The report window loads nothing from the internet.

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/en/optimieren.png" alt="Several drives at once"><br><sub><b>Several drives at once</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/ergebnis.png" alt="After optimizing"><br><sub><b>After optimizing</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/smart-hdd.png" alt="SMART values"><br><sub><b>SMART values</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/liste-ausfuehrlich.png" alt="Detailed list"><br><sub><b>Drive list</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/zeitplan.png" alt="Schedule and automation"><br><sub><b>Schedule and automation</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/einstellungen.png" alt="Settings"><br><sub><b>Settings</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/start-hell.png" alt="Light theme"><br><sub><b>Light theme</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/start-warm.png" alt="Warm theme"><br><sub><b>Warm theme</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/tray-karte.png" alt="Notification area"><br><sub><b>Notification area</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/berichte.png" alt="Reports"><br><sub><b>Reports</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/verlauf.png" alt="History"><br><sub><b>History of all runs</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/verlauf-diagramm.png" alt="Fragmentation over time"><br><sub><b>Fragmentation and forecast</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/regeln.png" alt="Rules per drive"><br><sub><b>Rules per drive</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/bericht-fenster.png" alt="Report window"><br><sub><b>Report window</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/einstellungen-erweitert.png" alt="Advanced settings"><br><sub><b>Back up and restore</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/ueber-changelog.png" alt="Changelog in the app"><br><sub><b>Changelog in the app</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/einstellungen-optimieren.png" alt="Optimization settings"><br><sub><b>Optimizing and fast folders</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/smart-ssd.png" alt="SMART values of an SSD"><br><sub><b>SMART values of an SSD</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/ssd.png" alt="SSD"><br><sub><b>SSD with TRIM</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/hinweis.png" alt="Notification"><br><sub><b>Notification</b></sub></td>
</tr>
</table>

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Defragger"></p>

## Building

.NET 10 SDK on Windows:

```powershell
dotnet test app/GimboDefragger.sln -c Release
dotnet publish app/src/GimboDefragger.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
```

This gives the portable version (a single EXE). Run `app/starter/build.ps1` first (Visual Studio Build Tools with C++): the installed version needs the starter for every start, and the setup cannot be built without it.

For the setup (DLLs next to the EXE):

```powershell
dotnet publish app/src/GimboDefragger.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:DebugType=none -o publish-setup
Rename-Item 'publish-setup\GimboDefragger.exe' 'Gimbo Defragger.exe'
Copy-Item 'LICENSE' 'publish-setup\LICENSE.txt'
Copy-Item 'THIRD-PARTY-NOTICES.md' 'publish-setup\THIRD-PARTY-NOTICES.txt'
```

Then build `installer/GimboDefragger.iss` with Inno Setup 6.

## License

- [MIT License](LICENSE) © 2026 Hiarni, provided without warranty.
- Bundled libraries are under their own licenses: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- Only use it on drives and PCs you have permission to use.
- Microsoft, Windows, Xbox and NTFS are trademarks of the Microsoft group of companies; Gimbo Defragger is not affiliated with Microsoft.
