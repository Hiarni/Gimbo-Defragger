<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="Gimbo Defragger">

# Changelog

**Everything new in Gimbo Defragger, latest version first.**

[Download](../../releases) · [README](README.en.md)

</div>

## 0.9.1-alpha

- New "Reports" page in the sidebar: overall report for all drives, drive report and run report for a period (today up to all runs)
- Saved reports in a list: open, show in folder or move to the recycle bin, location of your choice
- If you like, a report per drive is saved automatically after every run, also for schedule and idle runs
- Reports show the advice, MFT pieces and coloured figures; the overall report shows all maps compactly side by side
- Own symbol in the notification area, in Windows notifications and pop-ups: the tile with the blocks from the icon, easy to recognise and not mixed up with other Gimbo apps

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Defragger@main/docs/badges/fix-en-2.svg" alt="2 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/History-8B5CF6?style=flat-square" alt="History"></picture> | Boot optimization, closing gaps and joining the MFT now show their names in the history instead of “Analysis” |
| <picture><img src="https://img.shields.io/badge/Notices-F59E0B?style=flat-square" alt="Notices"></picture> | Durations like “1 min 26 s” no longer wrap between number and unit |

</details>

## 0.9.0-alpha

- First alpha version: block map coloured by category that moves along live during a run, with details on hover and five selectable styles (flat by default)
- Optimize for HDDs: defragment, boot files and folders to the front, large rarely used files to the end, close gaps
- More actions: defragment only, consolidate free space, boot optimization in load order and MFT optimization
- SSDs: TRIM through Windows, defragmenting only heavily split files; drives locked by Windows (e.g. Xbox) through the Windows drive optimizer
- Several drives in one list (compact, normal, detailed), maintain one or several at once, different disks at the same time
- Progress with running time, speed and estimated time left, pause and stop, choice of what happens afterwards (exit, sleep, hibernate, shut down)
- Health (SMART) with all values for SATA and NVMe, every value explained on hover, a prompt before optimizing when values look bad
- Schedule through Windows Task Scheduler and maintenance when idle, with pause while the PC is in use, gentle background priority and selectable process priority
- Windows' own drive optimizer and other defragmenters can be turned off so only Gimbo maintains the drives
- Report per drive as HTML with map, figures, SMART values and the most fragmented files
- Notification area with card and menu, start with Windows, Windows notifications, history, updates from GitHub or via winget, light and dark theme, German and English, licenses viewable in the program
