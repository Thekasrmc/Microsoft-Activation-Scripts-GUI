# Microsoft Activation Scripts GUI

An independent Windows desktop interface for selected workflows from [Microsoft Activation Scripts (MAS)](https://github.com/massgravel/Microsoft-Activation-Scripts). The app brings common actions, system checks, troubleshooting, and an official Microsoft 365 installer download together in one place.

<p align="center">
  <img src="MAS%20GUI/logo.png" alt="Microsoft Activation Scripts GUI logo" width="112">
</p>

<p align="center">
  <a href="https://github.com/Thekasrmc/Microsoft-Activation-Scripts-GUI/releases/latest">Download the latest version</a>
  ·
  <a href="https://github.com/Thekasrmc/Microsoft-Activation-Scripts-GUI/issues">Report a problem</a>
</p>

<p align="center">
  <img src="docs/screenshot/main-window.png" alt="Microsoft Activation Scripts GUI main window" width="900">
</p>

## Download and start

1. Download **[MAS_GUI.exe](https://github.com/Thekasrmc/Microsoft-Activation-Scripts-GUI/releases/latest/download/MAS_GUI.exe)** from the latest GitHub Release.
2. Put the executable by itself in a dedicated folder, such as `C:\Apps\MAS GUI`. The integrity check reports any extra files in that folder.
3. Open the executable. Windows may request administrator permission because some system and MAS workflows require it.
4. Choose a tool and follow its confirmation prompts. Progress and messages appear in the Activity Log.

The release is a self-contained, single-file Windows x64 app; you do not need to install .NET or download `MAS_AIO.cmd` separately.

## Release integrity check

In Release builds that include this check, the app connects to this repository's GitHub Releases and compares the running executable's SHA-256 with published release assets. It also checks that the dedicated app folder contains only the matching release executable. A file that does not match, or an unexpected or missing file, prevents the main window from opening and is reported to the user. Files are never deleted automatically.

An Internet connection is required each time the app starts, and GitHub API availability and rate limits apply. If GitHub cannot be reached or does not provide usable SHA-256 metadata, the app will not start. This verifies that the file matches an asset published in this repository; it cannot prove which URL was used to obtain identical bytes, guarantee protection against someone who modifies the verifier itself, or prevent every form of local tampering.

Older release builds do not include this startup check. Download the latest release to get the version with GitHub Release verification.

## VirusTotal scan

The [VirusTotal report for this file's SHA-256](https://www.virustotal.com/gui/file/db345e64e3b99d516a84cf3b6576bd1384b233cceeb02df84e30038cd9c46b34?nocache=1) is available for review. In the screenshot below, 1 of 65 security vendors flagged the file as `W32.Malware.ECBE3937`. The project maintainer believes this isolated detection is a false positive; this is the maintainer's assessment, not a confirmation from VirusTotal or the vendor.

<p align="center">
  <img src="docs/screenshot/virustotal-v1.1.0.png" alt="VirusTotal scan showing 1 of 65 vendors flagged the file" width="900">
</p>

VirusTotal results can change over time. A single-vendor detection can be a false positive. Antivirus software may flag or quarantine this app, and we cannot guarantee otherwise. Review the current report and download only from this project's official Releases page. This report applies only to the exact file with the SHA-256 shown above; other builds have different hashes.

## What it includes

- **MAS workflows:** Open supported HWID, Ohook, TSforge, and Online KMS actions.
- **Windows and Office tools:** Check activation status and open supported edition and licensing menus.
- **Microsoft 365 setup:** Download the official Microsoft installer to a temporary folder (or reuse a cached copy), show download progress in the Activity Log, and open it for an interactive setup. The app does not install Office silently.
- **Troubleshooting and extras:** Access supported repair tasks and utility options.
- **Activity Log:** Review session output or open the full log in a separate window.

Some MAS workflows open the original MAS console so its own checks, choices, and confirmation steps are preserved. Follow the prompts shown there as well.

## How to use the app

1. Open the app and choose the tool you need. Approve the Windows permission prompt only for workflows that require administrator access.
2. Read the confirmation dialog before continuing. Some tools open the MAS console; complete the prompts in that window too.
3. Check the Activity Log for progress and results. Use **Full Log** if you need to review more output.

### Install Microsoft 365 and activate Office separately

1. Select **Microsoft 365** and confirm. The app downloads and opens Microsoft's interactive installer; follow its prompts to install Office.
2. Installing Microsoft 365 does **not** activate Office. After installation, select **Ohook** separately if you need that supported MAS activation method and have a valid Office license.
3. Check the Activity Log and open an Office app to confirm it works. The app's Click-to-Run detection is only an installation check; it does not verify activation or that Word or Excel starts correctly.

## Temporary files and limitations

- The embedded MAS script is written to a uniquely named temporary file when needed and removed after its workflow ends. If a workflow cannot be stopped safely or Windows prevents cleanup, the file may remain.
- The Microsoft installer is cached at `%TEMP%\MAS GUI\OfficeSetup.exe` and reused if it passes basic file checks. The app does not automatically delete this cached installer.
- The app checks Office Click-to-Run registry information before and after setup and records the installer's exit code. This does not confirm that Word or Excel starts correctly or that Office is activated.
- MAS cache files created by older versions are not automatically deleted by this update.
- An Internet connection is required to download the Microsoft installer and for online MAS workflows.

## Important

- This is an independent graphical frontend, not the official MAS project. The MAS script comes from the upstream project linked above; see its documentation and license for details.
- Activation and repair workflows may change Windows or Office licensing and system state. Read prompts and review the output before proceeding.
- **Fix Licensing** may clear licensing records and require Windows or Office to be activated again.
- Use only software and product keys you are licensed to use. This app does not provide a license or product key.

## Technology and license

Built with **WPF**, **.NET 10**, and [WPF-UI](https://github.com/lepoco/wpfui). See [LICENSE](LICENSE) for this repository's license. The upstream MAS project has its own source, documentation, and licensing.
