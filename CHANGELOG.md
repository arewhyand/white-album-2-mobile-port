# Changelog

## 0.4.0 build 61

- Added a touch layout editor for the main game and Special Contents. It supports separate portrait and landscape placements, edge resizing for the full-page reader, and a sample scene at the title.
- Added optional haptic feedback for 20 story cues across the three main chapters, including impacts and a ringing phone. Toggle **Story haptics** under **Options → Mobile → Touch**.
- Updated mobile settings in Special Contents, corrected footer spacing and moved the Quick Save percentage clear of the timestamp.
- Removed a brief dialogue-window flash after choosing a response.
- Removed the engine splash from iOS startup. In portrait, the margins fade from black to white and back with the imported Leaf opening. Restoring a reading checkpoint skips the opening.
- Renamed the Modern dock to Compact.

### Android

- Published ARM64 and x86_64 APKs using the same certificate as the earlier Android previews, so Build 60 can update in place. [Android release and checksums](https://github.com/arewhyand/white-album-2-mobile-port/releases/tag/v0.4.0-build.61-android)
- Added ARM64 and x86_64 Android export presets using the shared player and mobile layouts.
- Added Android Files integration for game folders, translation patches, and numbered save transfers.
- Added Android orientation, system Back, battery mode and audio-focus handling, plus local PDF reading for Special Contents.
- Added optional Android vibration for the shared story cues and integrated Android Back with the layout editor's discard prompt.
- Kept legacy companion settings when seeding a new shared profile. A damaged main settings file leaves the companion's own settings available.
- Included the same numeric chapter-progress index as the iOS Build 61 release for compatible game archives.
- Added a Windows-friendly APK build and emulator smoke workflow.

## 0.4.0 build 60

Initial public preview for iPhone and iPad.

- Added build and first-time setup instructions for an offline installation using player-supplied resources.
- Validated resource indexes and bounded compressed assets. Game Setup reports missing and incompatible files.
- Made the first verified English patch available after import. Verified Todokanai and MAO share main-game English saves. Special Contents keeps patch-specific saves.
- Refined the Special Contents catalog and centered the drama art and controls. Added labels for imported PDFs and unavailable in-app web editions. Native PDF reading still needs device acceptance.
- Made save import retryable after an interrupted write while retaining the prior valid copy.
- Preserved the established reading layouts, centered the save navigation, aligned the Options and Mobile footers, and stabilized the Options-to-Mobile transition.
- Kept the preview iOS bundle identity and advanced the build number. Signed physical-device acceptance remains pending.
- Compiled the ARM64 device application with Xcode and validated the unsigned iPhone and iPad IPA.

## Post-release roadmap

- Extend route, gallery, movie-caption and Special Contents coverage.
- Expand physical-device coverage for VoiceOver, interruptions, controllers and sustained reading.
- Review save transfer across additional game revisions when compatible fixtures are available.
