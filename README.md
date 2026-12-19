# Keep Awake

A small Windows app with one ON/OFF switch. While it is ON, Windows will not go to sleep on its own, so long-running tasks can finish.

![Keep Awake window, switched on](screenshot.png)

## Use it

1. Download `KeepAwake.exe` from the [latest release](https://github.com/Sanzid1/keep-awake/releases/latest) and run it. There is nothing to install.
2. Click the switch to turn it **ON**.
3. Untick **Keep screen on too** if the screen may turn off while the PC stays awake.

You can minimize the window. Closing it turns keep-awake off.

The app is not code-signed, so Windows may show a SmartScreen warning the first time you run it.

## What it does not prevent

- Choosing Sleep, pressing the power button, or closing a laptop lid
- The battery running out
- Windows Update restarts

## Build it yourself

The build uses the C# compiler included with .NET Framework 4 on 64-bit Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This puts `KeepAwake.exe` in a `KeepAwake` folder in your user folder and adds a desktop shortcut.

## How it works

The app calls the Windows function [`SetThreadExecutionState`](https://learn.microsoft.com/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate). It does not change your power settings, and the request ends when the app closes.

## License

[MIT](LICENSE)
