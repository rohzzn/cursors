> [简体中文](CHANGELOG_CN.md) | English

# Changelog

All notable changes to Cursors are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [2.2.0] - 2026-12-29

### Added

- **It comes in a packet.** The first time you open `Cursors.exe`, there's a foil packet of pointers with one key below it: **install**. Click it, and the packet tears open, the stickers fly to their places, and you're in the app. Nothing is written to the disk before that click, and admin rights aren't needed.
- **A place of its own.** Installed, Cursors is in `%LOCALAPPDATA%\Programs\Cursors`, so the file you downloaded can go.
- **In Windows' list of apps.** You can remove it there. The pointer you had before Cursors comes back, the app takes its shortcuts, settings and files with it, and packs you added yourself go to the Recycle Bin.
- **`--portable`** runs it from where the file is, without installing it.

### Changed

- **Opening a newer download** replaces the version that's installed. One that's installed already just opens.
- **`Cursors.exe --uninstall`** asks first now, and removes everything. With `--quiet` it doesn't ask.

2.0 and 2.1 stay where they are when they update with their key.

## [2.1.0] - 2026-12-29

### Changed

- **One file.** Download `Cursors.exe` and open it. All 60 packs are inside, so there's no zip to extract and no `Packs` folder to keep next to it. A pack is only written to the disk when you point at it or use it.
- **Updates are one file too.** The key downloads `Cursors.exe` and puts it in the place of the old one. Coming from 2.0.0, it also clears away the `Packs` folder that isn't needed any more.

### Fixed

- **A second download.** The shortcuts in the Start menu and on the desktop now follow a file that the browser called `Cursors (1).exe`.

## [2.0.0] - 2026-12-28

### Added

- **Try before you pick.** The mouse wears the pointer of the pack it's over, and takes it off again when it moves on.
- **Updates in one click.** Once a day Cursors asks GitHub for a newer version. If there is one, a yellow **update** key appears, and a click downloads, checks and installs it. `updates=0` in `settings.ini` turns the daily look off.

### Changed

- **A new window.** Packs are stickers on a blue sheet instead of cards in a dark list. There are three pages, **built in**, **community** and **mine**, and a search. The window opens with the pack you're using near the front and the most colorful ones next to it.
- **Search looks everywhere.** It goes through the built-in packs, the community sets and your own at once, whichever page is open, and matching names come first.
- **Community sets go on right away.** A set you click is on your mouse in this window while it downloads.
- **Your own packs start with the newest.**

### Removed

- **Sidebar, sort and filters.** The pages and the search take their place.
- **Restore default.** The Windows cursors are the very first pack under **built in**, and `Cursors.exe --restore` still works.

### Fixed

- **Empty pictures.** A pointer whose file has an empty size in it, or an animation that starts with an empty frame, shows its picture now.

## [1.2.0] - 2026-09-15

### Added

- **Every community set.** The Community section lists all 11,548 cursor sets on rw-designer.com that download as one file, up from the top 500: 142 Minecraft sets, 106 Mario, 71 RuneScape, 70 Pokémon and 57 Sonic among them.
- **More from the catalog script.** `tools/update-catalog.ps1` lists every such set unless told otherwise (`-Count` and `-MinRoles` narrow it), and records each set's cursor count, roles, animation and the site's top-rated mark.
- **Sidebar.** Browse All packs, Built-in, Community or My packs, or go straight to a built-in style, with a count beside each.
- **Sort and filters.** Sort community sets by downloads, rating or name. Filter them to full sets, animated sets, top-rated sets or open licenses. The header shows how many sets match.

### Changed

- **No more category chips.** The row of tags above the grid is replaced by the sidebar and the Sort and Filters menus.
- **Built for thousands of cards.** Only cards on screen animate and load previews, and decoded previews are capped while you scroll. Search compares prepared text, so the whole library opens, filters and searches without a pause.
- **A cleaner community list.** Besides sets the site marks as adult content, sets with explicit or hateful words in their names are left out.

## [1.1.0] - 2026-09-15

### Added

- **Search.** Filter the library as you type by pack name, style or author, combined with the category chips. Start typing anywhere in the window, or press <kbd>Ctrl</kbd>+<kbd>F</kbd>.
- **Import from a link.** Add a cursor set straight from a set page, such as one on rw-designer.com, or from a direct `.zip`, `.cur` or `.ani` link. Use **Add pack → From a link…**, press <kbd>Ctrl</kbd>+<kbd>L</kbd>, paste a link, or drag one from your browser onto the window. The set's name, license and source are saved with it and shown when you right-click it.
- **Community section.** The 500 most-downloaded complete cursor sets on rw-designer.com, listed in `packs/catalog.tsv` by the new `tools/update-catalog.ps1`. Previews load as cards scroll into view. Clicking a set downloads it, adds it to your library and applies it. Right-click shows its author, license and download count.
- **Start menu and desktop shortcuts.** The first launch adds both, so Cursors shows up in Windows search, and moves them along if the app folder moves. `Cursors.exe --uninstall` restores the Windows cursors and removes them.

### Changed

- **Better role detection.** Imports understand cursor-site file names such as `Diamond Sword - Normal Select.cur`, where the role comes after the last dash. Sets from rw-designer.com use the role the site tags each cursor with.
- **Credits for added packs.** Packs you add keep their author, license and source link.

## [1.0.0] - 2026-09-14

First public release.

### Added

- **One-click cursor schemes.** Clicking a card applies all 17 Windows cursor roles at once, and the choice persists across restarts with no background process.
- **Built-in library.** 60 openly licensed packs in nine categories: Minimal, macOS, Retro, Pixel & Gaming, Neon, Glass, Cute and Animated, plus the styles built into Windows.
- **Restore default.** One click puts back the Windows Default cursors. `Cursors.exe --restore` does the same without opening the window.
- **Your own packs.** Import `.zip` files, `install.inf` files, or loose `.cur`/`.ani` files, from a file picker or by dragging them onto the window. Roles are detected from the `install.inf` or from file names, and scrambled inf role orders are repaired.
- **Previews.** Large previews of each pack, with animated `.ani` playback and the pack's link, text and busy cursors revealed on hover.
- **Browsing.** Category filters, section headers, keyboard navigation, and a right-click menu with credits, the project page and the pack's folder.
- **Native dark window.** A custom title bar that keeps snap layouts, Aero Snap, resize borders and the DWM shadow, with per-monitor DPI awareness.
- **Reproducible library.** Tooling to rebuild the library from pinned upstream sources and verify it: `tools/fetch-pack-sources.ps1`, `tools/build-packs.ps1` and PackTool.
