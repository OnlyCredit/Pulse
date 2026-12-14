<p align="center"><img src="pulse.svg" alt="Pulse — Memory and storage tools for Windows" width="100%"></p>

<p align="center"><b>Windows x64</b> &nbsp; · &nbsp; <b>Portable</b> &nbsp; · &nbsp; <b>Offline insights</b></p>
<p align="center">
<a href="https://github.com/OnlyCredit/Pulse/releases/latest/download/Pulse.exe"><img alt="Download Pulse.exe for Windows" src="https://img.shields.io/badge/Download_Pulse.exe-86f2c4?style=for-the-badge&amp;logo=windows&amp;logoColor=101416"></a>
<a href="https://github.com/OnlyCredit/Pulse/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/OnlyCredit/Pulse?style=for-the-badge&amp;color=24493f"></a>
</p>
<p align="center"><a href="https://github.com/OnlyCredit/Pulse/releases">All releases</a> · <a href="https://github.com/OnlyCredit/Pulse/releases/latest/download/SHA256SUMS.txt">Verify download</a> · <a href="https://github.com/OnlyCredit/Pulse/archive/refs/heads/main.zip">Source ZIP</a> · <a href="https://github.com/OnlyCredit/Pulse/issues/new">Report a bug</a></p>

Pulse lives in the Windows system tray. See how much memory is available, review old temporary files and choose when to run cleanup. No account, installer or background service is required.

<p align="center"><img src="overview.png" width="820" alt="Simple Mode with sample memory readings and shortcuts for cleanup, gaming and RAM settings"></p>

## Get started

1. Download **Pulse.exe** for Windows 10 or 11 x64 with .NET Framework 4.8. The executable is unsigned. Compare the result of `Get-FileHash .\Pulse.exe -Algorithm SHA256` with the release checksum.
2. Open **Scan files**. Select temporary files you recognize and review the total before confirming. Restore files through the Windows Recycle Bin.
3. Close the window to keep Pulse in the tray. Click the icon to reopen it or right-click and choose **Exit Pulse** to quit.

## Pulse Insights

Home checks memory, sustained CPU load and free space locally. When memory is tight, Pulse can show a large process and offer to review apps. Working sets may include shared pages. Insights never closes applications.

Open **PC details** for live readings and a headroom estimate. **Diagnostics** includes drive health, a PresentMon CSV reader and load history. Optional online tests contact Windows Update, Cloudflare or Fast.com. Temperature alerts work while PC details is visible and require supported sensors. CPU temperature uses an existing LibreHardwareMonitor or OpenHardwareMonitor WMI provider.

## Choose what runs automatically

| Feature | Default | Controls |
| --- | --- | --- |
| File schedule | Weekly scan only | Off, daily, weekly, every 30 days or under 10% free space |
| Automatic recycling | Off | Eligible .tmp files in the current user's Local Temp folder |
| Auto RAM | Off for new users | RAM usage, timer, or both |
| Gaming | Manual | Pause RAM trimming, inspect apps and open Windows Game Mode |

Scheduled cleanup requires Pulse to be running. Files must be at least seven days old and unchanged for seven days. Locked files are skipped. Manual scans include other temporary file types. Disk space is reclaimed when the Recycle Bin is emptied. Pulse never empties it.

<details><summary><b>How memory trimming works</b></summary>

<p><img src="memory.png" alt="Auto RAM threshold and pause settings" width="740"></p>

Usage mode checks every 15 seconds with a five-minute cooldown. Timer mode runs every 5 to 1,440 minutes, even at low usage. Combined mode checks the threshold at each interval. The timer starts on save, launch or resume. Background results appear as a tray dot. History compares available RAM before, just after and one minute later. Other activity affects these readings.

Pulse requests working-set trimming for eligible minimized applications using at least 64 MB. It skips the foreground process. Apps may take longer to resume. Pause Auto RAM before playing if you notice stutters. Pausing lasts until you resume or restart Pulse.

</details>

## Build and verify

Run `build.cmd` from the source folder. The Windows .NET Framework compiler creates `build\Pulse.exe` using the included C# source and icon. See [local test coverage](TESTING.md) for checks and limitations.

Settings and the latest schedule summary stay in `HKCU\Software\PulseCleaner`. Session history clears on exit. The Advanced mode shortcuts launch Windows tools, some of which request administrator access. Review their selections separately.


