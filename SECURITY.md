# Security

To report a security issue, open a GitHub issue that describes the problem without exploit details and asks for a private contact, or contact me through my GitHub profile [@AakashMutum](https://github.com/AakashMutum). Please don't publish details until a fix is out.

## What onni does on your PC

* **No network.** No update check, no telemetry, no account.
* **One small file,** `%APPDATA%\onni\now.txt`, with the current text in plain words and the end of the countdown. There's no history, the next thing you type replaces it.
* **Nothing goes into Explorer.** onni is its own small window on top of the taskbar. It asks Windows where the taskbar buttons are through UI Automation, the interface screen readers use.
* **One registry value,** `onni` in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, and only while Start with Windows is ticked.
