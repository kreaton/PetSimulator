# PET Simulator

[![Release](https://img.shields.io/github/v/release/kreaton/PetSimulator)](https://github.com/kreaton/PetSimulator/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows, Mac and Linux](https://img.shields.io/badge/platform-Windows%20%7C%20Mac%20%7C%20Linux-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![Avalonia](https://img.shields.io/badge/UI-Avalonia-lightgrey)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/PetSimulator?style=flat&logo=github&color=yellow)](https://github.com/kreaton/PetSimulator/stargazers)

⭐ If PET Simulator earns a place on your machine, [star it on GitHub](https://github.com/kreaton/PetSimulator) — it's free, made by one developer, and stars are how other people find it. I'd also be grateful if you <a href="https://www.buymeacoffee.com/phejndorf"><img src="https://img.shields.io/badge/buy%20me%20a%20coffee-FFDD00?style=flat&logo=buymeacoffee&logoColor=black" alt="buy me a coffee ☕" align="top"></a> to show your appreciation.

⬇️ **[Download for Windows](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator-win-Setup.exe)** · **Download for Mac: [Apple processor](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator-osx-arm64-Setup.pkg), [Intel](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator-osx-x64-Setup.pkg)** · **[Download for Linux](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator.AppImage)** · [How to install](#install) · [Build it yourself](#build-it-yourself) · [HOWTO guide](HOWTO.md)

⚠️ **The downloads are not code-signed. Read the [security warning](#install) before you install.**

**A Commodore PET with BASIC, for the computer you have now.**

A simulator of a 32K Commodore PET with BASIC 2.0. Type at the `READY.` prompt, edit on the 40 x 25 screen and draw with the PET's graphics characters. Programs are saved as readable text files instead of on cassette tape.

It is a BASIC interpreter written from scratch, not a 6502 emulator. It contains no Commodore ROM, so machine code programs do not run.

![PET Simulator with a small program and the graphics keys](images/screenshot.png)

## Install

> [!CAUTION]
> ## ⚠️ Security warning: installing unsigned programs is a risk
>
> **A program you install can do anything you can do on your computer**: read, change or delete your files, and send them to others. Your system's warnings are there to protect you. Don't make a habit of clicking past them.
>
> **These downloads are not code-signed.** Windows, macOS and Linux can't confirm who made them or that nobody has changed them. The warnings you will see are the same ones you would get for a harmful program.
>
> - **Only download from [this project's releases](https://github.com/kreaton/PetSimulator/releases/latest)**, never from another site, an email or a message.
> - **Check the file.** The release page shows a **sha256** value next to each file. Compare it with your copy: `Get-FileHash <file>` in PowerShell, `shasum -a 256 <file>` on a Mac, `sha256sum <file>` on Linux. If they differ, delete the file.
> - **Never turn off** SmartScreen, Gatekeeper or your antivirus to install this or any other program.
> - **On a work computer**, ask your IT department first.
> - **If you're in doubt, don't install it.** You can read the source code and [build it yourself](#build-it-yourself) instead.

### How the code is checked

The source code on `main` is scanned with [CodeQL](https://codeql.github.com), GitHub's free security scanner, once a week and normally each time it changes. It reads the code without running it, and looks for known kinds of security mistakes, such as unsafe handling of files and input, weak encryption or passwords left in the code. It also scans the GitHub workflows that start the release builds, but not the build scripts they run. You can see [every scan](https://github.com/kreaton/PetSimulator/actions/workflows/codeql.yml) and [its settings](.github/workflows/codeql.yml).

What that tells you about the risk of installing:

- **It lowers the risk of common programming mistakes** that a harmful file could take advantage of.
- **It doesn't prove the program is safe.** CodeQL looks for mistakes, not bad intentions. It isn't an antivirus, and it can miss things.
- **It checks the source code, not the file you download**, and not the code inside the libraries the program uses. It runs alongside the release build, so a release doesn't wait for the result.
- **A green check mark means that the scan finished**, not that it found nothing. GitHub shows the findings only to the project's developers.

So count it as one good sign, not a guarantee. You still have to decide whether you trust this project, and the advice above still applies.

### Windows

**[Download the installer](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator-win-Setup.exe)** and run it. If your PC doesn't have the .NET 10 Desktop Runtime yet, the installer adds it.

Expect these warnings, because the installer isn't signed and not many people have downloaded it yet:

1. **The browser** may hold the download back. In Edge, point at the file in the Downloads panel, click **⋯** and choose **Keep**, then **Show more** and **Keep anyway**.
2. **"Windows protected your PC"** may appear when you start the installer. Click **More info**, then **Run anyway**.

The [illustrated install guide](https://kreaton.github.io/WindowsApps/#install) shows each step, and also covers [other blockers](https://kreaton.github.io/WindowsApps/#blocked) such as Smart App Control, antivirus and work PCs.

### Mac

Download the installer for your Mac. **Apple menu > About This Mac** shows which processor it has:

- **[Apple processor](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator-osx-arm64-Setup.pkg)** (M1 or newer)
- **[Intel processor](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator-osx-x64-Setup.pkg)**

.NET is included. macOS stops the installer the first time, because it isn't signed with an Apple certificate:

1. Open the downloaded file. macOS says it can't verify it. Click **Done**, not Move to Trash.
2. Open **System Settings > Privacy & Security**, scroll down to the message about the file and click **Open Anyway**.
3. Confirm with your password or Touch ID, and follow the installer.

Or remove the mark that macOS puts on downloaded files, in Terminal, and then open the installer (for Intel, write `x64` instead of `arm64`):

```bash
xattr -d com.apple.quarantine ~/Downloads/PetSimulator-osx-arm64-Setup.pkg
```

A Mac managed by a company or school may not allow this. It is tested on GitHub's build machines, not yet on a Mac in daily use. If you try it, please [report how it goes](https://github.com/kreaton/PetSimulator/issues). The [HOWTO](HOWTO.md) covers the keys.

### Linux

**[Download the AppImage](https://github.com/kreaton/PetSimulator/releases/latest/download/PetSimulator.AppImage)**, a single file for 64-bit Intel and AMD PCs that includes .NET. There is nothing to install and no signing warning, but Linux doesn't run a downloaded file until you make it executable with `chmod +x`. In a terminal:

```bash
mkdir -p ~/Applications
mv ~/Downloads/PetSimulator.AppImage ~/Applications/
chmod +x ~/Applications/PetSimulator.AppImage
~/Applications/PetSimulator.AppImage
```

You only need the last line the next time. Without a terminal: right-click the file, open **Properties** and allow it to run as a program.

It has to stay in a folder you can write to, so it can update itself. The tests run on Ubuntu, but without a display. If you try it, please [report how it goes](https://github.com/kreaton/PetSimulator/issues).

### Build it yourself

You don't have to trust the finished downloads. All the source code is here, so you can read it and build the program on your own computer. You need [Git](https://git-scm.com/downloads) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The commands are the same on Windows, Mac and Linux:

```bash
git clone https://github.com/kreaton/PetSimulator.git
cd PetSimulator
dotnet publish PetSimulator -c Release -o app
```

Then start it. On Windows:

```powershell
.\app\PetSimulator.exe
```

On a Mac or Linux:

```bash
./app/PetSimulator
```

The build downloads the libraries listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) from nuget.org. A copy you built doesn't update itself: run `git pull` and the `dotnet publish` line again to get a newer version.

### Updates

**You only need to install it once: the installed app updates itself.** It checks for a newer version each time it starts, downloads it in the background and installs it when you close the app.

## Try it

1. Type `10 PRINT "HELLO"`, Enter, `20 GOTO 10`, Enter, `RUN`, Enter. Press Esc to stop.
2. Choose **File > Samples > snake** and press F5.
3. Type `SAVE"HELLO"`, and look in the `PET Tapes` folder in your Documents: the program is a text file.
4. Press F1 for the guide.

The **[HOWTO guide](HOWTO.md)** explains the keys, every statement and function, graphics, files and error messages.

## What it does

- **Commodore BASIC 2.0**: all statements and functions except machine code, nine digit numbers, the PET's error messages and abbreviations
- **The full-screen editor**, with quote mode, insert mode and lines of 80 characters
- **Text files instead of tape**: `SAVE`, `LOAD` and `VERIFY`, or Open and Save in the menu. Control keys are written as `{CLR}` and `{DOWN}`
- **Data files** with `OPEN`, `PRINT#`, `INPUT#` and `GET#`, also as text
- **Graphics**: characters with Shift or from a panel, and `POKE` and `PEEK` to the screen memory
- **PET speed or full speed**, and a green, white or amber screen
- **Eleven sample programs**: games, a clock, geometry, compound interest, annuities, a loan plan and more

Not included: machine code (`SYS`, `USR`), sound, and the disk commands of BASIC 4.0.

You can start it with a program: `PetSimulator snake.bas`.

## Good to know

- **Help > About** shows the version, build time and commit, and can check for updates and install them right away.
- The only network traffic is the update check against this repository's releases.

## Credits

Made by Per Hejndorf, with Claude (Anthropic).

- [Avalonia](https://avaloniaui.net) (MIT), for the window and drawing
- [Velopack](https://velopack.io) (MIT), for installs and updates

© 2026 Per Hejndorf

---

## For developers

The app is built with Avalonia on .NET 10. Installs and updates use Velopack. [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) describes the design.

| Folder | What's there |
|---|---|
| `PetSimulator/Core/` | The PET itself, with no window code: BASIC, screen editor, characters, text files |
| `PetSimulator/` | The window, the guide viewer, the About box and the updater |
| `PetSimulator.Tests` | xUnit tests, including one that drives the real window without a display |
| `samples/` | The sample programs, installed with the app |
| `tools/make_icon.py` | Draws the icons in `PetSimulator/Assets/` (Python with Pillow) |

### Build and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). You can also open `PetSimulator.slnx` in a Visual Studio version that supports .NET 10.

```powershell
dotnet run --project PetSimulator -- samples/snake.bas
```

```powershell
dotnet test PetSimulator.Tests
```

### Releases

Every push to `main` builds, tests and publishes the next version for Windows, Mac and Linux as one GitHub release (`.github/workflows/release.yml`, which runs `PetSimulator/BuildMac.sh` on Macs and then `PetSimulator/BuildRelease.ps1`, with [Velopack](https://velopack.io)). To push without releasing, add `[skip ci]` to the commit message. To build the Windows and Linux packages locally without publishing, run `PetSimulator\BuildRelease.ps1 -LocalOnly`. It needs the vpk tool at the same version as the Velopack package:

```powershell
dotnet tool install -g vpk --version 1.3.39-g8d2844f
```

The Mac packages can only be built on a Mac: `bash PetSimulator/BuildMac.sh arm64` or `x64`.

The repository must stay public, because the update check reads its releases without logging in.

### Versioning

`BuildRelease.ps1` continues from the latest GitHub release (the first was 1.0.0) and passes the version to the build; local builds are 1.0.0. The .NET SDK adds the git commit, and [`Directory.Build.props`](Directory.Build.props) stamps the build time.

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/PetSimulator/blob/changelog/CHANGELOG.md) for what changed in each release. It is rebuilt from the commit history after every release (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

PET Simulator is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by Commodore, Microsoft, GitHub or any other rights holder. It contains no Commodore or Microsoft code. Product names and logos are trademarks of their respective owners and are used only to identify the computer the simulator is modelled on and the tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library and service the project uses, with version, licence, source and whether it was modified. It also records where the icon, characters and images came from and how they are licensed.
<!-- notices:end -->
