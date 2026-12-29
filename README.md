> [简体中文](README_CN.md) | English

<div align="center">

<img src="docs/logo.png" width="112" alt="Cursors logo">

# Cursors

**One-click cursor packs for Windows**

One file with 60 built-in cursor styles and 11,548 community cursor sets. Point at one to try it, and click it to keep it.

[![Latest release](https://img.shields.io/github/v/release/rohzzn/cursors?label=download&color=2b2b2b)](https://github.com/rohzzn/cursors/releases/latest)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-2b2b2b)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-2b2b2b)
![One file, 34 MB](https://img.shields.io/badge/one%20file-34%20MB-2b2b2b)
[![License: MIT](https://img.shields.io/badge/license-MIT-2b2b2b)](LICENSE)

<br>

<img src="docs/cursors.gif" alt="The Cursors window, a blue sheet full of pointer stickers. The mouse wears each pointer it goes over, a click takes the sticker off the sheet, and typing neon finds more of them." width="880">

</div>

## Highlights

- **Try before you pick.** Point at a sticker and your mouse wears that pointer. Move on and it's gone again.
- **One click, the whole scheme.** Every pack sets all 17 cursor types Windows defines: normal, link, text, busy, working, the four resizes, move, unavailable, precision, help, handwriting, alternate, location and person.
- **60 packs out of the box.** Minimal, macOS-style, retro, pixel and gaming, neon, glass, cute and animated styles, each with credits and a license.
- **11,548 community sets.** Every cursor set on [rw-designer.com](https://www.rw-designer.com/cursor-library) that downloads as one file is under **community**: 142 Minecraft sets, 106 Mario, 71 RuneScape, 70 Pokémon, 57 Sonic and thousands more. Pictures load as you scroll, and one click downloads and applies a set.
- **Search.** Start typing to look through all of them at once, by name, style or author.
- **Your own packs.** Drop a `.zip`, an `install.inf` or loose `.cur`/`.ani` files onto the window. Roles are detected automatically, including from `install.inf` files that list them out of order.
- **Import from a link.** Paste or drag in a link to a cursor set page, such as one on [rw-designer.com](https://www.rw-designer.com/cursor-library), and Cursors downloads that set into your library with its name, license and source.
- **Stays applied.** Your choice survives restarts using the same settings as Mouse Properties. No startup entry, no background process.
- **One file.** Everything is inside `Cursors.exe`: 34 MB with all 60 packs, and nothing to unpack. It opens in well under a second and uses no CPU while nothing moves. It has Windows 11 snap layouts and handles per-monitor DPI.
- **Easy in, easy out.** One click installs it, without admin rights. Windows' own list of apps removes it again, and your mouse gets back the pointer it had before.
- **Updates in one click.** When there's a newer version, a yellow **update** key appears next to the pages. Click it and you have it.
- **Private.** No account and no telemetry. Cursors only goes online to load community pictures, to download a set or link you pick, and once a day to ask GitHub if there's a newer version, which [you can turn off](#updates).

## Download

1. Press **download** on [cursors.rohan.run](https://cursors.rohan.run), or take **`Cursors.exe`** from the [latest release](https://github.com/rohzzn/cursors/releases/latest).
2. Open it and click **install**. The packet tears open, and that's it. Admin rights aren't needed.

<p align="center"><img src="docs/install.gif" alt="A foil packet of pointer stickers with a key below it that says install. A click tears it open, the stickers fly to their places in the window, and the empty packet drops out of it." width="720"></p>

Cursors is in the Start menu and on the desktop from then on, and the file you downloaded can go. If you'd rather not install it, start it with `Cursors.exe --portable`.

**Coming from an older version?** 2.0 and 2.1 get this one with their **update** key and stay where they are. You can also install it over any of them: your packs and settings stay, and the old file or folder can be deleted.

**If you see a warning:** the app isn't code-signed yet, so every new version starts out unknown. If your browser says that it isn't commonly downloaded, choose **Keep**. If Windows says that it protected your PC, choose **More info → Run anyway**. Each release lists the SHA-256 of `Cursors.exe` so you can check your download.

**Requirements:** Windows 10 or 11 with .NET Framework 4.8, which is built into Windows 10 (version 1903 and later) and Windows 11. Cursors was developed and tested on Windows 11.

## The library

| Category | Packs |
| --- | --- |
| **Windows** | The styles built into Windows: Default, Black, Inverted, Standard |
| **Minimal** (20) | Bibata Modern and Original (Classic, Ice), XCursor Pro Dark and Light, Phinger Dark and Light, BreezeX Black and Light, Notwaita Black and White, Nordzy, Nordzy White, Android, Modern Inverted, Vimix, Fuchsia, Google Dot Black and White |
| **macOS** (4) | macOS, macOS White, WhiteSur, Capitaine |
| **Retro** (5) | Hackneyed, Hackneyed Dark, Retrosmart Win, Retrosmart Mac, Retrosmart Terminal |
| **Pixel & Gaming** (5) | Pixel, Adventure, Sci-Fi, Future, XCursor Pro Red |
| **Neon** (10) | Neon Cyan, Neon Magenta, Neon Lime, Bibata Amber, Bibata Dodger Blue, Bibata Turquoise, Bibata Pink, Google Dot Blue, Fuchsia Pop, Lyra |
| **Glass** (3) | Ghost, Spirit, Tinted Glass |
| **Cute** (9) | Banana, Banana Blue, Toon, Catppuccin Mocha, Pink and Mauve, Comix White, Black and Slim Blue |
| **Animated** (4) | Rainbow Modern, Rainbow Original, Bee, Zebra |

Every pack was checked before it was included:

- **Parsing:** every file is parsed and decoded.
- **Loading:** Windows' own `LoadCursorFromFile` loads each file.
- **Hotspots:** each hotspot lies inside its image.
- **Blank images:** no image is empty.
- **Contact sheets:** a sheet of every role was reviewed by eye.
- **Real apply:** each pack was applied for real, confirming Windows loaded all 17 cursors.

Packs with unclear licensing, such as Figma, Minecraft and other game or brand cursors, were left out of the bundled library on purpose. Popular fan-made game sets are under [community](#community-sets) instead, downloaded from rw-designer.com when you pick one.

## Using Cursors

| To… | Do this |
| --- | --- |
| Try a pack | Point at it |
| Use a pack | Click it, or go to it with the arrow keys and press <kbd>Enter</kbd> |
| Find a pack | Start typing, or press <kbd>Ctrl</kbd>+<kbd>F</kbd>. <kbd>Esc</kbd> clears the search, and <kbd>Enter</kbd> or <kbd>↓</kbd> jumps to the results |
| Change the page | Click **built in**, **community** or **mine**, or press <kbd>Ctrl</kbd>+<kbd>Tab</kbd> |
| Get a community set | Open **community** and click one. It goes on your mouse while it downloads, and stays under **mine** |
| Go back to the Windows cursors | Click the very first one under **built in** |
| Add your own packs | Use **add → from files…** under **mine** or <kbd>Ctrl</kbd>+<kbd>O</kbd>, or drag folders and zips onto the window |
| Add a pack from a link | Use **add → from a link…** under **mine** or <kbd>Ctrl</kbd>+<kbd>L</kbd>, press <kbd>Ctrl</kbd>+<kbd>V</kbd> with a link copied, or drag a link from your browser onto the window |
| See credits, the project page or files | Right-click a pack |
| Remove a pack you added | Right-click it and choose **remove** |
| Rescan the library | <kbd>F5</kbd> |
| Switch the page language | Click the **中** / **EN** button at the top right, then choose **中文** or **English**; the install / remove page has the same button. Saved as `uilang=zh` / `en` in `settings.ini` and kept on next launch |
| Restore defaults without the window | Run `Cursors.exe --restore` |

## Community sets

**community** has the 11,548 cursor sets on [rw-designer.com](https://www.rw-designer.com/cursor-library) that download as one file, most downloaded first. Sets the site marks as adult content, and sets with explicit or hateful words in their names, are left out.

<p align="center"><img src="docs/screenshot-search.png" alt="Searching for neon finds built-in packs and community sets together" width="880"><br><sub>A search looks through the built-in packs, the community sets and your own at once</sub></p>

- **Nothing is bundled.** The app ships only the list, [`packs/catalog.tsv`](packs/catalog.tsv): names, authors, download counts, licenses and links.
- **Pictures load as you scroll.** Each one comes from rw-designer.com when it scrolls into view, a few at a time, and is cached in `%LOCALAPPDATA%\Cursors\Catalog`.
- **One click to apply.** Clicking a set downloads it, maps each file to the role the site tags it with, adds it to your library and applies it. Afterwards it works offline like any other pack.
- **Licenses come from the authors.** Right-click a set to see its author, license and download count, or to open its page.

The list is refreshed with `tools\update-catalog.ps1`; see [Building from source](#building-from-source).

## Importing from a link

Found a set you like on a cursor site? Copy the link to its page and press <kbd>Ctrl</kbd>+<kbd>L</kbd> in Cursors, or drag the link from your browser onto the window.

| Link | What Cursors does |
| --- | --- |
| A set page on rw-designer.com, like `https://www.rw-designer.com/cursor-set/…` | Reads the page once for the set's name, license and download, then downloads the set |
| A single cursor page on rw-designer.com | Downloads that one cursor |
| A direct link to a `.zip`, `.cur` or `.ani` file | Downloads the file |

Only the link you give it is downloaded, and nothing is uploaded. Downloads are limited to 50 MB. The set is copied into your library under **mine**, and roles are detected from its file names such as `Diamond Sword - Normal Select.cur`. Right-click it to see the author, license and source page.

Imported sets stay on your PC and are never added to this project. Each set's license is chosen by the person who uploaded it, so check it before you share or reuse the files.

## How it works

- **Applying.** Cursors writes the scheme to `HKCU\Control Panel\Cursors` and asks Windows to reload it with `SystemParametersInfo(SPI_SETCURSORS)`, the same mechanism Mouse Properties uses. Windows reads those values again at sign-in, so nothing needs to keep running.
- **Packs.** The built-in packs are inside the exe. The files of one are put into `%LOCALAPPDATA%\Cursors` when you point at it or use it, so your cursor doesn't need the app to be there.
- **Installing.** The program you download is also the installer. Nothing is written until you click **install**. Then it copies itself to `%LOCALAPPDATA%\Programs\Cursors`, adds its shortcuts and an entry in Windows' list of apps, and goes on as the app in the same window.
- **Undo.** Before it changes anything, Cursors saves your existing cursor setup. If that setup isn't one of the packs, it appears under **mine** so you can get it back.

**Where it writes:**

| Place | What's there |
| --- | --- |
| `HKCU\Control Panel\Cursors` | The cursors you pick, as with Mouse Properties |
| `%LOCALAPPDATA%\Cursors` | Settings, installed packs, packs you add and cached community pictures |
| `%LOCALAPPDATA%\Programs\Cursors` | The app |
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Cursors` | Its entry in Windows' list of apps |
| Start menu and desktop | A Cursors shortcut |

With `--portable` it's only the first two, and an update replaces the file where it is.

## Updates

Once a day, when you open it, Cursors asks GitHub for the newest release. If there is one, the yellow **update** key appears. A click downloads that release's `Cursors.exe`, checks it against the SHA-256 GitHub lists for it, puts it in the place of the old one and opens it. Your packs and settings stay as they are. If it's installed, you can also open a newer `Cursors.exe` that you've downloaded yourself: the key under the packet then says **update**.

If the folder can't be written to, the key opens the [releases page](https://github.com/rohzzn/cursors/releases/latest) instead. To turn the daily look off, close Cursors and put `updates=0` on a line of its own in `%LOCALAPPDATA%\Cursors\settings.ini`.

## Uninstall

Open Windows' **Settings → Apps → Installed apps** (**Apps & features** in Windows 10), find Cursors and choose **Uninstall**.

If one of its packs is on your mouse, the pointer you had before comes back. The app, its shortcuts, its settings and the files it made are deleted. Packs you added yourself go to the Recycle Bin. A program can't delete itself while it's running, so the last file moves to your temporary folder, for Windows to clear.

`Cursors.exe --uninstall --quiet` does the same without asking. If you've never installed it, run `Cursors.exe --uninstall` and delete the file.

## FAQ

<details>
<summary><b>Does Cursors run in the background?</b></summary>

No. It only runs while its window is open. The cursor you pick stays applied after you close it.
</details>

<details>
<summary><b>Can I use it without installing it?</b></summary>

Yes. `Cursors.exe --portable` runs it from where the file is, without shortcuts and without an entry in Windows' list of apps. Settings and packs are in `%LOCALAPPDATA%\Cursors` either way.
</details>

<details>
<summary><b>Can I use cursor packs I downloaded elsewhere?</b></summary>

Yes. Drag the `.zip`, the `install.inf` or the `.cur`/`.ani` files onto the window. Cursors copies them into its library and works out which cursor is which. You can also skip the download and [import straight from a link](#importing-from-a-link).
</details>

<details>
<summary><b>Is there a Minecraft pack?</b></summary>

Yes. **community** has 142 Minecraft sets, from Minecraft - Diamond Edition down, plus RuneScape, Mario, Zelda, Sonic and Undertale sets. They aren't bundled, because game cursors aren't published under licenses that allow redistribution, so each one downloads from rw-designer.com when you click it. For a set from anywhere else, [import it from a link](#importing-from-a-link).
</details>

<details>
<summary><b>Where do the Neon packs come from?</b></summary>

No openly licensed neon set exists, so these three are made from Bibata Modern Classic (GPL-3.0) by recoloring the outline and adding a glow. The conversion is part of this repository's pack tooling.
</details>

## Building from source

This needs the Roslyn C# compiler, which comes with Visual Studio or the free *Build Tools for Visual Studio*.

```bash
powershell -ExecutionPolicy Bypass -File build.ps1
```

This produces `bin\Cursors.exe` with everything in `packs\` inside it. Add `-Package` to also write the two files of a release to `dist\`: `Cursors.exe`, and the same in a zip for the update key of version 2.0.0, which only knows zips. Start it with `--portable` to try it without installing it. `Cursors.csproj` is included for Visual Studio, Rider or `dotnet build`, but it is untested; `build.ps1` is the verified build.

The letters in the window are Satoshi, a font that may go into an app but not into a repository. Put it in `fonts\` before you build, as [`fonts/README.md`](fonts/README.md) says, or leave it out and the app uses Segoe UI.

<details>
<summary><b>Rebuilding the cursor library from upstream</b></summary>

Download every upstream source into a folder. Each download is checked against a pinned hash or commit:

```bash
powershell -ExecutionPolicy Bypass -File tools\fetch-pack-sources.ps1 -Destination D:\cursor-sources
```

Convert, verify and publish the library to `packs\`:

```bash
powershell -ExecutionPolicy Bypass -File tools\build-packs.ps1 -Sources D:\cursor-sources -ApplyTest
```

`-ApplyTest` applies every pack for real and restores your cursors afterwards. A fresh rebuild reproduces the published library byte for byte. The sources are listed in [`tools/SOURCES.md`](tools/SOURCES.md), and every pack is described in [`tools/packs.recipe`](tools/packs.recipe).
</details>

<details>
<summary><b>Refreshing the community list</b></summary>

```bash
powershell -ExecutionPolicy Bypass -File tools\update-catalog.ps1
```

This rewrites `packs\catalog.tsv`. The script reads only rw-designer's public listing and set pages, which its `robots.txt` allows, at one request per second. It downloads no cursor files. Pages are cached for three days, so a stopped run resumes. A full refresh reads about 11,900 pages, a little over three hours. `-Count` limits the list to the most-downloaded sets, and `-MinRoles` to sets covering that many cursor roles.
</details>

<details>
<summary><b>Making the packet again</b></summary>

```bash
powershell -ExecutionPolicy Bypass -File tools\packet\make.ps1
```

This prints the packet, blows it up, tears it open step by step and photographs it all with Blender, and writes the pictures to `packet\`. It needs Blender 5.3, Python with numpy, scipy and Pillow, and the font.
</details>

<details>
<summary><b>Project layout</b></summary>

```
src/                    the app (C#, WinForms, custom-drawn)
  Program.cs              entry point, single instance, --portable, --uninstall and --restore
  Setup.cs                installing, the entry in Windows' list of apps, and removing
  MainWindow*.cs          the window: packet, pages, stickers, search, title strip, input, drawing
  Packet.cs               the pictures of the packet
  Frame.cs, Sticker.cs    the rings in the background, and cutting and peeling the stickers
  Theme.cs, Pace.cs       colors and letters, and moving in step with the screen
  CursorScheme.cs         applying schemes and detecting the active one
  PackLibrary.cs          Windows, bundled and added packs; import and install
  Bundle.cs               the packs inside the exe, and getting them onto the disk when Windows needs them
  PackDetection.cs        install.inf parsing and file-name role detection
  LinkImport.cs           importing a pack from a set page or file link
  Catalog.cs              the community list and its cached pictures
  Updates.cs              finding and installing a newer version
  Shortcuts.cs            Start menu and desktop shortcuts
  CursorImage.cs          .cur/.ani decoder
fonts/                  where the window's font goes before a build
packet/                 the pictures of the packet it comes in
packs/                  the bundled library, NOTICE.md and LICENSES/, all of which go into the exe
tools/                  pack recipe, source fetcher, library builder, PackTool, logo generator, packet maker
docs/                   logo and pictures
build.ps1               builds and packages the app
```
</details>

## Contributing

Issues and pull requests are welcome. To suggest a cursor pack, link its source and confirm its license allows redistribution. To add one yourself, describe it in `tools/packs.recipe` and run `tools\build-packs.ps1` with `-ApplyTest`.

## Credits

The bundled cursors are the work of their authors:

- **Individual designers:** Kaiz Khatri (Bibata, macOS, XCursor Pro, BreezeX, Banana, Fuchsia, Google Dot and more), Philipp Schaffrath (Phinger), Guillaume Boehm (Nordzy), Vince Liuice (Vimix, WhiteSur), Keefer Rourke (Capitaine), yeyushengfan258 (Future, Lyra), Richard Ferreira (Hackneyed), Manuel Domínguez López (Retrosmart), silica-dev (translucent Bibata), emvaized (Modern Inverted), donut2 (Notwaita), and Jens Luetkens and Ben Finney (ComixCursors)
- **Projects:** Catppuccin, the Android Open Source Project, and [Kenney](https://kenney.nl)

Full attribution for each pack is in [`packs/NOTICE.md`](packs/NOTICE.md). The letters in the window are [Satoshi](https://www.fontshare.com/fonts/satoshi) by Indian Type Foundry.

## License

The source code and documentation for Cursors are released under the [MIT License](LICENSE), © 2026 Rohan.

The cursor packs in `packs/` are separate works, distributed under their own licenses: GPL-3.0, GPL-2.0, LGPL-3.0, CC BY-SA, Apache-2.0, MIT, X11 and CC0. See [`packs/NOTICE.md`](packs/NOTICE.md) and [`packs/LICENSES/`](packs/LICENSES). The exe has them inside too, and puts them next to the packs in `%LOCALAPPDATA%\Cursors\Bundled`. The pictures in `packet/` show pointers from these packs, and are under the GPL-3.0.

Satoshi is inside the released app under the [ITF Free Font License](https://www.fontshare.com/licenses/itf-ffl) and isn't part of this repository.

Community sets aren't part of this repository either. `packs/catalog.tsv` only lists their names and links. Each set is hosted on rw-designer.com and licensed by its author, as shown on its page.
