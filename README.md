<p align="center"><img src="docs/logo.png" alt="vibeRacingHub logo" width="160"></p>

# vibeRacingHub

Overlays and dashboards for iRacing in one program. It reads iRacing once for both and is built to cost as little FPS as possible.

![The home page of the Hub](docs/hub.png)

| Tab | What you do there |
|---|---|
| **Home** | See what iRacing is doing and turn parts on or off |
| **Overlays** (beta) | Place and set up the widgets of [vibeRacingOverlays](https://github.com/c4seum/vibeRacingOverlays): standings, relative, fuel, track map and more |
| **Dashboards** (beta) | Open the dashboards of [vibeRacingDashboards](https://github.com/c4seum/vibeRacingDashboards) and give each one a screen |

> **Beta.** Overlays and dashboards work, but have not been used in many real races yet.

## Install

Download `vibeRacingHub-Setup-<version>.exe` from the [latest release](https://github.com/c4seum/vibeRacingHub/releases/latest) and start it. It needs no admin rights. There is also a portable zip.

- Windows 10 or 11, 64-bit. Nothing else to install.
- Run iRacing windowed or borderless, so the overlays can be drawn on top of it.
- The app isn't code-signed, so Windows may show "Windows protected your PC". Click *More info* and then *Run anyway*.
- **New versions:** the home page tells you when there is one, with a button to the download page. The Hub looks when it starts and twice a day, never during a race. Nothing is downloaded or installed by itself.

## Good to know

- **While you drive** you can minimize the Hub. Closing it also closes the overlays and dashboards.
- **A part that is off uses nothing.** With everything off, the Hub doesn't read iRacing at all.
- **Already using vibeRacingOverlays?** The Hub uses the same layouts and settings. If the separate app is running, the tile shows *Move to the Hub*.
- **Only want one of the two?** Both are also programs of their own.

Building it yourself: see [docs/ontwikkelen.md](docs/ontwikkelen.md) (Dutch).

vibeRacingHub is an independent hobby project and is not affiliated with iRacing.
