<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="Gimbo Defragger">

# Gimbo Defragger

**Defragments and organizes drives, made for HDDs, gentle on SSDs.**

Colourful block map · several drives at once · boot optimization and MFT · schedule and idle automation · all SMART values with history · reports · command line · TRIM for SSDs

[Download](../../releases) · [Quick start](#quick-start) · [Features](#features) · [Changelog](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · setup or portable ZIP · NTFS, FAT32, exFAT · English and German · light and dark</sub>

</div>

![Drives](docs/screenshots/en/start.png)

> Analysis and moving have been tested on real drives and on a dedicated test disk (checksums of all files
> before and after moving, `chkdsk`). Still: back up important data before the first optimization and start with a **dry run**.

## Quick start

1. **Setup** (recommended): run `Gimbo-Defragger-Setup-….exe` from [Releases](../../releases). It installs to “Program Files”, adds a Start menu entry and can be removed again under “Apps” (this also removes the schedule, autostart and Explorer menu; settings are kept).
   **Portable**: unzip the ZIP and run `Gimbo Defragger.exe`, no installation. Both ask for administrator rights, which every defragmenter needs. Schedule, start with Windows and resuming after a restart are only available with the setup (the portable EXE sits in a folder where other programs could replace it).
2. Pick a drive on the left and press **Analyse**: the map shows its state. Drives are only read when you ask (spares sleeping disks); until then the list shows the last known state. Optionally Gimbo analyses all drives at startup (Settings).
3. **Optimize** (hard disk) or **Run TRIM** (SSD). Several at once: tick them and press **Maintain**. More actions under **More …**.
4. Under **Schedule**, let Gimbo take care of maintenance by itself and optionally turn off Windows' own drive optimizer.

> If Windows shows a SmartScreen warning: *More info* → *Run anyway*.

## Features

| Area | What it does |
|---|---|
| **Block map** | The whole drive as coloured blocks: files, fragmented, folders, large files, boot files, MFT, MFT reserve, system, free. During a run the areas being moved light up and moved data turns green. Hovering a block shows its position, shares and the files in it, a click offers them: show in Explorer, defragment, move the folder to the front, never move. The legend is grouped into files, system and free space: pointing at an entry highlights that kind in the map, a click keeps it. Style selectable (flat, soft, fill level, dots, classic), colours optionally colour-blind friendly |
| **Optimize (HDD)** | Joins split files, moves Windows boot files and folders to the fastest zone at the front, moves large files that have not changed for a long time to the end and closes gaps until free space is in one piece |
| **More actions** | Defragment only · Consolidate free space · **Boot optimization** (Windows rebuilds the boot layout, boot files move to the front in load order) · **Optimize the MFT** (join the Master File Table) · **Check drive** (file system with `chkdsk /scan`, optionally once before the first optimization) · **Rules for this drive** (own settings and exclusions) |
| **SSD** | TRIM through the Windows drive optimizer. Only heavily split files get defragmented (limit adjustable), sparing the SSD |
| **Several drives** | Compact, normal or detailed list with status, used space, health dot and progress per drive. Without a selection one click analyses all drives, tick and **Maintain selected** does the right thing per drive. The header shows drives with health warnings and the next scheduled run. Different disks run at the same time, drives on the same disk one after another. Plugged-in drives appear at once, even during a run, and can be started right away |
| **Result** | After every run a short bar: fragmentation before → after, files and amount of data, duration and skipped items, with a button to close it |
| **Progress** | Percent, running time, speed, estimated time left and "done around", per drive and overall, also in the notification area card. Pause and stop at any time, "afterwards" selectable (exit, sleep, hibernate, shut down). If a run ends because of shutdown, restart, an update or a crash, Gimbo continues it at the next start |
| **Health (SMART)** | All values straight from the drive: the full attribute table for SATA (value, worst, threshold, raw), the health log for NVMe (wear, data written, spare, unsafe shutdowns, media errors …). Every value explains its meaning on hover. With bad values Gimbo asks before optimizing. The values are recorded daily: if bad sectors or heat appear, Gimbo warns once |
| **Single files** | Drop files and folders onto the window or defragment them by right-clicking in Explorer (switch in the settings) |
| **Fast folders** | On hard disks, chosen folders (e.g. games) go to the fast start and never count as "rarely used" |
| **History and forecast** | Fragmentation chart per hard disk with all optimizations and an estimate of when the next optimization pays off |
| **Automation** | Schedule (daily, weekly, monthly) through Windows Task Scheduler without an administrator prompt; missed runs are made up; at startup Gimbo checks the task against the settings and only maintains when a run is really due. Plus maintenance when idle (at most daily, weekly or monthly), pause while the PC is in use or something runs full screen, gentle background priority, only where needed |
| **Other defragmenters** | Windows' scheduled drive optimization can be turned off under Schedule, where Gimbo tells you who is maintaining your drives and warns you if nobody does any more. Tasks or services of other defragmenters can be turned off under *Settings → Advanced* so several programs do not work against each other |
| **Reports** | A page of its own in the sidebar: overall report for all drives, drive report (map, figures, all SMART values, the most fragmented files, history) and run report for a period. As HTML in a window of their own with search, zoom, print and PDF (or in the browser), saved automatically after every run if you like. Open saved reports, show them in the folder or move them to the recycle bin |
| **Notification area** | Start with Windows (optionally in the notification area only), close to the notification area, progress card on click, double-click opens the window, menu with pause, stop and "afterwards". Window size and position are remembered, "Original size" in the settings resets them |
| **More** | Windows notifications with the result, history of all runs with columns for fragmentation, moved data, duration and note, filters by kind and drive (choosable time range, optionally deleted automatically after X days), process priority, MFT reserve, exclusions by path or pattern, pause on battery, back up and restore settings and history in one file |
| **Updates** | Checks GitHub once a day and installs by itself if you like, as soon as no run is active (running optimizations carry on after the restart). *Settings → About* shows the changes of the new version right away, along with the full changelog to fold out, even offline |
| **Analysis** | NTFS is read directly from the MFT: hundreds of thousands of files in a few seconds. FAT32 and exFAT through the folders. Detects HDD, SSD, connection (NVMe, SATA, USB) and TRIM by itself. Drives on which Windows blocks third-party tools (e.g. Xbox game drives) are maintained through the Windows drive optimizer |

## What you can rely on

- **Only Windows itself moves data.** Gimbo exclusively uses the NTFS defragmentation interface (`FSCTL_MOVE_FILE`): the file system copies the data and switches over only afterwards. Every file stays valid even after a power cut.
- **Check first, then move.** Before every step Gimbo reads the real location of the file and whether the target is really free. If another program changed something, it re-plans instead of carrying on blindly.
- **System files stay where they are.** Page file, hibernation file, NTFS metadata, shadow copies and locked files are never touched. The MFT is only joined when you explicitly ask for it.
- **Restore points stay.** If a drive has restore points, Gimbo only joins fragmented files there and rearranges nothing: every move fills their storage, and Windows then deletes old points. Before the run Gimbo shows about how much they will grow, afterwards how much they actually grew.
- **No needless writing.** Automation optimizes an HDD only from an adjustable fragmentation (only what can be fixed counts: excluded, locked and compressed files do not) or when its free space is heavily scattered (the history then names the reason), data drives consisting almost only of large files are not reshuffled, SSDs get TRIM instead of constant defragmentation, and automation never writes to drives with critical SMART values, and to drives with warnings only if you allow it under Schedule.
- **Only genuine updates.** Every release is signed with the Gimbo key, which only exists on the developer's PC. Gimbo installs an update only if signature and checksum match the package, otherwise it downloads nothing.
- **Light in the background.** While Gimbo waits in the tray it ticks only rarely and hands its memory back to Windows.

## Map colours

| Colour | Meaning |
|---|---|
| <picture><img src="https://img.shields.io/badge/-%20-4C8DF0?style=flat-square" alt="4C8DF0"></picture> | Files in one piece |
| <picture><img src="https://img.shields.io/badge/-%20-F24E5E?style=flat-square" alt="F24E5E"></picture> | Fragmented, scattered in several pieces |
| <picture><img src="https://img.shields.io/badge/-%20-F5B83D?style=flat-square" alt="F5B83D"></picture> | Folder indexes |
| <picture><img src="https://img.shields.io/badge/-%20-2DC2B4?style=flat-square" alt="2DC2B4"></picture> | Large files (videos, archives, images) |
| <picture><img src="https://img.shields.io/badge/-%20-A78BFA?style=flat-square" alt="A78BFA"></picture> | Windows boot files |
| <picture><img src="https://img.shields.io/badge/-%20-E06CF0?style=flat-square" alt="E06CF0"></picture> | MFT, the NTFS index |
| <picture><img src="https://img.shields.io/badge/-%20-4A3F6B?style=flat-square" alt="4A3F6B"></picture> | MFT reserve (free, but kept for the MFT) |
| <picture><img src="https://img.shields.io/badge/-%20-7A8092?style=flat-square" alt="7A8092"></picture> | System, fixed (page file, hibernation, locked) |
| <picture><img src="https://img.shields.io/badge/-%20-8ADB5A?style=flat-square" alt="8ADB5A"></picture> | Optimized during this run |
| <picture><img src="https://img.shields.io/badge/-%20-3A3D45?style=flat-square" alt="3A3D45"></picture> | Free |

*Settings → General → Map colours* offers a colour-blind friendly palette (blue and orange instead of red and green).

## Screenshots

<table>
<tr>
<td width="50%"><img src="docs/screenshots/en/optimieren.png" alt="Several drives at once"><br><sub><b>Several drives at once · time left · "afterwards"</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/ergebnis.png" alt="After optimizing"><br><sub><b>After optimizing · data at the front, free space in one piece</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/smart-hdd.png" alt="SMART values"><br><sub><b>All SMART values with explanations</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/liste-ausfuehrlich.png" alt="Detailed list"><br><sub><b>Detailed drive list</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/zeitplan.png" alt="Schedule and automation"><br><sub><b>Schedule and automation</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/einstellungen.png" alt="Settings"><br><sub><b>Settings</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/start-hell.png" alt="Light theme"><br><sub><b>Light theme</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/tray-karte.png" alt="Notification area"><br><sub><b>Notification area · card on click</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/berichte.png" alt="Reports"><br><sub><b>Reports · overall, drive, runs</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/verlauf.png" alt="History"><br><sub><b>History of all runs · filters by kind and drive</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/verlauf-diagramm.png" alt="Fragmentation over time"><br><sub><b>Fragmentation over time · forecast</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/regeln.png" alt="Rules per drive"><br><sub><b>Rules per drive</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/bericht-fenster.png" alt="Report window"><br><sub><b>Report in a window of its own · search, zoom, PDF</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/einstellungen-erweitert.png" alt="Advanced settings"><br><sub><b>Advanced · back up and restore</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/en/ueber-changelog.png" alt="Changelog in the app"><br><sub><b>Changelog in the app · every version to fold out</b></sub></td>
<td width="50%"><img src="docs/screenshots/en/ssd.png" alt="SSD"><br><sub><b>SSD · TRIM instead of moving</b></sub></td>
</tr>
</table>

## Command line

For scripts and shortcuts. The examples use the short `gimbo-defragger`: after installing it works via Win+R and `Start-Process`; in the command prompt and in scripts use the full path (`"C:\Program Files\Gimbo Defragger\Gimbo Defragger.exe"` or the unzipped EXE):

| Command | What happens |
|---|---|
| `gimbo-defragger --optimize D: E:` | Optimizes D: and E: (`--defrag`, `--consolidate`, `--trim`, `--mft` likewise) |
| `gimbo-defragger --maintain --all` | Maintains all drives like the schedule: optimize hard disks, TRIM SSDs |
| `gimbo-defragger --boot` | Boot optimization of the Windows drive |
| `gimbo-defragger --check D:` | Checks the file system of D: |
| `gimbo-defragger --files "D:\Games\Game"` | Defragments the files of a folder |
| `gimbo-defragger --analyze --all` | Reads all drives and prints their fragmentation |

`--exit` closes Gimbo when the work is done, without questions (meant for your own Task Scheduler jobs): where Gimbo would otherwise ask, for example about restore points or bad health values, it leaves the drive out and says so in a notification. `/?` lists all commands. If Gimbo is already running, the open window takes over the job.

## Why HDDs are treated differently

A hard disk reads about twice as fast at the outside (the start) as at the inside, and every jump of the read head costs milliseconds.
Gimbo therefore puts what Windows needs at startup and every day at the front, moves rarely used large files to the end and makes sure
free space is in one piece, so new files are written contiguously right away. An SSD has no read head: TRIM is the real maintenance
there, moving data would only cause needless wear.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Defragger"></p>

## License and legal

- [MIT License](LICENSE) © 2026 Hiarni. Libraries used and their licenses: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md), also in the program under *Settings → About*.
- Provided without warranty. Gimbo only moves data through the Windows interface; still, back up your data before optimizing important drives.
- Microsoft, Windows, Xbox and NTFS are trademarks of the Microsoft group of companies. Gimbo Defragger is not affiliated with Microsoft.
