# RadioMaker — Installing on macOS

[Versión en español](README-MAC.md)

Requires macOS 12 or later. The package includes .NET, RMVoice, RMWave, and RMCast.
The libraries for exporting logs to PDF require macOS 14 or later.

## Install from the DMG

1. Choose `RadioMaker-<version>-mac-arm64.dmg` for Apple Silicon or `RadioMaker-<version>-mac-x64.dmg` for Intel. Check **Apple menu → About This Mac** if you are unsure.
2. Open the DMG, drag **RadioMaker.app** to **Applications**, and eject the disk image.
3. Open **RadioMaker** from **Applications**. The three add-ons are available from RadioMaker’s **Add-ons** menu.

The application is ad-hoc signed. If macOS blocks the first launch because it cannot verify the developer, use **System Settings → Privacy & Security → Open Anyway** to authorize that copy. On macOS 12, look under **System Preferences → Security & Privacy → General**. [Apple Support](https://support.apple.com/en-us/102445)

To update, close RadioMaker and its add-ons, then replace `RadioMaker.app` in Applications. To uninstall, move it to the Trash. Saved settings and projects stored outside the app are preserved.

## Build the DMGs

Run these commands from the repository root on macOS with PowerShell 7, the Xcode Command Line Tools, and the .NET SDK.

```powershell
pwsh -File ./build-mac-installer.ps1
```

The command writes a TAR.GZ and a DMG per architecture to `publish/`. Pass `-RuntimeIdentifier osx-x64` or `-RuntimeIdentifier osx-arm64` to select one target. If you already have a publish output, combine the target with `-PublishedDirectory` to generate only the DMG using the packaging tools. Use `-OutputDirectory` to save the DMGs elsewhere. The VST3 bridge is included when the publication also contains its license notice.

If you already have the published files, you can also build the DMG in Terminal using the macOS tools without PowerShell. Pass the actual version of your publish:

```bash
bash ./distribution/macos/create-dmg.sh osx-arm64 ./publish/RadioMaker-mac-arm64 2.01.261209.2330 "$HOME/Downloads"
```

## Portable package

If you downloaded the `.tar.gz`, extract it to a local folder. From that folder, run `bash first-run.sh` once, then use `./run.sh` to start RadioMaker.

## Troubleshooting

- For audio issues, check the output device under **System Settings → Sound**.
- Logs are available in `~/Library/Application Support/RadioMaker/log/` or `~/.config/RadioMaker/log/`, depending on the environment.
- When reporting a problem, include your architecture, macOS version, and any relevant log messages. [GitHub issues](https://github.com/ChristianDelMonte/RadioMaker_2/issues)

BASS is free for non-commercial use. The [Un4seen](https://www.un4seen.com/) terms apply to commercial use.
