# Android build and installation

Android uses the same Godot scenes, .NET player, archive reader, translation profiles and save serialization as iOS. The mobile controller reads Android display metrics and routes operating-system actions through the Java bridge in `native/android`.

## Install and import game data

Use the ARM64 APK on a compatible phone or tablet running Android 7.0 (API 24) or later. Use the x86_64 APK in an x86_64 Android Emulator. The package ID is `org.wa2player.english`. Updates require a matching signing certificate and a compatible version code. Export saves you want to keep before replacing a development installation with a differently signed APK.

Build 61 shares reader and display settings between the main game and Special Contents in each language. A valid main-game settings file takes precedence. If the main profile has no settings, the companion's previous settings are used when available. Each edition keeps its own save slots and progression.

The ARM64 preset uses Godot's Mobile renderer and requires a compatible Vulkan graphics driver. The emulator preset uses Godot's Compatibility renderer. Use hardware graphics (`-gpu host`) for the AVD on this Windows setup. SwiftShader failed a required canvas shader, and the API 35 emulator reported a Vulkan presentation error with both SwiftShader and host graphics.

For the API 24 Google APIs x86_64 system image, use `-gpu host -feature GLESDynamicVersion` to expose the host's supported OpenGL ES version. The API 24 launch and foreground test passed with OpenGL ES 3.1 on this setup.

In Game Setup, choose Main game or Special Contents, then choose **Import game folder**. Select the folder prepared by `tools/prepare_game_data.py` or an equivalent local layout. For the main game, select the directory that contains `IC`. Use **Check files** to verify the selected edition and **Translations** to import a supported English patch.

Android Files grants access to the selected folder or document. The importer copies the data into app-private storage so the archive reader can seek reliably, including when the source provider supplies a stream. After import, the app can read the files offline. Allow enough free space for the new private copy in addition to the source and any current installation. An interrupted import stays separate from the playable installation. Retrying clears the staged copy.

Use **Options → Mobile → System → Save transfers** to exchange numbered slots as `.wa2save` files. The player checks the edition, profile and script fingerprint before offering a destination slot. Android stores saves and preferences separately from imported game files. Export saves before uninstalling the app.

## Build on Windows

Use Godot 4.5.1 .NET and matching mono export templates, .NET SDK 9.0.318, JDK 17, Python 3.10 or later, and the Android SDK command-line tools. The Godot template pins Gradle 8.11.1 and Android Gradle Plugin 8.6.1. See [Godot Android export setup](https://docs.godotengine.org/en/4.5/tutorials/export/exporting_for_android.html).

```powershell
sdkmanager --licenses
sdkmanager 'platform-tools' 'platforms;android-35' 'build-tools;35.0.0' 'ndk;28.1.13356709' 'emulator' 'system-images;android-35;google_apis;x86_64'
python -m pip install scons==4.10.1
```

Unpack Godot's mono export archive and pass its `templates` directory to the build tool. For playback, use FFmpeg 7.1.5 and godot-cpp revision `27d9dd23c83871e0619fca5dc2cddfbfd69e926a`. Install `make`, `gcc` and `diffutils` in MSYS2 on Windows.

```bash
bash tools/build_android_ffmpeg.sh /path/to/ffmpeg-7.1.5 /path/to/ndk /path/to/ffmpeg-sdk x86_64
bash tools/build_android_ffmpeg.sh /path/to/ffmpeg-7.1.5 /path/to/ndk /path/to/ffmpeg-sdk arm64-v8a
```

```powershell
python addons/wmv_video/tools/build.py --platform android --arch x86_64 --target debug --android-ndk $ndk --godot-cpp-root $godotCpp --ffmpeg-root "$ffmpegSdk/x86_64"
python addons/wmv_video/tools/build.py --platform android --arch arm64 --target both --android-ndk $ndk --godot-cpp-root $godotCpp --ffmpeg-root "$ffmpegSdk/arm64-v8a"
python tools/build_android.py --emulator --godot $godot --dotnet $dotnetDirectory --java $jdk --sdk $sdk --templates $templates --state $godotState --output build/WA2-Mobile-Emulator.apk
python tools/build_android.py --godot $godot --dotnet $dotnetDirectory --java $jdk --sdk $sdk --templates $templates --state $godotState --output build/WA2-Mobile-Android-Debug.apk
```

`--state` points to an isolated Godot cache. The script installs the Gradle template under the ignored `android/` directory and copies in the tracked Java bridge. If the Godot version changes, move the old `android/build` directory aside before preparing the matching template. Use Godot's .NET console executable on Windows.

### Release builds and updates

Pass `--release` with an existing signing identity and the ARM64 release playback extension. Set `GODOT_ANDROID_KEYSTORE_RELEASE_PATH`, `GODOT_ANDROID_KEYSTORE_RELEASE_USER` and `GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD` in the build environment. Keep credentials and generated packages outside Git. Increase the Android version code with each update. Keep the package identifier, signing certificate and shared iOS marketing version consistent.

```powershell
python tools/build_android.py --release --godot $godot --dotnet $dotnetDirectory --java $jdk --sdk $sdk --templates $templates --state $godotState --output build/WA2-Mobile-Android-Release.apk
```

For a non-debuggable emulator APK, build the x86_64 playback extension with `--target release` and pass both `--emulator` and `--release` to `tools/build_android.py`. Pass `--release` to `tools/android_smoke.py` when verifying that package.

Development and release-mode QA APKs can use the existing development certificate for local update testing. Use the approved release identity for public distribution. APKs with different certificates cannot update each other in place.

FFmpeg is dynamically linked. Supply the corresponding FFmpeg source and the exact build recipe with distributed artifacts, along with the notices in `THIRD_PARTY_NOTICES.md`. Verify APK alignment and native ELF load segments for 16 KB devices. See [Android native page-size requirements](https://developer.android.com/guide/practices/page-sizes).

## Emulator checks

Create and start a dedicated AVD. Keep the fixture archives and generated evidence outside the source tree.

```powershell
avdmanager create avd --name WA2-API35 --package 'system-images;android-35;google_apis;x86_64' --device pixel_6
emulator -avd WA2-API35 -gpu host
adb devices
python tools/android_smoke.py build/WA2-Mobile-Emulator.apk --serial emulator-5554 --output ../android-evidence
```

The smoke test installs the debug APK, waits for a rendered WA2 frame, checks same-process foreground resume, captures both states, and records the app log. Exercise reading, saving and foreground recovery with isolated main-game and Special Contents fixtures. Copy iOS save fixtures before transfer testing. Use `tools/check_local.py` for shared regression checks.

Install `system-images;android-24;google_apis;x86_64` and create a separate Pixel 2 AVD for the minimum API check. Start it with host graphics and `-feature GLESDynamicVersion`, then pass its serial to the same smoke command. Use ADB display overrides on a dedicated AVD for compact and tablet screen sizes. Record the actual dimensions and density with the screenshots.

## Verifying Android updates

Use the shared release revision for Android and iOS. The Android exporter checks the new phone APK against the previous public APK for version and signing-certificate continuity. Reuse the native playback libraries when their source, build inputs and ABI match.

For an update test, install the previous APK on an isolated emulator, create test saves, and update with `adb install -r`. Check imported resources, translations, saves and settings before and after first launch. Exercise the changed screens on both mobile layouts. The x86_64 emulator uses its own matching pair of packages.

For the chapter progress display, the Build 61 APK uses the same numeric table as the iOS release. To reproduce an embedded table in a source build, follow the [shared chapter progress recipe](APPLE_PORT.md#optional-chapter-progress) and place the gzip file at `assets/metadata/chapter-addresses.json.gz` before export. That file is Git-ignored. The APK can also read a compatible `chapter-progress.json` from the imported main-game folder.

### Shared mobile releases

Make shared player changes on branches from `main` and integrate them there once. For a new release, update `tools/mobile_release.json`, run `python tools/mobile_release.py sync`, and commit the manifest and export presets. Both platform hosts build the same committed revision with the same FFmpeg source archive and chapter index. Keep the README downloads on the current public release until its successor is available.

After preparing the native Android libraries, run the common command with the previous public phone APK so the Android exporter checks its signing certificate and version continuity.

```powershell
python tools/mobile_release.py android --revision $revision --godot $godot `
  --dotnet $dotnetDirectory --java $jdk --sdk $sdk --templates $templates --state $godotState `
  --previous-apk $previousApk --ffmpeg-source $ffmpegSource --chapter-index $chapterIndex `
  --output build/mobile/android
```

Bring the two output folders and their receipts together on either host. Assembly checks both packages against the same commit and inputs. It stages the IPA, phone APK, shared source ZIP, FFmpeg source and signature, and checksums. [Apple build command](APPLE_PORT.md#reproduce-the-iphoneipad-package)

```powershell
python tools/mobile_release.py assemble --revision $revision --ios build/mobile/ios `
  --android build/mobile/android --ffmpeg-source $ffmpegSource --ffmpeg-signature $ffmpegSignature `
  --output build/mobile/public
```

Point `$notes` at the release notes. Rehearse publication with the following command. It verifies the staged files against the build receipts and committed source locally. To publish an approved update, run it again without `--dry-run` using an authenticated GitHub CLI. Publication verifies the uploaded files before making the draft public.

```powershell
python tools/mobile_release.py publish --revision $revision --ios build/mobile/ios `
  --android build/mobile/android --assets build/mobile/public --notes $notes --dry-run
```

After publication, run `python tools/release_links.py sync` and `python tools/release_links.py check`. Review and commit the README download changes to `main`.

## Local development dashboard

From PowerShell, run `./tools/start_android_dashboard.ps1` to start the dashboard, or add `-Restart` to restart it. The browser URL is [http://127.0.0.1:8768/](http://127.0.0.1:8768/). The server binds to loopback and makes no build or deployment calls.

To preserve the previous checklist and track an update separately, use `-Workspace <local-output-directory> -Checklist tools/android_update_tasks.txt -Port 8769`. Pass the same directory as `--workspace` when recording activity through the Python command.

Active progress is stored in `Android QA/status.json` alongside the checkout. It survives browser and server restarts. `tools/android_dashboard_tasks.txt` supplies the initial checklist for a new status file. The dashboard polls recognized local logs and artifacts when started with `-Logs`. It retains that log directory for later restarts.

Use `python tools/android_dashboard.py activity --help` and `python tools/android_dashboard.py task --help` for activity and evidence updates. Use the `scope` command when a new acceptance requirement changes the denominator. Record the reason so any decrease appears in the event history. Physical-device checks do not affect local completion.

Use `python tools/android_dashboard.py delegate --help` to record an independent review. Delegated work receives checklist credit after its implementation or acceptance evidence is evaluated.
