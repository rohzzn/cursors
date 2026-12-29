> [English](README.md) | 简体中文

<div align="center">

<img src="docs/logo.png" width="112" alt="Cursors 标志">

# Cursors

**Windows 一键指针包**

单个文件内置 60 套指针样式和 11,548 套社区指针包。指向即可预览，点击即可应用。

[![最新版本](https://img.shields.io/github/v/release/rohzzn/cursors?label=download&color=2b2b2b)](https://github.com/rohzzn/cursors/releases/latest)
![Windows 10 和 11](https://img.shields.io/badge/Windows-10%20%7C%2011-2b2b2b)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-2b2b2b)
![单文件，34 MB](https://img.shields.io/badge/one%20file-34%20MB-2b2b2b)
[![许可证：MIT](https://img.shields.io/badge/license-MIT-2b2b2b)](LICENSE)

<br>

<img src="docs/cursors_cn.gif" alt="Cursors 窗口是一张贴满指针贴纸的蓝色纸，鼠标移到哪个贴纸上就会变成对应的指针，点击即可选中，输入 neon 可搜出更多指针。" width="880">

</div>

## 亮点

- **先试再选。** 把鼠标移到贴纸上，鼠标指针就会变成这套样式；移开即恢复。
- **一键切换整套方案。** 每套指针包都会设置 Windows 定义的全部 17 种指针：正常选择、链接选择、文本选择、忙、后台运行、四种调整大小、移动、不可用、精确选择、帮助、手写、备选选择、定位、人物等。
- **开箱自带 60 套。** 涵盖极简、macOS 风格、复古、像素与游戏、霓虹、玻璃、可爱及动态指针，每套都附有作者和许可信息。
- **11,548 套社区指针包。** [rw-designer.com](https://www.rw-designer.com/cursor-library) 上所有支持单文件下载的指针套都在 **社区** 中：142 套 Minecraft、106 套 Mario、71 套 RuneScape、70 套 Pokémon、57 套 Sonic 以及更多。图片随滚动加载，点击一次即可下载并应用。
- **搜索。** 直接输入即可同时检索全部指针，支持按名称、风格或作者查找。
- **导入自己的指针包。** 把 `.zip`、`install.inf` 或零散的 `.cur`/`.ani` 文件拖到窗口里即可。角色会自动识别，即使 `install.inf` 中列出的顺序乱掉也没问题。
- **通过链接导入。** 粘贴或拖入指针套页面链接（例如 [rw-designer.com](https://www.rw-designer.com/cursor-library) 上的页面），Cursors 会把该套指针连同名称、许可和来源一起下载到本地库。
- **重启后依然生效。** 使用与「鼠标属性」相同的设置保存选择，无需开机启动项，也没有后台进程。
- **只有一个文件。** 所有内容都在 `Cursors.exe` 里：含全部 60 套指针共 34 MB，无需解压。打开不到一秒，静止时不占 CPU。支持 Windows 11 贴靠布局和多显示器 DPI。
- **轻松安装、轻松卸载。** 点击一次即可安装，无需管理员权限。通过 Windows 的应用列表即可卸载，鼠标指针会恢复到之前的样子。
- **一键更新。** 有新版本时，页面旁会出现黄色 **更新** 按钮，点一下就完成更新。
- **注重隐私。** 无需账号，无遥测。仅在加载社区图片、下载你选定的指针包或链接，以及每天一次向 GitHub 询问是否有新版本时联网，后者可[关闭](#更新)。

## 下载

1. 在 [cursors.rohan.run](https://cursors.rohan.run) 点击 **download**，或从[最新版本](https://github.com/rohzzn/cursors/releases/latest)下载 **`Cursors.exe`**。
2. 打开后点击 **安装**。包装袋撕开即完成，不需要管理员权限。

<p align="center"><img src="docs/install_cn.gif" alt="一袋指针贴纸的锡纸包装，下方是写着「安装」的按钮。点击后包装被撕开，贴纸飞到窗口中的对应位置，空包装掉出窗口。" width="720"></p>

此后 Cursors 会出现在开始菜单和桌面上，下载的文件可以删掉。如果不想安装，可以用 `Cursors.exe --portable` 直接运行。

**从旧版本升级？** 2.0 和 2.1 可通过 **更新** 按钮原地升级。也可以直接覆盖安装：你的指针包和设置都会保留，旧文件或文件夹随后可以删除。

**如果出现安全提示：** 应用尚未代码签名，因此每个新版本起初都会被标记为未知。若浏览器提示「不常见下载」，请选择 **保留**；若 Windows 提示「已保护你的电脑」，请选择 **更多信息 → 仍要运行**。每个版本都列出了 `Cursors.exe` 的 SHA-256，可用来校验下载文件。

**系统要求：** Windows 10 或 11，需 .NET Framework 4.8（Windows 10 1903 及更高版本和 Windows 11 已内置）。Cursors 在 Windows 11 上开发和测试。

## 内置指针库

| 分类 | 指针包 |
| --- | --- |
| **Windows** | Windows 自带样式：默认、黑色、反色、标准 |
| **Minimal 极简**（20） | Bibata Modern / Original（Classic、Ice）、XCursor Pro Dark / Light、Phinger Dark / Light、BreezeX Black / Light、Notwaita Black / White、Nordzy、Nordzy White、Android、Modern Inverted、Vimix、Fuchsia、Google Dot Black / White |
| **macOS**（4） | macOS、macOS White、WhiteSur、Capitaine |
| **Retro 复古**（5） | Hackneyed、Hackneyed Dark、Retrosmart Win、Retrosmart Mac、Retrosmart Terminal |
| **Pixel & Gaming 像素与游戏**（5） | Pixel、Adventure、Sci-Fi、Future、XCursor Pro Red |
| **Neon 霓虹**（10） | Neon Cyan、Neon Magenta、Neon Lime、Bibata Amber、Bibata Dodger Blue、Bibata Turquoise、Bibata Pink、Google Dot Blue、Fuchsia Pop、Lyra |
| **Glass 玻璃**（3） | Ghost、Spirit、Tinted Glass |
| **Cute 可爱**（9） | Banana、Banana Blue、Toon、Catppuccin Mocha / Pink / Mauve、Comix White / Black / Slim Blue |
| **Animated 动态**（4） | Rainbow Modern、Rainbow Original、Bee、Zebra |

每套指针收录前都经过检查：

- **解析：** 每个文件都能正确解析和解码。
- **加载：** Windows 自带的 `LoadCursorFromFile` 能成功加载每个文件。
- **热点：** 热点坐标均位于图像范围内。
- **空白图像：** 没有空图像。
- **总览图：** 人工核对了每种角色的拼图。
- **实际应用：** 每套都实际应用中，确认 Windows 加载了全部 17 种指针。

授权不明确的指针（如 Figma、Minecraft 及其他游戏或品牌指针）特意未收录进内置库。热门的玩家自制游戏套可在[社区](#社区指针包)中找到，选中时才从 rw-designer.com 下载。

## 使用 Cursors

| 想做的事 | 操作 |
| --- | --- |
| 预览一套指针 | 把鼠标移上去 |
| 使用一套指针 | 点击它，或用方向键选中后按 <kbd>Enter</kbd> |
| 查找指针包 | 直接输入，或按 <kbd>Ctrl</kbd>+<kbd>F</kbd>。<kbd>Esc</kbd> 清空搜索，<kbd>Enter</kbd> 或 <kbd>↓</kbd> 跳到结果 |
| 切换页面 | 点击 **内置**、**社区** 或 **我的**，或按 <kbd>Ctrl</kbd>+<kbd>Tab</kbd> |
| 获取社区指针包 | 打开 **社区** 并点击一套。下载时就能立即在窗口中试用，完成后保存在 **我的** 中 |
| 恢复 Windows 默认指针 | 点击 **内置** 中的第一套 |
| 添加自己的指针包 | 在 **我的** 中使用 **添加 → 从文件…**，或按 <kbd>Ctrl</kbd>+<kbd>O</kbd>，也可把文件夹和 zip 拖到窗口里 |
| 通过链接添加指针包 | 在 **我的** 中使用 **添加 → 从链接…**，或按 <kbd>Ctrl</kbd>+<kbd>L</kbd>；复制链接后按 <kbd>Ctrl</kbd>+<kbd>V</kbd>，或从浏览器拖入链接 |
| 查看署名、项目页或文件 | 右键点击指针包 |
| 移除自己添加的指针包 | 右键点击并选择 **移除** |
| 重新扫描指针库 | <kbd>F5</kbd> |
| 切换页面界面语言 | 点击顶栏右上角的 **中** / **EN** 按钮，选择 **中文** 或 **English**；安装/卸载页面同样可切换，设置保存在 `settings.ini` 的 `uilang=zh` / `en`，下次启动沿用 |
| 不打开窗口恢复默认设置 | 运行 `Cursors.exe --restore` |

> 指针样式名称保留其原始名称，不随页面语言翻译；界面按钮、菜单和提示会随所选中英文即时切换。

## 社区指针包

**社区** 收录了 [rw-designer.com](https://www.rw-designer.com/cursor-library) 上所有可单文件下载的 11,548 套指针，按下载量从高到低排列。网站标记为成人内容，以及名称中含露骨或仇恨字样的指针套已被排除。

<p align="center"><img src="docs/screenshot-search_cn.png" alt="搜索 neon 会同时找到内置指针包和社区指针包" width="880"><br><sub>一次搜索会同时检索内置指针包、社区指针包和你自己添加的指针包</sub></p>

- **不打包任何指针文件。** 应用只附带清单 [`packs/catalog.tsv`](packs/catalog.tsv)：名称、作者、下载量、许可和链接。
- **图片随滚动加载。** 进入视野时从 rw-designer.com 分批获取，并缓存在 `%LOCALAPPDATA%\Cursors\Catalog`。
- **一次点击即可应用。** 点击一套会下载文件、按网站标注映射到对应角色、加入本地库并应用。之后与其他指针包一样可离线使用。
- **许可由作者提供。** 右键点击查看作者、许可和下载量，或打开其页面。

可通过 `tools\update-catalog.ps1` 刷新清单，详见[从源码构建](#从源码构建)。

## 通过链接导入

在指针网站上看到喜欢的？复制页面链接，在 Cursors 中按 <kbd>Ctrl</kbd>+<kbd>L</kbd>，或把链接从浏览器拖进窗口。

| 链接类型 | Cursors 的处理 |
| --- | --- |
| rw-designer.com 上的指针套页面，如 `https://www.rw-designer.com/cursor-set/…` | 读取一次页面获取名称、许可和下载地址，然后下载整套 |
| rw-designer.com 上的单个指针页面 | 下载该指针 |
| `.zip`、`.cur` 或 `.ani` 文件的直链 | 直接下载该文件 |

只下载你给出的链接，不上传任何内容。下载限制为 50 MB。指针套会复制到 **我的** 下，并根据文件名（如 `Diamond Sword - Normal Select.cur`）识别角色。右键可查看作者、许可和来源页面。

导入的指针包只保存在本机，不会加入本项目。每套的许可由上传者决定，分享或复用文件前请先确认。

## 工作原理

- **应用方式。** Cursors 把方案写入 `HKCU\Control Panel\Cursors`，并调用 `SystemParametersInfo(SPI_SETCURSORS)` 让 Windows 重新加载，与「鼠标属性」使用的机制完全相同。Windows 登录时会再次读取这些值，因此无需常驻进程。
- **指针包。** 内置指针包包含在 exe 中。指向或使用时，该套文件会被写入 `%LOCALAPPDATA%\Cursors`，因此换指针后即使不打开应用也能正常工作。
- **安装。** 下载的程序本身就是安装程序。点击 **安装** 前不会写入任何文件；之后它会把自身复制到 `%LOCALAPPDATA%\Programs\Cursors`，创建快捷方式并写入 Windows 应用列表，然后在同一个窗口中继续作为主程序运行。
- **可撤销。** 在改动任何设置之前，Cursors 会保存你原有的指针方案。如果它不属于内置包，就会出现在 **我的** 中，方便随时换回。

**写入位置：**

| 位置 | 内容 |
| --- | --- |
| `HKCU\Control Panel\Cursors` | 你选择的指针，与「鼠标属性」一致 |
| `%LOCALAPPDATA%\Cursors` | 设置、已安装的指针包、自己添加的指针包和社区图片缓存 |
| `%LOCALAPPDATA%\Programs\Cursors` | 应用本体 |
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Cursors` | Windows 应用列表中的条目 |
| 开始菜单和桌面 | Cursors 快捷方式 |

使用 `--portable` 时只会写入前两个位置，更新也会直接替换当前文件。

## 更新

每天打开时，Cursors 会向 GitHub 询问最新版本。若有新版本，会出现黄色 **更新** 按钮。点击后会下载该版本的 `Cursors.exe`，按 GitHub 公布的 SHA-256 校验，替换旧文件并重新打开。你的指针包和设置保持不变。如果已安装，也可以直接打开自己下载的新版 `Cursors.exe`：此时包装下方的按钮会显示 **更新**。

如果所在目录不可写，按钮会改为打开[发布页面](https://github.com/rohzzn/cursors/releases/latest)。要关闭每日检查，先退出 Cursors，然后在 `%LOCALAPPDATA%\Cursors\settings.ini` 中单独写一行 `updates=0`。

## 卸载

打开 Windows 的 **设置 → 应用 → 安装的应用**（Windows 10 中为 **应用和功能**），找到 Cursors 并选择 **卸载**。

如果当前正在使用它的指针包，鼠标会恢复为之前的指针。应用本体、快捷方式、设置及其生成的文件都会被删除，你自己添加的指针包会移入回收站。运行中的程序无法删除自身，因此最后一个文件会移到临时文件夹，由 Windows 清理。

`Cursors.exe --uninstall --quiet` 可静默执行相同操作。如果从未安装过，运行 `Cursors.exe --uninstall` 后删除文件即可。

## 常见问题

<details>
<summary><b>Cursors 会在后台运行吗？</b></summary>

不会。只有窗口打开时它才运行，关闭后所选指针依然生效。
</details>

<details>
<summary><b>可以不安装直接使用吗？</b></summary>

可以。`Cursors.exe --portable` 直接从文件所在位置运行，不创建快捷方式，也不写入 Windows 应用列表。无论哪种方式，设置和指针包都保存在 `%LOCALAPPDATA%\Cursors`。
</details>

<details>
<summary><b>能用别处下载的指针包吗？</b></summary>

可以。把 `.zip`、`install.inf` 或 `.cur`/`.ani` 文件拖到窗口里，Cursors 会复制到本地库并自动识别各角色。也可以跳过下载，[直接从链接导入](#通过链接导入)。
</details>

<details>
<summary><b>有 Minecraft 指针包吗？</b></summary>

有。**社区** 中有 142 套 Minecraft 指针（从 Minecraft - Diamond Edition 往下），外加 RuneScape、Mario、Zelda、Sonic 和 Undertale 等。由于游戏指针未以允许再分发的许可发布，这些没有内置，点击时才从 rw-designer.com 下载。其他来源的指针套可[通过链接导入](#通过链接导入)。
</details>

<details>
<summary><b>霓虹（Neon）系列指针从哪来？</b></summary>

没有开放许可的霓虹指针套，因此这三套由 Bibata Modern Classic（GPL-3.0）重新着色描边并添加发光效果制作而成。转换脚本包含在本仓库的指针包工具中。
</details>

## 从源码构建

需要 Roslyn C# 编译器，Visual Studio 或免费的 *Build Tools for Visual Studio* 均自带。

```bash
powershell -ExecutionPolicy Bypass -File build.ps1
```

这会生成 `bin\Cursors.exe`，其中已包含 `packs\` 的全部内容。加上 `-Package` 还会把发布所需的两个文件写入 `dist\`：`Cursors.exe`，以及供 2.0.0 版「更新」按钮使用的 zip 包（该版本只认 zip）。用 `--portable` 启动即可在不安装的情况下试用。仓库也提供 `Cursors.csproj` 供 Visual Studio、Rider 或 `dotnet build` 使用，但未经验证；已验证的构建方式是 `build.ps1`。

窗口中的字体是 Satoshi，这种字体允许嵌入应用但不允许放进代码仓库。构建前请按 [`fonts/README.md`](fonts/README.md) 的说明放到 `fonts\` 中，或者不放，应用会改用 Segoe UI（中文界面使用微软雅黑）。

<details>
<summary><b>从上游重新构建指针库</b></summary>

将全部上游源文件下载到一个文件夹。每次下载都会按固定的哈希或提交校验：

```bash
powershell -ExecutionPolicy Bypass -File tools\fetch-pack-sources.ps1 -Destination D:\cursor-sources
```

转换、校验并发布到 `packs\`：

```bash
powershell -ExecutionPolicy Bypass -File tools\build-packs.ps1 -Sources D:\cursor-sources -ApplyTest
```

`-ApplyTest` 会逐套实际应用指针，并在结束后恢复原有设置。全新重建可逐字节复现已发布的指针库。来源见 [`tools/SOURCES.md`](tools/SOURCES.md)，每套的说明见 [`tools/packs.recipe`](tools/packs.recipe)。
</details>

<details>
<summary><b>刷新社区清单</b></summary>

```bash
powershell -ExecutionPolicy Bypass -File tools\update-catalog.ps1
```

这会重写 `packs\catalog.tsv`。脚本只读取 rw-designer 的公开列表和指针套页面（其 `robots.txt` 允许），每秒一个请求，不下载任何指针文件。页面缓存三天，中断后可续跑。完整刷新约读取 11,900 个页面，耗时三个多小时。`-Count` 可只保留下载量最高的若干套，`-MinRoles` 可只保留覆盖指定数量指针角色的套。
</details>

<details>
<summary><b>重新制作包装袋图片</b></summary>

```bash
powershell -ExecutionPolicy Bypass -File tools\packet\make.ps1
```

该脚本用 Blender 打印、放大、逐步撕开并拍摄包装袋，把图片写入 `packet\`。需要 Blender 5.3、带 numpy、scipy 和 Pillow 的 Python，以及相应字体。
</details>

<details>
<summary><b>项目结构</b></summary>

```
src/                    应用本体（C#、WinForms、自绘界面）
  Program.cs             入口、单实例、--portable、--uninstall 与 --restore
  Setup.cs               安装、Windows 应用列表条目及卸载
  MainWindow*.cs         窗口：包装袋、页面、贴纸、搜索、顶部栏、输入、绘制
  Packet.cs              包装袋图片
  Frame.cs, Sticker.cs   背景圆环、贴纸裁剪与掀起
  Theme.cs, Pace.cs      配色与字体、与屏幕同步的动画
  CursorScheme.cs        应用方案与检测当前方案
  PackLibrary.cs         Windows、内置与自建指针包；导入与安装
  Bundle.cs              exe 内的指针包，以及 Windows 需要时释放到磁盘
  PackDetection.cs       install.inf 解析与文件名角色识别
  LinkImport.cs          从页面或文件链接导入指针包
  Catalog.cs             社区清单与图片缓存
  Updates.cs             检查与安装新版本
  Shortcuts.cs           开始菜单和桌面快捷方式
  CursorImage.cs         .cur/.ani 解码器
  Ui.cs                  界面文案（简体中文）
fonts/                  构建前放置窗口字体的位置
packet/                 包装袋图片
packs/                  内置指针库、NOTICE.md 和 LICENSES/，均嵌入 exe
tools/                  指针包配方、源文件获取、库构建、PackTool、标志生成、包装袋生成
docs/                   标志与图片
build.ps1               构建并打包应用
```
</details>

## 参与贡献

欢迎提交 Issue 和 Pull Request。推荐指针包时请附上来源链接并确认其许可允许再分发。想自己添加，请在 `tools/packs.recipe` 中描述，并运行带 `-ApplyTest` 的 `tools\build-packs.ps1`。

## 致谢

内置指针来自各位作者：

- **个人设计师：** Kaiz Khatri（Bibata、macOS、XCursor Pro、BreezeX、Banana、Fuchsia、Google Dot 等）、Philipp Schaffrath（Phinger）、Guillaume Boehm（Nordzy）、Vince Liuice（Vimix、WhiteSur）、Keefer Rourke（Capitaine）、yeyushengfan258（Future、Lyra）、Richard Ferreira（Hackneyed）、Manuel Domínguez López（Retrosmart）、silica-dev（半透明 Bibata）、emvaized（Modern Inverted）、donut2（Notwaita），以及 Jens Luetkens 和 Ben Finney（ComixCursors）
- **项目：** Catppuccin、Android Open Source Project 和 [Kenney](https://kenney.nl)

每套指针的完整署名见 [`packs/NOTICE.md`](packs/NOTICE.md)。窗口字体为 Indian Type Foundry 的 [Satoshi](https://www.fontshare.com/fonts/satoshi)。

## 许可证

Cursors 的源代码和文档按 [MIT License](LICENSE) 发布，© 2026 Rohan。

`packs/` 中的指针包是独立作品，遵循各自许可：GPL-3.0、GPL-2.0、LGPL-3.0、CC BY-SA、Apache-2.0、MIT、X11 和 CC0。详见 [`packs/NOTICE.md`](packs/NOTICE.md) 与 [`packs/LICENSES/`](packs/LICENSES)。exe 内也包含这些文件，并会在 `%LOCALAPPDATA%\Cursors\Bundled` 中释放到指针包旁边。`packet/` 中的图片展示了这些指针包里的指针，采用 GPL-3.0 许可。

发布版应用内附的 Satoshi 遵循 [ITF Free Font License](https://www.fontshare.com/licenses/itf-ffl)，不属于本仓库。

社区指针包同样不属于本仓库。`packs/catalog.tsv` 只列出它们的名称和链接，每套都托管在 rw-designer.com 上，许可以其页面所示为准。
