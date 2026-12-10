# WHITE ALBUM 2 Mobile

An unofficial native mobile port of the Windows visual novel WHITE ALBUM 2 for Android and iOS devices. Builds upon already existing work by faithfully redesigning and reconfiguring the entirety of the UI and implementing new mobile quality of life features. Play offline using game files from your own installation.

[View image previews](https://imgur.com/a/2c0snzY)

[Compatibility](#compatibility) · [iOS devices](#ios-devices) · [Android](#android) · [Translations and Special Contents](#translations-and-special-contents) · [Import Windows saves](#import-windows-saves) · [Troubleshooting](#troubleshooting-and-updates)

## Features

- **Mobile reading.** Read in portrait or landscape with adjustable dialogue and full-page text, customizable layouts, and touch controls.
- **Resume on launch.** Pick up from your last reading position when automatic resume is enabled.
- **Controller support.** Use a gamepad to read, navigate menus, and customize the HUD. Menu shortcuts appear together in the lower-left corner. Configure hotkeys, icons, and vibration under **Options → Option 4 → Controller Configuration**.
- **Story haptics.** Optional vibration feedback on supported devices.
- **Game setup and translations.** Check your game files, import supported English patches, and switch between MAO TL and Todokanai while reading.
- **Special Contents.** Launch the companion edition from Game Setup.
- **Save transfers.** Import supported Windows saves or move numbered saves between Android and iOS. [Windows save import](PC_SAVE_IMPORT.md)

## Compatibility

| Item | Target |
| --- | --- |
| iOS devices | ARM64 devices running iOS 15 or later |
| Android | ARM64 or ARMv7 phones and tablets running Android 7.0 or later with compatible Vulkan graphics |
| Controllers | Gamepads recognized by Android or iOS, with PlayStation, Xbox, Nintendo Switch, and generic button prompts |
| Phone resolutions | Responsive layout. Example portrait resolutions include 720 × 1600, 1080 × 1920, 1080 × 2400, 1170 × 2532, 1320 × 2868, and 1440 × 3200 pixels. |
| Orientation | Portrait, landscape left, and landscape right |

## Installation

### iOS devices

Download [iOS IPA for 0.5.2 Build 65][wa2-ios]. This public preview is unsigned and requires signing during installation. [SHA-256 checksums][wa2-checksums]

1. Install [Sideloadly](https://sideloadly.io/) on a Mac or Windows PC. On Windows, follow the prerequisites on the download page.
2. Connect your iOS device by USB, unlock it, and accept the computer trust prompt if shown.
3. In Sideloadly, select the device, drag in the IPA, enter the Apple Account used for signing, and click **Start**.
4. Follow Apple’s [Developer Mode instructions](https://developer.apple.com/documentation/xcode/enabling-developer-mode-on-a-device) if prompted. See the [Sideloadly FAQ](https://sideloadly.io/faq.html) for developer trust and seven-day renewal with a free account.

### Android

**Android 0.5.2 Build 65** is available as a single APK for compatible ARM64 and ARMv7 devices. [Download the Android APK][wa2-android]

[Android release notes][wa2-release] · [SHA-256 checksums][wa2-checksums]

Open the APK on your device and follow the Android installer. Uninstalling removes the app’s private data.

### Install the game files

WA2 Mobile uses the files from your own Windows copy of **WHITE ALBUM2**. Open **Game Setup** in the app on Android or iOS. The ZIP and Wi-Fi methods below are available in 0.5.1 and later.

**If you downloaded the game files on your phone**

1. Tap **Import Game ZIP** and choose the downloaded ZIP in the file picker. The ZIP should contain the extracted game files. A Windows installer needs to be unpacked on a computer first.
2. Wait for WA2 to extract and check the files. When it finishes, select **Play**. You can then delete the downloaded ZIP from your phone.

**If the game is already installed on your computer**

1. Connect your computer and phone to the same Wi-Fi network. In **Game Setup**, tap **Install from PC**.
2. Open the address shown on your phone in your computer's browser. Drop the original Windows installation folder onto the page, or use **Choose folder**. Send Main Game and Special Contents one at a time.
3. Select **Transfer to phone**. Keep Game Setup open until the transfer completes, then select **Play**. The transfer stays on your local network and does not require an internet connection.

For a fresh Wi-Fi install, your phone needs space for the installed game only. A ZIP import needs space for both the downloaded ZIP and the installed game. When replacing an existing installation, WA2 keeps the current files until the incoming copy passes its checks. Reinstalling game files preserves existing saves and settings.

You can still use **Import game folder** on Android for an already-extracted folder. On iOS, you can copy the prepared `Wa2Res` or `Wa2SC` folder directly into **WHITE ALBUM2** and select **Check files**. Keep the main game's `IC` folder inside `Wa2Res`. [Finder File Sharing](https://support.apple.com/en-us/119585) · [Apple Devices for Windows](https://support.apple.com/en-us/120402)

To return to Game Setup while playing, open **Options → Option 4 → Game setup**.

## Translations and Special Contents

| Edition | Language and patch behavior |
| --- | --- |
| Main game (`Wa2Res`) | Japanese and verified Todokanai or MAO TL 2.1.0 English revisions. The two verified English patches share saves. Japanese uses a separate profile. |
| Special Contents (`Wa2SC`) | Japanese and verified Todokanai or MAO TL English patches use separate companion saves. Import the companion patch with Special Contents selected. Keep the original Digital Novel folder alongside the companion archives to use document editions. |

Open **Translations** in Game Setup or **Options → Option 4**. Import the edition’s `en.pak` or a supported patch ZIP through Files. [Supported patch revisions and save compatibility](docs/TRANSLATION_PROFILES.txt)

Open imported Todokanai PDFs and supported local text from **Digital Novel** in Special Contents. Supplementary captions depend on your edition and media files. [Subtitle setup](SUBTITLE_NOTICE.md)

### Switch translations mid-playthrough

In the main game, open **Options → Option 4 → Translations**, select your installed MAO TL or Todokanai patch, and choose **Apply & reload**. The two verified English patches share saves, so you can switch and continue from the same passage.

Japanese uses a separate save profile. Special Contents keeps separate saves and reading positions for each language or translation.

## Import Windows saves

1. Copy an original Windows `.sav` file to your Android or iOS device.
2. Open the main game with matching game files and translation. Go to **Options → Option 4 → Save transfers → Import a save → Browse** and select the `.sav`.
3. In the **Load** screen that opens, choose a numbered destination slot. If it already contains a save, the app asks before replacing it.

Starting in 0.4.3, you can also bring over gallery unlocks and completed endings. Copy the Windows main game's `Sys.sav` and choose **Import Sys.sav** from the same **Save transfers** screen. Review the additions before merging them with your existing mobile progress.

[Full tutorial and supported Windows save formats](PC_SAVE_IMPORT.md).

## Troubleshooting and updates

- **Missing or invalid files.** Select **Check files** to see which archives are missing. For Main Game, make sure the ZIP or folder includes `IC`. Transfer one edition at a time.
- **English patch fails to import.** Check the supported revision and edition. If the ZIP is rejected, select its `en.pak` directly.
- **Save backup and transfer.** On either platform, use **Options → Option 4 → Save transfers** to export and import numbered slots as `.sav` files. Back up the iOS `saves` folder before changing signing accounts or reinstalling. Portable saves require a matching edition and compatible script revision.
- **Reporting an issue.** In the repository’s Issues tab, include the app build, device, OS, orientation, game edition, language or patch, and steps to reproduce.

## Credits and licenses

Based on the [Apple port by galhack](https://github.com/galhack/WhiteAlbum2_iOS) and the [Godot port by dorakyuraduang](https://github.com/dorakyuraduang/wa2-godot). Translation and caption credits include the Todokanai, MAO TL, and nxs7 contributors. **WHITE ALBUM 2** is a Leaf / AQUAPLUS title. [License scope](LICENSE) · [Third-party notices](THIRD_PARTY_NOTICES.md) · [Asset policy](ASSET_POLICY.md)

The iOS app uses FFmpeg 7.1.5 under the GNU LGPL version 2.1 or later. [FFmpeg source][wa2-ffmpeg] · [Relinking instructions](APPLE_PORT.md#ffmpeg-and-relinking)

OpenAI Codex was used in the development of this application.

[wa2-ios]: https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.5.2-build.65/WA2-Mobile-0.5.2-build65.ipa
[wa2-android]: https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.5.2-build.65/WA2-Mobile-0.5.2-build65.apk
[wa2-release]: https://github.com/arewhyand/white-album-2-mobile-port/releases/tag/v0.5.2-build.65
[wa2-checksums]: https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.5.2-build.65/SHA256SUMS.txt
[wa2-ffmpeg]: https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.5.2-build.65/ffmpeg-7.1.5.tar.xz
