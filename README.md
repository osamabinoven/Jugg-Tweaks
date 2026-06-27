# Jugg Tweaks

A Windows optimization tool for gaming, built with WPF and .NET 8. Registry tweaks, network settings, game process boosting, and hardware monitoring in a single application.

## Registry tweaks in Windows

Most Windows performance settings live in the registry — power plans, CPU scheduling, visual effects, background service behavior. The standard way to change these is through individual Control Panel menus, Group Policy, or registry editor. Jugg Tweaks puts them behind toggles so you can apply and revert them in one place.

Each toggle is mapped to a real registry key. When you enable a tweak, the app writes to the corresponding path and logs the change to a JSON backup file. When you disable it or hit Restore Defaults, the backup is used to revert everything cleanly. Confirmation dialogs gate every toggle, and Advanced badge tweaks get an extra warning since they modify system-level behavior.

## Game process management

Rather than trying to auto-detect games and inject settings, the Game Booster tab lets you configure profiles per executable. Each profile has sliders for CPU priority, core affinity, I/O priority, and power profile. When you hit Apply, the app checks that the process is actually running before making changes. It comes preloaded with 6 common games and can scan your Steam library to add more. Cover images are pulled from local files first, then the Steam Store API as a fallback.

## Hardware monitoring

The Dashboard polls LibreHardwareMonitorLib every 2 seconds for CPU temperature and load, RAM usage, GPU data, and storage stats. The performance score is computed from your actual hardware — RAM under 16 GB loses points, VRAM under 6 GB loses points, applied tweaks add points. Nothing is hardcoded.

## System Restore

Uses WMI to talk to `root\default:SystemRestore`. You can list existing restore points, create new ones, and restore to a previous point. Requires admin privileges — the app checks for this and shows a message if needed rather than crashing on a bad WMI call.

## Build

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Requires .NET 8 SDK. Output is a single `JuggTweaks.exe` (~165 MB, includes the bundled runtime).

## Technical notes

The app uses `requireAdministrator` in its manifest so the user gets a UAC prompt on launch. Every system command the app runs goes through `cmd.exe /c` — spawning `netsh` or `powercfg` directly with `Process.Start` had issues with argument escaping that took a while to track down. The System Restore WMI class is in the `root\default` namespace, not `root\cimv2` where most other WMI classes live.

The WPF ComboBox template requires a `ToggleButton` named `PART_ToggleButton` for the dropdown to open on click. Without it the dropdown silently does nothing, which was annoying to debug.

## Credits

Built from scratch with no third-party UI libraries. Hardware sensor data via LibreHardwareMonitorLib. MVVM framework from CommunityToolkit.Mvvm.

## License

MIT
