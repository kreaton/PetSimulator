# Third-party notices

**PET Simulator** is © 2026 Per Hejndorf and is licensed under the [MIT License](LICENSE), except where stated below. This file lists the third-party components and assets it uses, each under its own licence. Licence texts and copyright notices are kept by the upstream projects at the *Source* links; where a licence requires its notice to travel with binaries, the upstream package already carries it.

_Last reviewed: 2026-12-28. Versions are the ones resolved in this repository at that date; Dependabot keeps them current, so check the project files for the exact version of a given release._

## Libraries included in the application

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent and the Avalonia packages they bring in | 12.2.2 | MIT | [NuGet](https://www.nuget.org/packages/Avalonia/12.2.2) · [source](https://github.com/AvaloniaUI/Avalonia) | No |
| SkiaSharp and HarfBuzzSharp, through Avalonia (they include Skia and HarfBuzz) | as resolved | MIT (Skia: BSD-3-Clause, HarfBuzz: MIT) | [source](https://github.com/mono/SkiaSharp) | No |
| ANGLE, through Avalonia | as resolved | BSD-3-Clause | [source](https://github.com/AvaloniaUI/angle) | No |
| Velopack | 1.3.39-g8d2844f | MIT | [NuGet](https://www.nuget.org/packages/Velopack/1.3.39-g8d2844f) · [source](https://github.com/velopack/velopack) | No |

## Assets

| Asset | Licence | Notes |
|---|---|---|
| Character shapes (`PetSimulator/Core/PetFont.cs`) | MIT, as this repository | Made for this program in the style of the PET; not copied from the Commodore character ROM |
| App icon (`PetSimulator/Assets/app.*`, `app-256.png`, `tools/app-512.png`) | MIT, as this repository | Drawn by `tools/make_icon.py` |
| `PetSimulator/Assets/bmc-button.png` | Buy Me a Coffee brand asset, used as they provide it for creators' links; not covered by this project's MIT License | Buy Me a Coffee's official yellow button, resized to 256 × 72 px; links to the author's own page |
| Sample programs (`samples/`) | MIT, as this repository | Written for this app |
| Screenshots (`images/`) | MIT, as this repository | Taken of the app itself |

No Commodore or Microsoft ROM or program code is included.

## Runtime requirements, not included

| Component | Licence | Source |
|---|---|---|
| .NET 10 Desktop Runtime | MIT | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0); the Windows installer adds it when missing. The Linux AppImage and the Mac app include the .NET runtime (MIT) |

## Development tools, not included

| Tool | Licence | Used for |
|---|---|---|
| xUnit, Microsoft.NET.Test.Sdk, Avalonia.Headless | Apache-2.0 / MIT | The test project |
| Pillow | MIT-CMU (HPND) | `tools/make_icon.py` |
| vpk (Velopack CLI) | MIT | Packing releases |
