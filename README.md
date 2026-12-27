# Mot du jour

A small offline French vocabulary widget for Windows, built with C# and WPF.

![Widget showing the word lumière](Preview.png)

Drag the card to move it. Pin it to keep it above other windows. Click **New word** or press **F5** for another pick. The word changes at local midnight while running, or on the next launch. The app saves the date, row number, position, and pin setting in `%LOCALAPPDATA%\MotDuJourWidget\daily.txt`.

## Build and run

Use 64-bit Windows 10 or 11 with .NET Framework 4.8 and PowerShell 7. Open PowerShell 7 (pwsh) in this folder and run

```powershell
.\build.ps1 -Test
.\bin\MotDuJour.exe
```

Close the widget before rebuilding. Omit `-Test` for a normal build. Tests check same-day persistence, date rollover and 500 refreshes, then render sample cards under `bin`. No Excel, NuGet packages or network access required.

## Customize

- Edit `src/widget.xaml` for layout, typography, colors and skyline artwork.
- Edit `src/Mot.cs` for selection, persistence and window controls.
- The public version includes five sample entries. Add `data/words.tsv` to override the sample, then rebuild. Use UTF-8 with no header, one entry per line and four tab-separated fields in this order — French word, IPA, English meaning, French sentence. Row order determines rank. Include at least two distinct words.

## Publishing

The build embeds the selected vocabulary in the executable. Git ignores the full local dictionary and build outputs. Check the staged files before pushing. Only publish a full dictionary or a binary containing it if you have permission to distribute the data.

