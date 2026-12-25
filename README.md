<p align="center">
  <img src="docs/screenshots/countdown.png" alt="onni on a taskbar: read chapter 4, 25m left">
</p>

<p align="center">
  <a href="https://github.com/AakashMutum/onni/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/AakashMutum/onni/ci.yml?branch=main&label=CI" alt="CI status"></a>
  <a href="https://github.com/AakashMutum/onni/releases/latest"><img src="https://img.shields.io/github/v/release/AakashMutum/onni?label=release&color=C2571A" alt="Latest release"></a>
  <img src="https://img.shields.io/badge/Windows-11-0078D4" alt="Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green.svg" alt="MIT license"></a>
</p>

<p align="center">
  <a href="https://github.com/AakashMutum/onni/releases/latest/download/onni.exe"><b>Download for Windows 11</b></a>
  &nbsp;·&nbsp; <a href="#how-to-use-it">How to use it</a>
  &nbsp;·&nbsp; <a href="#good-to-know">Good to know</a>
  &nbsp;·&nbsp; <a href="CHANGELOG.md">Changelog</a>
</p>

# onni: the one thing you're doing now

**You sit down to read chapter 4, and twenty tabs later you've forgotten why. onni keeps that one thing on your taskbar, always in the corner of your eye. Not a to-do list. One line.**

## Get it

1. Download [`onni.exe`](https://github.com/AakashMutum/onni/releases/latest/download/onni.exe) and put it anywhere. One small file, no installer, runs on the .NET Framework that Windows already has.
2. If Windows shows "Windows protected your PC", click **More info**, then **Run anyway**. It isn't code-signed.
3. "what now?" shows up in the free part of the taskbar. Right-click the tray icon for **Start with Windows** (off by default) and **Quit**.

The checksum is in `SHA256SUMS.txt` on the [releases page](https://github.com/AakashMutum/onni/releases/latest). To remove it, untick Start with Windows, quit, and delete the exe and `%APPDATA%\onni`.

## How to use it

| Do this | And |
|---|---|
| Click it, type, press Enter | that's your one thing. Esc changes nothing |
| Middle click it, or click the circle | done, gone |
| End with a time: `read chapter 4 25m` | it counts down quietly. `2h` and `1h30m` work too |

<table>
  <tr>
    <td><img src="docs/screenshots/text.png" alt="finish the lab report"></td>
    <td><img src="docs/screenshots/countdown.png" alt="read chapter 4, 25m"></td>
    <td><img src="docs/screenshots/over.png" alt="read chapter 4, 0m, in orange"></td>
  </tr>
  <tr>
    <td align="center">Just text</td>
    <td align="center">With a time</td>
    <td align="center">Time's up</td>
  </tr>
</table>

When the time is up the text turns orange. That's all. No sound, no popup.

## What was tested

| What | Result |
|---|---|
| Type with real keys, Enter, middle click to clear | **20 of 20** rounds right |
| Restart | same text, same end time |
| Countdown at zero | colour changes, the window in front stays in front |
| Next to [pocki](https://github.com/AakashMutum/pocki) on one bar, with free room from 50% down to 2% | never overlap. When it gets tight onni hides first |
| Stand-in taskbar: icons centred or left, no room, bar slides away, full screen program on top, bar removed and made again | pass |
| My own taskbar | shows in the left corner, 29.9 MB private memory, 0 ms CPU over 5 idle seconds |

On my laptop, Windows 11 build 26300, one screen at 125%, with the scripts in [`tests/`](tests/). The pictures here are from the stand-in bar, and the Explorer restart was only tested with it. Not tested: more than one screen, other scaling, the light theme on a real taskbar, the Widgets button.

## Good to know

* Windows 11, main taskbar at the bottom. On anything else it stays hidden.
* It takes the left end of the free room. Centred icons: bottom left corner. Icons on the left: right after them.
* No free room means it hides, until there is room again.
* Long text is cut off, the time stays readable.
* The text is saved in plain words in `%APPDATA%\onni\now.txt`, only the current one.
* Nothing is loaded into Explorer, and there's no network code. More in [SECURITY.md](SECURITY.md).

## Similar tools

The idea comes from [One Thing](https://sindresorhus.com/one-thing) by Sindre Sorhus, which puts one line of text in the Mac menu bar. A quick search for the same thing on the Windows taskbar came up empty, so here it is, plus the countdown.

## Build it

```powershell
git clone https://github.com/AakashMutum/onni.git
cd onni
powershell -ExecutionPolicy Bypass -File build.ps1
dist\unit-tests.exe
```

No SDK needed, it uses the C# compiler that ships with Windows. UI tests and the rest are in [CONTRIBUTING.md](CONTRIBUTING.md).

```
src/     Taskbar (finds the free room and sits in it), TaskForm, EditForm, Task, Startup, Program
tests/   unit tests, and UI tests with a stand-in taskbar and real keys
```

## Author

Aakash Singh Mutum ([@AakashMutum](https://github.com/AakashMutum)), VIT Chennai.

## License

MIT. See [LICENSE](LICENSE).
