# Microsoft Activation Scripts GUI

An independent Windows desktop interface for selected workflows from [Microsoft Activation Scripts (MAS)](https://github.com/massgravel/Microsoft-Activation-Scripts). It brings common actions, system checks, troubleshooting workflows, and an official Microsoft 365 installer download together in one place.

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
2. Run the executable directly; no special folder is required. Approve Windows administrator prompts only when a selected workflow requires elevated privileges.
3. Choose a tool and follow its confirmation prompts. Progress and status messages appear in the **Activity Log**.

The release is a self-contained, single-file Windows x64 build—you do not need to install .NET separately or download `MAS_AIO.cmd` manually.

## Smart App Control blocked the app

<p align="center">
  <img src="docs/screenshot/Smartapp.webp" alt="Smart App Control has blocked this app dialog" width="500">
</p>

If Windows displays **Smart App Control has blocked this app** (for example, blocking `MAS_GUI.exe` or a setup file because it was flagged as untrusted or potentially harmful), Smart App Control is blocking execution to protect your system.

- **Security note:** This project is an independent third-party GUI wrapper rather than a code-signed commercial release, so Windows or security tools may block it. Review the source code, verify the release source, and run only files you trust.
- **How to resolve:**
  - Open **Windows Security** > **App & browser control** > **Smart App Control settings**.
  - If Smart App Control is **On** and you choose to proceed after evaluating the risk, note that turning it **Off** is permanent on the current Windows installation unless you reset or reinstall Windows.
  - Alternatively, review or build the project from source yourself rather than running an unverified binary.

## Microsoft Defender SmartScreen warning

<p align="center">
  <img src="docs/screenshot/Unkownpus.png" alt="Microsoft Defender SmartScreen warning: Windows protected your PC" width="500">
</p>

The image above shows **Microsoft Defender SmartScreen** ("Windows protected your PC"). This is different from the **Smart App Control** warning described above; each has different options.

If you see this SmartScreen dialog:

1. Download `MAS_GUI.exe` only from this repository's [latest official Release](https://github.com/Thekasrmc/Microsoft-Activation-Scripts-GUI/releases/latest).
2. If you have confirmed the file came from that Release and still choose to run it, select **`More info`**, verify the prompt names `MAS_GUI.exe`, then select **`Run anyway`**. If you are unsure, select **`Don't run`**.

**Run anyway** bypasses the SmartScreen warning; it does not certify that the app is safe. The GitHub hash check confirms that the executable matches a published Release, but does not prove that the app is harmless.

## VirusTotal scan

You can review the [VirusTotal report for this file's SHA-256](https://www.virustotal.com/gui/file/db345e64e3b99d516a84cf3b6576bd1384b233cceeb02df84e30038cd9c46b34?nocache=1). In the screenshot below, 1 of 65 security vendors flagged the file as `W32.Malware.ECBE3937`. The maintainer considers this isolated detection a false positive; this reflects the maintainer's assessment rather than confirmation from VirusTotal or the security vendor.

<p align="center">
  <img src="docs/screenshot/virustotal-v1.1.0.png" alt="VirusTotal scan showing 1 of 65 vendors flagged the file" width="900">
</p>

Scan results can change over time, and a single-vendor detection may be a false positive, though antivirus software can still flag or quarantine the file. Check the current report, download only from this repository's official Releases page, and keep in mind that this report applies only to the exact SHA-256 hash above—other builds have different hashes.

## What it includes

- **MAS workflows:** Launch supported HWID, Ohook, TSforge, and Online KMS actions.
- **Windows and Office tools:** Inspect activation status and open supported edition and licensing menus.
- **Microsoft 365 setup:** Download the official Microsoft installer to a temporary folder (or reuse a cached copy), display download progress in the **Activity Log**, and launch Microsoft's interactive installer rather than installing silently.
- **Troubleshooting and extras:** Access supported repair tasks and utility options.
- **Activity Log:** View session output in real time or open the **Full Log** in a separate window.

Some MAS workflows open the original MAS console so its built-in checks, options, and confirmation prompts remain intact. Follow the instructions shown in that console window as well.


### Install Microsoft 365 and activate Office separately

1. Select **Microsoft 365** and confirm. The app downloads and launches Microsoft's interactive installer; follow its prompts to complete installation.
2. Installing Microsoft 365 does **not** activate Office. Once installation finishes, select **Ohook** separately if you want to use that supported MAS activation method and hold a valid Office license.
3. Check the **Activity Log** and open an Office app to verify it works. Click-to-Run detection only checks whether installation metadata is present—it does not verify activation or confirm that Word or Excel launches properly.

## Temporary files and limitations

- The embedded MAS script is extracted to a uniquely named temporary file when needed and deleted after the workflow completes. It may remain on disk if a workflow cannot exit cleanly or if Windows blocks cleanup.
- The Microsoft installer is cached at `%TEMP%\MAS GUI\OfficeSetup.exe` and reused when it passes basic file checks. The app does not remove this cached installer automatically.
- Office Click-to-Run registry checks run before and after setup alongside the installer exit code. These checks do not confirm that Word or Excel starts properly or that Office is activated.
- Cache files created by older versions are not removed automatically by this update.
- An Internet connection is required to download the Microsoft installer and run online MAS workflows.

## Important

- This is an independent graphical frontend, not the official MAS project. Underlying MAS scripts come from the upstream repository linked above—consult its documentation and license for details.
- Activation and repair workflows can modify Windows or Office licensing state and system configuration. Read all prompts and review output before proceeding.
- **Fix Licensing** may clear existing licensing records and require Windows or Office to be activated again.
- Use only software and product keys you are licensed to use. This app does not provide licenses or product keys.

## Technology and license

Built with **WPF**, **.NET 10**, and [WPF-UI](https://github.com/lepoco/wpfui). See [LICENSE](LICENSE) for this repository's licensing terms. The upstream MAS project maintains its own source code, documentation, and license.
