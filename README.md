# Reaper's Label Maker

Design labels for *Cash Cleaner Simulator* and turn them into add-on packs for [Cleaner Labels](https://www.nexusmods.com/cashcleanersimulator/mods/197).

**[User guide](https://github.com/RebornReaper85/Reapers-Label-Maker/wiki)** · [Make your first label](https://github.com/RebornReaper85/Reapers-Label-Maker/wiki/Make-Your-First-Label) · [Roadmap to 1.0](ROADMAP.md) · [Report a bug](https://github.com/RebornReaper85/Reapers-Label-Maker/issues/new)

In Label Maker 0.2.53 or later, press **F1** or click **Help** in the title bar. Choose a topic to open its Wiki page in your browser, or press **Esc** to return to your project.

## What can I make?

- Start with a cash, coin or marked-money template, or build a custom label with your own artwork.
- Adjust the text, currency symbol and colours. Check readability at the exported size of 256 × 256 pixels.
- Group designs into sets for Label Gun V2, or export transparent PNGs to share individual designs.

## What do I need?

The editor runs on **64-bit Windows** with the **.NET 9 Desktop Runtime (x64)**. You can design labels without launching the game.

To use an exported pack in the game, install **Cleaner Labels 2.2.1 or later** and its listed UE4SS dependencies.

## Which file should I share?

| File | What it contains |
| --- | --- |
| `.clproject` | Your editable project, including its artwork |
| `.zip` | The add-on pack players install |
| `.png` | An individual label image |

Keep the project file so you can edit your designs after exporting.

## Build from source

Install the **.NET 9 SDK** on 64-bit Windows, then open PowerShell in the repository folder and run

```powershell
.\build.ps1 -Test
```

The build includes the template artwork, 14 native banknote atlases and an example project covering all 16 templates. Open **Reaper's Label Maker.exe** in the versioned folder under `dist`. Keep the other files in that folder alongside it.

Omit `-Test` to skip the automated checks. Test reports and preview images go into `diagnostics`. Tests that use optional external projects run only when those files are available. In-game testing is separate.

## Game credits

[Cash Cleaner Simulator](https://store.steampowered.com/app/2488370/Cash_Cleaner_Simulator/) was developed by **Mind Control Games** and published by **Forklift Interactive** and **Gamersky Games**. This is an unofficial community tool. See [game credits and third-party materials](THIRD-PARTY-NOTICES.md) for details about the included artwork.

## Source code and permissions

The [Reborn Modding Source Available License v1.0](LICENSE.md) lets you study, compile and modify Label Maker privately for personal, non-commercial use. You need written permission from RebornReaper to redistribute the editor, reuse its code in another project or use it commercially. GitHub's viewing and forking permissions still apply.

You can share your own label packs for free, including the loader scripts the editor exports. Make sure you have permission to share any third-party artwork you include.

Created by **RebornReaper** · Reborn Modding
