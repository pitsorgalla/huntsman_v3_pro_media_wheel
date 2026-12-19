# Razer Huntsman v3 Pro Mediawheel Sync Tool

Turn your keyboard volume wheel to adjust background music while you play. Set Spotify to 30%, switch to YouTube, and the browser follows at 30%. Your Windows master volume and standalone game audio stay where you left them.

**[Download MedienradSync.exe](dist/MedienradSync.exe?raw=true)** · [SHA-256 checksum](dist/SHA256SUMS.txt) · [C# source](src/MedienradSync.cs)

Windows 10 · .NET Framework 4.8 recommended · German tray menu · Portable, unsigned executable

| Live overlay | Tray icon |
| :--- | :---: |
| ![Dark volume slider at 60 percent](docs/hud.png) | ![Tray icon showing 55 percent](docs/icon55.png) |

## Getting started

1. Save the EXE in a permanent folder and run it. If GitHub opens a file page, choose **Download raw file**.
2. Start music in a supported app and turn the wheel. Each step changes the shared level by 10 percentage points. On first use, the lowest active supported mixer level is the starting point.
3. Click the tray icon to open the menu. If Windows hides it, look under the up arrow or run the EXE again.

The overlay fades out without taking keyboard focus. It may be hidden in exclusive fullscreen games. The tray icon shows the shared target level.

| Menu item | Action |
| --- | --- |
| Mit Windows starten | Toggle a shortcut in your personal Startup folder |
| Einblendung beim Drehen | Show or hide the volume overlay |
| Pausieren / Fortsetzen | Pause or resume syncing and volume-key interception |
| Beenden | Exit the app |

## What changes when you turn the wheel?

Medienrad Sync uses Windows Core Audio to set the **Windows mixer volume** of every matching session on the default multimedia output. It checks roughly every 150 ms, including paused sessions. Newly opened apps may briefly play at their previous level. Changes you make manually in the mixer can be overwritten while sync is active. Each player's internal volume slider remains independent.

- **Browsers** include Edge, Chrome, Firefox, Brave, Vivaldi and Opera. All audio in a matching browser shares the level, including calls and browser games.
- **Players** include Spotify, VLC, MusicBee, foobar2000, TIDAL, Deezer, Apple Music, Groove Music and SoundCloud when their process names match the list in the source.
- **Other apps** such as the Discord desktop client and standalone games are outside the list.

Originally built for a Razer Huntsman V3 Pro TKL 8KHz. A global keyboard hook handles standard Windows volume-up and volume-down events from any device. Play/pause and mute pass through. The app runs locally and requires no account.

## Startup and removal

Enable **Mit Windows starten** to create `Medienrad Sync.lnk` with the `--login` argument. This starts the app quietly at sign-in. The app uses the Startup folder without adding a Registry Run entry. Use only one startup method.

To disable startup, uncheck the menu item or press **Win + R**, enter `shell:startup` and remove the shortcut. Before moving the EXE, disable startup and enable it again from the new location.

To uninstall, disable startup, exit the app and delete the EXE. Windows may retain the last mixer values. To clear saved preferences, delete these files while the app is closed.

- `%LOCALAPPDATA%\MedienradPlus.ini` stores the overlay preference.
- `%LOCALAPPDATA%\MedienradPlus.ini.volume` stores the shared level across restarts.

## Build and test

On Windows with the .NET Framework 4.x C# compiler, open a terminal in the repository root and run either command.

```bat
.\build.cmd
.\build.cmd test
```

The first command builds `build\MedienradSync.exe` without replacing the packaged binary in `dist`. The second also runs checks for shortcut creation and removal, simulated wheel input, level persistence and clamping. It renders preview images in `work` and reads available audio sessions without changing their volume. Physical keyboard input and fullscreen behavior require a manual check.

To verify the downloaded binary in PowerShell, compare the result below with [SHA256SUMS.txt](dist/SHA256SUMS.txt).

```powershell
Get-FileHash .\MedienradSync.exe -Algorithm SHA256
```

## Credits

Medienrad Sync was created with the help of **OpenAI Codex**, from the initial prototype through implementation, testing and documentation.
