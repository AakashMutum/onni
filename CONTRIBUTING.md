# Contributing to onni

Thanks for taking a look. Issues and pull requests are welcome.

## Build and test

Nothing to install, it builds with the C# compiler that comes with Windows (so C# 5 syntax).

```powershell
git clone https://github.com/AakashMutum/onni.git
cd onni
powershell -ExecutionPolicy Bypass -File build.ps1
dist\unit-tests.exe                                                 # no windows, safe to run anytime
dist\ui-tests.exe tests\data bar dist\onni.exe                      # placement on a stand-in taskbar
dist\ui-tests.exe tests\data text dist\onni.exe                     # typing, countdown, restart, done
dist\ui-tests.exe tests\data beside dist\onni.exe path\to\pocki.exe # next to pocki
dist\ui-tests.exe tests\data tray dist\onni.exe                     # start with Windows, quit
```

The UI tests move the mouse, type, and cover the main screen, so quit your own onni first and keep your hands off for a minute. They keep their text in `tests\data`, not in yours.

`--bar <window title>` sits on that window in place of the taskbar, `--file <path>` keeps the text somewhere else.

## Style

* Match the code around it: short methods, few comments, comments that say why.
* `src/Taskbar.cs` is the same file as in [pocki](https://github.com/AakashMutum/pocki). Fix it in both.
* No network code.
* No em dashes.
* Every number in the README comes from a test run.
