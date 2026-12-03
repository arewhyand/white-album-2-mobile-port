# WHITE ALBUM 2 Mobile

An unofficial mobile port of the Windows visual novel for iPhone, iPad, and Android. The app runs offline and reads the artwork, scripts, voices, music, and movies from your own installation of WHITE ALBUM 2. You can apply an English translation before import or add it through Game Setup.

[See the port running on iPhone and iPad](https://imgur.com/a/2c0snzY)

[Compatibility](#compatibility) · [iPhone and iPad](#iphone-and-ipad) · [Android](#android) · [Translations and Special Contents](#translations-and-special-contents) · [Build from source](#build-from-source)

## Features

- **Mobile reading.** Responsive dialogue windows and a full-page reader with adjustable text size, line spacing, and opacity. The full-page reader preserves authored page boundaries and reflows passages to fit the display.
- **Touch and display controls.** Classic, Compact, and Immersive control docks, left-handed placement, optional swipe gestures, and automatic or locked orientation. Original framing is the default. Experimental portrait composition applies to eligible layered scenes while retaining the original framing for CGs and movies.
- **Layout editor.** Open **Options → Mobile → Display → Customize Layout** from the title screen or while reading. Move the scene, dock and text independently, pinch to resize, or drag the edges of a full page. Portrait and landscape placements are saved separately. The title screen provides a sample scene for previews.
- **Story haptics.** On supported devices, optional pulses accompany 20 scripted moments across the three main chapters. Switch them on or off under **Options → Mobile → Touch**.
- **Startup and resume.** On a cold launch, the imported Leaf opening leads to the game’s title screen. In portrait, the margins follow the movie’s fade from black to white and back. With automatic resume enabled and a valid checkpoint, the app goes directly to the saved reading position.
- **Game Setup and patch management.** The launcher selects the edition and language, checks for missing or invalid archives, and imports supported English patches through Files. Verified English main-game patches can share saves and switch at the current passage.
- **Special Contents.** A separate catalog handles the companion edition’s mini-after stories, extra episode, digital novels, and voice dramas. The drama player remembers the chapter and playback position.
- **Progress and transfer.** Numbered save import and export, recovery after an interruption, and conversion for supported Windows saves. Build 61 includes a numeric chapter index for supported archives, so save slots can show an estimated playthrough percentage or cumulative chapter coverage. [Windows save import](PC_SAVE_IMPORT.md) · [Chapter progress setup](APPLE_PORT.md#optional-chapter-progress)

## Compatibility

| Item | Target |
| --- | --- |
| iPhone and iPad | ARM64 devices running iOS or iPadOS 15 or later |
| Android | Android 7.0 or later. The ARM64 APK requires Vulkan. The x86_64 emulator build uses OpenGL ES 3.1. |
| Orientation | Portrait, landscape left, and landscape right |
| Rendering | The original 16:9 scene canvas is 1280 × 720. The mobile interface adapts to the available viewport and safe-area insets. |

VoiceOver and native PDF reading on iOS still need broader device testing. Physical Android testing is pending. The Android PDF reader uses fit-page controls and restores the last page. [Changelog](CHANGELOG.md) · [Android verification and limits](docs/ANDROID_PARITY.md)

## Installation

### iPhone and iPad

Download [WA2-Mobile.ipa for 0.4.0 Build 61](https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.4.0-build.61/WA2-Mobile.ipa). This public preview is unsigned and requires signing during installation. [SHA-256 checksums](https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.4.0-build.61/SHA256SUMS.txt)

The IPA uses FFmpeg 7.1.5 under the GNU LGPL version 2.1 or later. [FFmpeg source](https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.4.0-build.61/ffmpeg-7.1.5.tar.xz) · [Relinking instructions](APPLE_PORT.md#ffmpeg-and-relinking)

1. Install [Sideloadly](https://sideloadly.io/) on a Mac or Windows PC. On Windows, follow the prerequisites on the download page.
2. Connect the iPhone or iPad by USB, unlock it, and accept the computer trust prompt if shown.
3. In Sideloadly, select the device, drag in the IPA, enter the Apple Account used for signing, and click **Start**.
4. Follow Apple’s [Developer Mode instructions](https://developer.apple.com/documentation/xcode/enabling-developer-mode-on-a-device) if prompted. See the [Sideloadly FAQ](https://sideloadly.io/faq.html) for developer trust and seven-day renewal with a free account.

### Android

**Android 0.4.0 Build 61** is available as a public preview for compatible ARM64 phones and tablets running Android 7.0 or later with Vulkan. [Download the Android APK](https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.4.0-build.61-android/WA2-Mobile-0.4.0-build61-Android-arm64.apk)

[Android release notes](https://github.com/arewhyand/white-album-2-mobile-port/releases/tag/v0.4.0-build.61-android) · [SHA-256 checksums](https://github.com/arewhyand/white-album-2-mobile-port/releases/download/v0.4.0-build.61-android/SHA256SUMS.txt) · [Installation and emulator guide](ANDROID_PORT.md)

Open the APK on the device and complete the Android package installer. Build 61 uses the same signing certificate as the earlier local Android builds. Install it over Build 60 to keep your imported game files, saves, and settings. Uninstalling removes the app’s private data.

### Prepare and import the game data

Create a folder named `Wa2Res`. Copy the top-level `.pak` files, including the movie archives, and the entire `IC` directory from the Windows installation. Preserve the original folder structure. The [game data preparation tool](tools/prepare_game_data.py) can copy the relevant files without modifying the installation.

```sh
python3 tools/prepare_game_data.py "/path/to/WHITE ALBUM2" "/path/to/staging/Wa2Res"
```

Use `python` on Windows if `python3` is unavailable. Prepare a separate `Wa2SC` folder from the companion edition if applicable.

On iPhone or iPad, transfer the folder to **WHITE ALBUM 2** using Finder or Apple Devices. You can transfer a ZIP and extract it in Files if your transfer tool accepts files only. The final layout is **On My iPhone** or **On My iPad** → **WHITE ALBUM 2** → `Wa2Res` or `Wa2SC`. [Finder File Sharing](https://support.apple.com/en-us/119585) · [Apple Devices for Windows](https://support.apple.com/en-us/120402)

On Android, copy the prepared folder to a location available in Android Files. Open **Game Setup**, select an edition, and choose **Import game folder**. Keep enough space for an app-private copy of the archives in addition to the source folder.

In **Game Setup**, select **Main game** or **Special Contents**, select a language, and use **Check files** before **Play**. To return to Game Setup while playing, open **Options → Mobile → System → Game setup**.

## Translations and Special Contents

| Edition | Language and patch behavior |
| --- | --- |
| Main game (`Wa2Res`) | Japanese and verified Todokanai or MAO TL 2.1.0 English revisions. The two verified English patches share saves. Japanese uses a separate profile. |
| Special Contents (`Wa2SC`) | Uses its own archives. Each English provider has separate story saves and drama playback positions. Save and return to the catalog before switching. |

Open **Translations** in Game Setup or **Options → Mobile → System**. Import the edition’s `en.pak` or a supported patch ZIP through Files. For the verified English main-game patches, **Apply & reload** restores the current passage under the selected translation. A passage may reopen on its first page if its page breaks differ. [Supported patch revisions and save compatibility](docs/TRANSLATION_PROFILES.txt)

Japanese and verified MAO Special Contents editions render digital novels in the story engine. The older Todokanai companion edition includes two local PDFs and seven web entries. Supplementary movie and drama captions depend on the supplied edition and media. [Subtitle setup](SUBTITLE_NOTICE.md)

## Build from source

The project uses Godot 4.5.1 .NET, the .NET 9.0.318 SDK, a UIKit bridge for iOS integration, and a WMV playback extension built with FFmpeg 7.1.5. The iOS build requires an Apple Silicon Mac with Xcode, the iOS SDK, and matching Godot .NET export templates. The build guide covers the pinned native dependencies, Xcode export, IPA packaging, and FFmpeg relinking. [Build and data guide](APPLE_PORT.md)

Android uses the same player, scenes and save formats. Build APKs locally with the Android SDK, JDK 17, and the pinned NDK and Godot templates. The guide covers APK signing, FFmpeg relinking, and emulator verification. [Android build and installation](ANDROID_PORT.md)

Run the platform-independent checks from the repository root. The checks use Python 3.10 or later and do not require game data.

```sh
python3 -m pip install -r tools/requirements.txt
python3 tools/check_local.py --dotnet dotnet
```

## Troubleshooting and updates

- **Missing or invalid files.** On iOS, place the prepared folder directly inside the app’s Documents folder. On Android, use **Import game folder**. Select **Check files** to identify missing archives or an incorrect edition.
- **English patch fails to import.** Check the supported revision and edition. If the ZIP is rejected, select its `en.pak` directly.
- **Save backup and transfer.** On either platform, use **Options → Mobile → System → Save transfers** to export numbered slots as `.wa2save` files. Back up the iOS `saves` folder before changing signing accounts or reinstalling. Portable saves require a matching edition and compatible script revision.
- **Android emulator graphics.** Use the x86_64 build and the emulator’s host graphics setting. The ARM64 Vulkan build is for compatible physical devices. [Emulator setup](ANDROID_PORT.md#emulator-checks)
- **Reporting an issue.** In the repository’s Issues tab, include the app build, device, OS, orientation, game edition, language or patch, and steps to reproduce.

## Credits and licenses

Based on the [Apple port by galhack](https://github.com/galhack/WhiteAlbum2_iOS) and the [Godot port by dorakyuraduang](https://github.com/dorakyuraduang/wa2-godot). Translation and caption credits include the Todokanai, MAO TL, and nxs7 contributors. **WHITE ALBUM 2** is a Leaf / AQUAPLUS title. [License scope](LICENSE) · [Third-party notices](THIRD_PARTY_NOTICES.md) · [Asset policy](ASSET_POLICY.md)

OpenAI Codex was used in the development of this project.
