# Changelog

## 0.5.0 Build 63

### Controller support

- Added gamepad support on Android and iOS, with automatic controller detection, selectable button icons, and remappable hotkeys under **Options → Option 4 → Controller Configuration**.
- Navigate settings, saves, the reading dock, and the layout editor with a controller. Settings browse by row, and the backlog supports scrolling and replaying voiced dialogue.
- Added controller shortcuts for Skip and save deletion. Deleting a numbered save or Quick Save still asks for confirmation.
- Added optional controller vibration for story haptics. Supported controllers can play the cue in place of handset vibration while the controller is in use.

### Special Contents and menus

- Enlarged Continue, Options, and Return in the Special Contents catalog. Where the footer fits on one row, Left and Right move between those buttons.
- Digital Novels and Voice Dramas have distinct list focus. The catalog restores your previous highlight when you back out of Options, Load, or a voice drama.
- Aligned settings labels, dotted leaders, footer prompts, and controller focus across portrait and landscape. Scrollbars brighten during scrolling and fade when idle.

### Reading and saves

- Grouped settings under the four numbered Options pages. Added sliders for scene dimming and full-page reader tint, and combined hold gestures under **Hold Action**.
- Added a way back to Options if a customized reading dock is out of reach. Expanded controller support for moving and resizing the HUD.
- Refined the Quick Save and Quick Load previews, with a slower fade above the dock and a thin outline that follows the card’s bevel.

## 0.4.3 build 62

- Import and export Windows `Sys.sav` under **Save transfers**. Import adds gallery unlocks and completed endings to the existing mobile profile.
- Added a gallery and ending reset for the current profile and a separate **Reset all app data** option for all saves, progress, and settings. Both ask for confirmation.

## 0.4.2 build 62

- Save transfers now export `.sav` files that can be imported on Android and iOS. Older backups remain compatible.
- The optional PC converter also names its portable exports `.sav`.

## 0.4.1 build 62

- Import compatible original Windows `.sav` files straight from **Save transfers** on Android and iOS.
- The optional Windows converter can write portable `.wa2save` files for either platform.

## 0.4.0 build 62

### Special Contents

- Refined the portrait and landscape menus with the original artwork, contextual help, music, and sound effects.
- Added switching between verified MAOTL and Todokanai patches. Japanese and the two English editions keep separate Special Contents saves and reading positions.
- Open supported Todokanai Digital Novel PDFs and local text from the catalog when the relevant files are imported.
- Updated Voice Drama with chapter controls, seeking, pause and resume, and restart. The last chapter and position are restored before the player appears, and chapter highlights clear when the press ends. English playback labels and matching imported captions appear in the revised information panel.

### Reading and settings

- Added **Tap anywhere to advance** and **Allow other audio**. The audio option lets music or podcasts from other apps continue alongside WA2.
- Expanded optional story haptics for incoming calls and texts, and added three timed impact cues across the main chapters.
- Fixed extra spaces and unwanted line breaks in the full-page reader, including split sentences in verified English patches.
- **Menu Animations → Off** hides snowfall on the title and Special Contents menus. Story snowfall still plays.

### Saves and menus

- Hold a numbered save or Quick Save in Save or Load to delete it after confirmation. An existing Quick Save can also be overwritten from Save.
- Improved spacing above the Save and Load navigation and kept **Restore Default** in place during scrolling.
- Reserved a row for **Specials** on the base-game title menu so the surrounding controls stay in place when it unlocks.

## 0.4.0 build 61

- Added a touch layout editor for the main game and Special Contents. It supports separate portrait and landscape placements, edge resizing for the full-page reader, and a sample scene at the title.
- Added optional haptic feedback for 20 story cues across the three main chapters, including impacts and a ringing phone. Toggle **Story haptics** under **Options → Mobile → Touch**.
- Updated mobile settings in Special Contents, corrected footer spacing and moved the Quick Save percentage clear of the timestamp.
- Removed a brief dialogue-window flash after choosing a response.
- Removed the engine splash from iOS startup. In portrait, the margins fade from black to white and back with the imported Leaf opening. Restoring a reading checkpoint skips the opening.
- Renamed the Modern dock to Compact.

### Android

- Published the first public Android release for compatible phones and tablets. [Android release and checksums](https://github.com/arewhyand/white-album-2-mobile-port/releases/tag/v0.4.0-build.61)
- Added Android Files integration for game folders, translation patches, and numbered save transfers.
- Added Android orientation, system Back, battery mode and audio-focus handling, plus local PDF reading for Special Contents.
- Added optional Android vibration for the shared story cues and integrated Android Back with the layout editor's discard prompt.
- Kept legacy companion settings when seeding a new shared profile. A damaged main settings file leaves the companion's own settings available.
- Included the same numeric chapter-progress index as the iOS Build 61 release for compatible game archives.

## 0.4.0 build 60

Initial public preview for iOS.

- Added build and first-time setup instructions for an offline installation using player-supplied resources.
- Validated resource indexes and bounded compressed assets. Game Setup reports missing and incompatible files.
- Made the first verified English patch available after import. Verified Todokanai and MAO share main-game English saves. Special Contents keeps patch-specific saves.
- Refined the Special Contents catalog and centered the drama art and controls. Added labels for imported PDFs and unavailable in-app web editions. Native PDF reading still needs device acceptance.
- Made save import retryable after an interrupted write while retaining the prior valid copy.
- Preserved the established reading layouts, centered the save navigation, aligned the Options and Mobile footers, and stabilized the Options-to-Mobile transition.
- Kept the preview iOS bundle identity and advanced the build number. Signed physical-device acceptance remains pending.
- Compiled the ARM64 device application with Xcode and validated the unsigned iOS IPA.

## Post-release roadmap

- Extend route, gallery, movie-caption and Special Contents coverage.
- Expand physical-device coverage for VoiceOver, interruptions, controllers and sustained reading.
- Review save transfer across additional game revisions when compatible fixtures are available.
