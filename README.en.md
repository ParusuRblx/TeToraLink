<div align="center">

<img src="assets/TeToraLink.svg" alt="TeToraLink icon" width="128">

# TeToraLink

[日本語](README.md) | **English**

[![Latest release](https://img.shields.io/github/v/release/ParusuRblx/TeToraLink?style=flat&logo=github)](https://github.com/ParusuRblx/TeToraLink/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ParusuRblx/TeToraLink/total?style=flat)](https://github.com/ParusuRblx/TeToraLink/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%2F%2011-0078D4?style=flat)

[Download](https://github.com/ParusuRblx/TeToraLink/releases/latest) · [Installation](#installation) · [Requirements](#requirements) · [Usage](#usage) · [Troubleshooting](#troubleshooting) · [Build from source](#build-from-source)

</div>

TeToraLink (てトラリンク) is a Windows app that uses trackers mounted on the backs of your hands to control the position and orientation of your left and right hands in SteamVR.

## Overview

A tracker on the back of your hand sits at a different position and angle from a controller held in your hand. To measure this difference, hold each controller as you normally would and calibrate each hand.

TeToraLink corrects for that difference and sends the resulting hand position and orientation to SteamVR as a virtual tracker for each hand. Replacing the controller’s tracking data with the tracker’s movement in this way is called an **override**.

Restart SteamVR after enabling or disabling the override. Once it’s enabled, you can switch trackers and fine-tune the position and orientation of each hand without restarting SteamVR.

For more details, see [How it works](#how-it-works).

## Use cases

- Reflect your hand pose with trackers on the backs of your hands, without holding controllers.
- Keep your hands free while dancing or moving vigorously.
- Use trackers for hand position and orientation alongside your headset’s hand tracking.
- Get more stable hand positions than your headset’s hand tracking provides.

> [!NOTE]
> TeToraLink does not track individual fingers. For finger movement, use your controllers or your headset’s hand tracking alongside it.

## Requirements

- Windows 10 or 11
- SteamVR
- Left and right controllers (for calibration)
- One tracker mounted on the back of each hand

You’ll also need straps to attach the trackers to your hands. These are not included.

TeToraLink has been tested with Lighthouse trackers. You can also select other devices that SteamVR recognizes as a `Generic Tracker` and that report a valid pose, but compatibility with every device has not been verified.

> [!IMPORTANT]
> If you use different tracking systems together, such as a Quest or PICO headset with Lighthouse trackers, align their tracking spaces first. TeToraLink measures the offset between each tracker and controller, but it does not synchronize tracking spaces.

<p align="center">
  <img src="docs/images/tracker-mount.png" alt="Tracker strapped to the back of a hand" width="560">
</p>

## Installation

1. Download `TeToraLink-Setup.exe` from the [latest release](https://github.com/ParusuRblx/TeToraLink/releases/latest).
2. Exit SteamVR, run the installer, and follow the on-screen instructions.
3. After installation, start SteamVR.
4. Open **TeToraLink** from the Start menu or the desktop shortcut.

The default installation folder is `%LOCALAPPDATA%\Programs\TeToraLink`.

> [!NOTE]
> If the download or launch is blocked, see [Antivirus warnings](#antivirus-warnings).

## Usage

### Setup and calibration

1. Start SteamVR and turn on your controllers and trackers.
2. Follow the prompts to select a controller and a tracker for each hand.
3. To use **Auto-detect**, keep the controller still and move only the tracker on the back of that hand for a few seconds. If detection fails, select the tracker from the list.
4. Hold the controller in your usual grip and keep your hand still while calibrating. Repeat for the other hand.
5. On the dashboard, select **Enable override**, then restart SteamVR.

> [!NOTE]
> SteamVR must be running to calibrate your hands or to enable or disable the override.

<p align="center">
  <img src="docs/images/dashboard_en.png" alt="TeToraLink dashboard" width="760">
</p>

### Recalibration and offset adjustment

While SteamVR is running, you can recalibrate either hand from the dashboard. Select **Adjust offset** to fine-tune position and orientation. These adjustments are kept after recalibration, and you can reset them at any time.

### Tracking interruptions

| What happens | How the virtual tracker responds |
| --- | --- |
| The physical tracker temporarily loses tracking | Holds the last known pose |
| Tracking resumes | Follows the physical tracker again |
| The physical tracker disconnects from SteamVR | Marks its pose as invalid after about 1.5 seconds |

### Settings

Select **Settings** at the bottom of the window.

- **Display language** follows your system language by default.
- **Don’t show the SteamVR restart reminder** hides the reminder. Selecting **Don’t show this message again** in the reminder has the same effect. Clear the checkbox to show the reminder again.

## Troubleshooting

### I can’t calibrate my hands or switch the override on or off

Make sure SteamVR is running.

### Antivirus warnings

Windows or your antivirus software may display a warning when you download or run the installer. TeToraLink is easily flagged as a false positive because:

- The installer is not code-signed.
- It was released recently and has little usage history.
- It modifies SteamVR configuration files.

The source code is public, so you can also [build the app yourself](#build-from-source).

> [!IMPORTANT]
> Only follow the steps below for files downloaded from the [official release page](https://github.com/ParusuRblx/TeToraLink/releases/latest). If you’re unsure about a detection, keep the file quarantined and [report the issue](#report-an-issue).

#### SmartScreen displays a warning

If you see **Windows protected your PC**, select **More info** to review the app details. If you trust the file and want to continue, select **Run anyway**.

#### A file was removed or quarantined

1. Check your antivirus software’s quarantine or detection history, and restore the file once you’ve confirmed it’s a false positive. In Windows Security, go to **Virus & threat protection** → **Protection history**.
2. To keep it from being removed again, add an exclusion for the installation folder (`%LOCALAPPDATA%\Programs\TeToraLink` by default). In Windows Security, go to **Virus & threat protection** → **Manage settings** → **Add or remove exclusions**. Keep the exclusion as narrow as possible.
3. Run the installer again.

#### Verify the installer

Open PowerShell in the folder containing the installer and run the following command. Compare the result with the SHA-256 hash listed on the release page for the version you downloaded.

```powershell
Get-FileHash .\TeToraLink-Setup.exe -Algorithm SHA256
```

If the hashes differ, do not run the installer. If you believe it’s a false positive, reporting it to your antivirus vendor helps get it resolved. If the problem persists, [report an issue](#report-an-issue).

### Driver registration fails

Make sure SteamVR is installed, then run the installer again to retry driver registration.

### The override doesn’t take effect

If the override isn’t applied right after SteamVR starts or after calibration, try putting the affected controller to sleep and waking it again. Switching to hand tracking is one way to put a controller to sleep.

### Report an issue

Report bugs on [GitHub Issues](https://github.com/ParusuRblx/TeToraLink/issues). If needed, attach a diagnostic report: select **Settings** → **Save diagnostic report** at the bottom of the window.

> [!CAUTION]
> Diagnostic reports may include device serial numbers and your Windows username. Review the contents before sharing.

## Updates and removal

### Update

1. Close TeToraLink and SteamVR.
2. Run the new installer and install over the existing installation folder.

Only if you choose a different folder, restart SteamVR before opening TeToraLink.

### Uninstall

1. Start SteamVR and select **Disable override** in TeToraLink.
2. Close TeToraLink and SteamVR.
3. In Windows Settings, go to **Apps** → **Installed apps** (**Apps & features** on Windows 10) and uninstall **TeToraLink**.

The uninstaller stops if SteamVR is running or if the driver can’t be unregistered. Close both apps, resolve the issue, and try again. The setup and calibration values saved in SteamVR remain after you uninstall TeToraLink.

### Remove saved settings

To reset the display language and restart reminder, close TeToraLink and delete `%LOCALAPPDATA%\TeToraLink\settings.json`.

Settings also remain in SteamVR’s configuration file after uninstalling. To remove them, first disable the override and [uninstall TeToraLink](#uninstall). Deleting these settings while the override is enabled may prevent you from restoring your previous `TrackingOverrides` entries.

1. Exit SteamVR.
2. Back up `steamvr.vrsettings`. The default location is `C:\Program Files (x86)\Steam\config\steamvr.vrsettings`. If you installed Steam elsewhere, look in the `config` folder under your Steam installation.
3. Open `steamvr.vrsettings` in a text editor and remove these two sections:
   - `driver_tetoralink`
   - `driver_tetoralink_setup`
4. If either of the following entries remains in the `TrackingOverrides` section, remove only that entry. Keep the section itself and all other entries.
   - `/devices/tetoralink/HTOB-LEFT-001`
   - `/devices/tetoralink/HTOB-RIGHT-001`
5. Save and close the file.

> [!CAUTION]
> Invalid JSON can prevent SteamVR from loading its settings. After removing entries, check that the surrounding commas and braces are intact. If anything goes wrong, restore the backup from step 2.

## How it works

TeToraLink uses SteamVR’s `TrackingOverrides` feature.

1. During calibration, TeToraLink measures the controller’s position and orientation relative to its tracker and saves the difference as an offset.
2. During use, it applies that offset to the physical tracker’s pose and sends the result to SteamVR as a virtual tracker.
3. It assigns the virtual tracker to the corresponding hand in `TrackingOverrides`.

While the override is enabled, `TrackingOverrides` keeps pointing at the same virtual tracker for each hand. This means you can switch physical trackers and adjust offsets entirely within TeToraLink. The offsets apply to all SteamVR apps.

> [!NOTE]
> `TrackingOverrides` is a SteamVR setting that makes SteamVR use another device’s tracking data in place of a controller’s.

## Build from source

### Build requirements

- Windows 10 or 11
- Visual Studio 2022 with the **Desktop development with C++** workload
- CMake 3.20 or later
- .NET 8 SDK
- [Valve OpenVR SDK](https://github.com/ValveSoftware/openvr)
- Inno Setup 6

The OpenVR SDK root must contain `headers/openvr_driver.h` and `lib/win64/openvr_api.lib`.

### Build steps

Run these commands in PowerShell from the repository root. Set `OPENVR_SDK_ROOT` to your OpenVR SDK directory.

```powershell
cmake -S . -B build -DOPENVR_SDK_ROOT="C:/SDK/openvr"
.\tools\build-installer.ps1
```

`build-installer.ps1` builds the driver and the app, then creates the installer. When the build succeeds, `dist/TeToraLink-Setup.exe` is generated.

## License

The source code is released under the [MIT License](LICENSE).

Third-party software is subject to its own licenses. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for the OpenVR SDK license and copyright notices.

## Use of generative AI

Generative AI is used in an auxiliary capacity in parts of development and maintenance, such as proposing code and fixes, research, and writing documentation. The developer verifies that the software works before publishing.