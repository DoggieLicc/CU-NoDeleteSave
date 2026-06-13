# NoDeleteSave

A simple "Casualties: Unknown" mod that stops the game from deleting the save file when loading it. Prevents data loss due to crashing.

## Installation
- Download & Install latest BepInEx5 to your game: https://github.com/BepInEx/BepInEx/releases
- Download & Place `NoDeleteSave.dll` in `<Game Folder>/BepInEx/plugins/`

## Building
(Assuming you have `dotnet` & the sdks installed...)
- Clone the repo & enter it
- Make directory `NoDeleteSave/lib`
- Copy `Assembly-CSharp.dll` & `netstandard.dll` from `<Game Folder>/Casualties Unknown Demo/CasualtiesUnknown_Data/Managed/` to `NoDeleteSave/lib`
- (Optional) define `SteamLibraryPath` envvar to copy built .dll to your plugins automatically
- `dotnet build`

## BepInEx Configs
Configurable in `<Game Folder>/BepInEx/config/doggielicc.nodeletesave.cfg`

`DeleteOnDeath` - Enable to delete the save file when your character dies. (Triggers on the death screen with the death report). Keeps the original intended consequences for death. (Default: false)

`SaveOnContinueRun` - Enable to automatically save the game when you choose to continue your run (Default: true)

## Compatibility with other mods
Mod hasn't been tested with other mods, but if it doesn't mess with saving/loading, it will probably work.
