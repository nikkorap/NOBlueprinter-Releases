# Blueprinter

A BepInEx mod for Nuclear Option ([https://store.steampowered.com/app/2168680/Nuclear\_Option/](https://store.steampowered.com/app/2168680/Nuclear_Option/)).

Blueprinter loads `.nobp` mods built with Blueprinter Editor.

Blueprinter Unity Editor Project to make the mods (https://github.com/nikkorap/NOBlueprinter-Editor)

## Installation

Blueprinter requires `BepInEx 5 for Windows x64`.

1. Install BepInEx in the Nuclear Option game folder.
2. Download the latest Blueprinter `.dll` from the `Releases` page and place it under `BepInEx/plugins`.
3. Place `.nobp` mod files anywhere under `BepInEx/plugins`, including subfolders.

Blueprinter scans `BepInEx/plugins` and its subfolders on game start.

## Configuration

- `General`
  - `FastLoad`: Loads `.nobp` files directly without checking for duplicate or conflicting mod versions.
  - `SkipAdditionalAssets`: Skips loading additional game assets in other scenes when a patch fails.

- `Error Monitoring`
  - `Enabled`: Warns of excessive Unity errors that may indicate broken or incompatible mods.
  - `Errors Per Frame`: Average number of errors per frame over 5 seconds required to trigger a warning.

- `Preferences`
  - `Max Images Per Mod`: Maximum number of loading screen images each mod can add.
  - `Max Hints Per Mod`: Maximum number of hints each mod can add.

- `Bundle Cache`
  - `Enabled`: Caches asset bundles in LZ4 format for faster subsequent startups. Original mod files are not modified.
  - `Max Size GiB`: Maximum bundle cache size in GiB. Set to 0 for unlimited cache size
