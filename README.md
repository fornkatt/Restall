# Restall

---
## Table of Contents
* [What is Restall?](#what-is-restall)
* [How to use Restall](#how-to-use-restall)
* [Supported launchers](#supported-launchers)
* [Building the Project](#building-the-project)
    * [Prerequisites](#prerequisites)
    * [Cloning the Repository](#cloning-the-repository)
* [Upcoming Features](#upcoming-features)
* [Technical Aspects](#technical-aspects)
* [Acknowledgements](#acknowledgements)

---

## What is Restall?
**Restall** is a desktop application for Windows and Linux for managing [ReShade](https://reshade.me/) and [RenoDX](https://github.com/clshortfuse/renodx/) modifications.

> Think of it as a mod-manager for those two with the "Plug'n'Play" mentality, no more manual file hunting across game directories.

It automates the detection of game installations across multiple launchers and simplifies the mod management, **_Install, Update and Delete_**, of post-processing and HDR enhancement tools.

---

## How to use Restall

> [!NOTE]
> RenoDX is a ReShade add-on, so it only works when ReShade with full add-on support is loaded into
> the game. Restall installs that version for you. If you load ReShade any other way
> (through an ASI loader or similar, or through the Vulkan layer),
> Restall can't see it at this time, but you can still install RenoDX.

### The general workflows looks like:
* Launch Restall - it will automatically detect your installed game launchers
    * Select a game from the detected game list
        * Choose a mod Select a desired version from the list
            * Install, Update or Delete the mod directly from the application

* Below is a quick demo of the full workflow:

<img src=".github/assets/howtodemonewui.gif" width="800" alt="Restall Demo"/>

### Screenshots

* Restall features a dynamic theme system and offers full support for Dark- and Light mode.

| Dark Mode | Light Mode |
| :---: | :---: |
| <img src=".github/assets/restall-new-ui-dark.png" width="500" alt="Darkmode"> | <img src=".github/assets/restall-new-ui-light.png" width="500" alt="Lightmode"> |

---

## Supported Launchers

| <img src=".github/assets/windows-logo.svg" width="22" valign="middle"/>&nbsp;&nbsp;Windows | <img src=".github/assets/linux-logo.svg" width="22" valign="middle"/>&nbsp;&nbsp;Linux |
| :--- | :--- |
|  Steam |  Steam |
|  Epic Games Launcher | Epic Games (via [Heroic](https://heroicgameslauncher.com/)) |
|  GOG |  GOG (via [Heroic](https://heroicgameslauncher.com/)) |
|  Ubisoft Connect | |
|  EA App | |
|  Xbox Game Pass | |
---
## Building the Project

### Prerequisites
* [Docker Desktop](https://www.docker.com/get-started/) for Windows 10/11
* the `docker` package for Linux.

### Cloning the Repository
* ```git clone https://github.com/fornkatt/Restall.git```
* ```cd Restall```

| <img src=".github/assets/windows-logo.svg" width="22" valign="middle"/>&nbsp;&nbsp;Windows | <img src=".github/assets/linux-logo.svg" width="22" valign="middle"/>&nbsp;&nbsp;Linux |
| :--- | :--- |
| • Download and install the latest version of Docker and run it | • Install the **docker package** for your distribution <br> &nbsp;&nbsp;&nbsp;&nbsp;• _Install the `docker-buildx` plugin if it is not included in your distribution package_ <br> • Open up the terminal and run ```systemctl start docker``` <br> • Run ```usermod -aG docker $USER``` to add your user to the docker group <br> • Run ```newgrp docker``` to apply changes or relog |
| • Double-click ```build-windows_win.bat``` to build Windows binaries <br> • _Alternatively, use `build-linux_win.bat` for Linux binaries_ | • Navigate to the repo and run ```./build-linux_linux.sh``` to build Linux Binaries <br> • _Alternatively, run ```./build-windows_linux.sh``` to build Windows Binaries_  |
| • The final build will be in `dist\windows` or `dist\linux`. | • The final build will be in `dist/linux` or `dist/windows`. | <br>
| • The cache and logs will be in `%LOCALAPPDATA%\Restall` and your settings in `%APPDATA%\Restall`. | • The cache will be in `~/.cache/Restall` and logs in `~/.local/state/Restall` and your settings in `~/.config/Restall`. |

---

## Upcoming Features

> This section will be updated as new features are planned and confirmed.
* Nightly (actions) branch support for ReShade.
* Vulkan ReShade support.
* Ability to install basic HDR shaders.
* [LUMA](https://github.com/Filoppi/Luma-Framework/wiki) mod support.
* [ReLimiter](https://github.com/RankFTW/ReLimiter) support.
* Remember choices in app like branch, overrides etc per game.
* Game name matching override support.
* Install/Exec folder override.
* Add ability to symlink ReShade from a centralized folder and include/remove individual games from symlinking.
* In-app editor for reshade.ini
* Settings for preferred nit, paperwhite and ui brightness values for RenoDX and disable tutorial by default in reshade.ini on install.
* Package Windows installer and Flatpak package for Linux.
* Generate .desktop file for Linux users after building.
* Faugus support.
* Implement manifest.
* ~~Architecture override on game card.~~
* ~~Add separation logic for game collections.~~
* ~~Add support for adding custom games.~~
* ~~Direct branch support for RenoDX (fetched from dev GH instead of RenoDX GH.).~~

---

## Technical Aspects
### Core Frameworks & Language
<p>
<img src=".github/assets/csharp-logo.svg/" width="32" height="32" alt="CSharp">
<img src=".github/assets/avalonia-logo.svg/" width="32" height="32" alt="Avalonia">
</p>

Restall is built with **C#** and **.NET 10** and we are using **Avalonia UI** for rendering.

---

### Libraries & Tools
| Library/Tool | Purpose |
| :--- | :--- |
| CommunityToolkit.Mvvm | MVVM pattern & source generators |
| PeNet | PE file parsing for mod compatibility checks |
| HtmlAgilityPack | Reading the ReShade and RenoDX release pages |
| Docker | Cross-platform build environment |

---

## Acknowledgements

* [RankFTW/rhi-repo](https://github.com/RankFTW/rhi-repo) where the app gets RenoDX mod information from,
maintained by [RankFTW](https://github.com/RankFTW) and Scrungus. Thank you for letting Restall use it!
* [RenoDX](https://github.com/clshortfuse/renodx) by [clshortfuse](https://github.com/clshortfuse).
  * [UE Extended](https://github.com/marat569/renodx), the generic Unreal Engine mod by
  [Marat](https://github.com/marat569).
  * [The Unity generic mod](https://github.com/notvoosh/renodx-unity) by [Voosh](https://github.com/notvoosh).
* [ReShade](https://github.com/crosire/reshade) by [crosire](https://github.com/crosire).
* [Phosphor Icons](https://github.com/phosphor-icons) used for icons in the UI, licensed under the MIT license.
See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
