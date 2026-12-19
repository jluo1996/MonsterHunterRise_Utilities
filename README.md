# HuntSmith

HuntSmith is a simple mod manager for **Monster Hunter Rise** and **Monster Hunter: World** on Windows.

Select a game, choose the mods you want, and let HuntSmith install or remove them in the correct game folder. HuntSmith provides clear installation status, prerequisite checks, game-folder detection, and built-in tools for backup, updates, and troubleshooting.

## Supported Games

- **Monster Hunter Rise**
- **Monster Hunter: World**

## Features

- **One-click mod installation and removal** for supported mods
- **Automatic game-folder detection** through Steam, or manual folder selection
- **Mod installation status** so you can see what is already installed
- **Automatic prerequisite checks** before compatible mods are installed
- **Configurable options** for supported mods
- **Expandable mod details** showing descriptions, requirements, usage information, and versions
- **Installed and available version tracking** for mods
- **Experimental save-data backup** for both supported games
- **Automatic app updates**, including an optional pre-release setting
- **Light, dark, and system themes**
- **Activity logs** for reviewing installation issues

## Rise Mods

HuntSmith includes mod support for Rise such as:

- REFramework and REFramework Direct2D
- MHR Overlay
- Teleport
- Spirit Birds
- Charm Editor
- Monster weakness indicators
- Enhanced drop-rate variants
- Wirebug Flight
- Reward Multiplier
- Fast Return
- Better Matchmaking
- Custom In Game Mod Menu
- Auto Argosy
- Auto Cohoot Nest
- Item Set Auto Resupply
- Auto Likes
- Dango and startup behavior mods

Available mod options and prerequisites can vary. HuntSmith will identify when a prerequisite, such as REFramework, needs to be installed first.

## World Mods

HuntSmith includes mod support for World such as:

- Stracker's Loader
- Seamless Coop
- Unlock All Layered Armors
- Camera Distance Change
- One-Touch Gathering
- Facility Dialogues Skip
- Bow Teleport
- Monster Location Reveal
- Animation Skip
- Fast Return

Mods that depend on Stracker's Loader will identify it as a missing prerequisite until it is installed.

## Download and Install HuntSmith

1. Open the [HuntSmith releases page](https://github.com/jluo1996/HuntSmith/releases).
2. Under **Assets** for the latest release, download the HuntSmith `.msi` installer.
3. Run the downloaded `.msi` file and follow the Windows setup prompts.
4. Launch HuntSmith from the Start menu or installation folder.

HuntSmith is designed for 64-bit Windows and requires the matching PC game installation.

## Install Your First Mod

The first mod example below is for Monster Hunter Rise and uses REFramework.

1. Open HuntSmith.
2. Select **Monster Hunter Rise** in the game dropdown.
3. Choose **Tools > Auto Detect Game Folder**. If the folder is not found, select **Browse** and choose the folder containing `MonsterHunterRise.exe`.
4. Find **REFramework** in the mod list and check its box.
5. Select **Install selected**.

If another mod has a prerequisite, HuntSmith will list the missing prerequisite and ask you to install it first. Some mods also provide a **Configure** button before installation.
Use **More details** on a mod to view its requirements, usage or configuration notes, and installed version.

For your first World mod:

1. Select **Monster Hunter: World**.
2. Choose or browse to the folder containing `MonsterHunterWorld.exe`.
3. Check **Seamless Coop**.
4. Select **Install selected**.

## Save Data Backup

HuntSmith can create an experimental backup of the selected game's save data. Use **Tools > Backup Save Data** before major mod changes.

If you plan to play online, confirm that each installed mod is appropriate for your use and does not violate the game's rules or the terms of the service.
