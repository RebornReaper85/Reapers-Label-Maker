# Reaper's Label Maker | Roadmap to 1.0

> **Subject to change.** These milestones describe the current direction. Features may move between versions, change scope or be dropped based on testing and community feedback. No release dates are set.

The goal for 1.0 is for anyone to design, organise and share polished label packs for *Cash Cleaner Simulator* without writing code or needing a separate image editor.

## What would make 1.0 ready?

1. **Complete currency sets.** A creator can supply currency artwork and build matching labels for banknotes, bundles, blocks, coins and rolls.
2. **Flexible design tools.** A creator can arrange multiple layers and undo mistakes without starting over.
3. **Reliable projects.** Older projects reopen correctly, work can be recovered after a crash, and updates preserve the identities of existing labels.
4. **Straightforward installation.** A first-time creator can check a pack, export it and find their labels in the game.
5. **A stable editor.** Previews reflect the in-game result, the editor stays responsive with large projects and idle resource use stays low.

## Proposed milestones

| Version | Focus |
| --- | --- |
| 0.2.x | Refine existing features and address feedback |
| 0.3.x | Expand artwork generation, starting with custom coins |
| 0.4.x | Add layers and editing controls to the custom label designer |
| 0.5.x | Improve project recovery and working with large packs |
| 0.6.x | Improve importing, exporting and installation |
| 0.7.x | Improve accessibility and everyday editing |
| 0.8.x | Finish the selected features and optimise performance |
| 0.9.x | Test release candidates with existing projects and in-game saves |
| 1.0.0 | First stable release |

Additional 0.x releases can follow 0.9.x if more work is needed.

## Features under consideration

### Currency artwork

Custom coins are the leading candidate for 0.3.0. The aim is to let creators supply coin textures and generate single coins, rolls and wrapped blocks without preparing a separate finished image for each design.

- Customise coin roll paper textures.
- Generate a complete label set from an imported currency.
- Improve artwork for mixed denominations.

### Custom label designer

- Arrange, reorder, lock and hide independent text and image layers.
- Rotate, resize and align elements.
- Undo and redo edits, and save designs as reusable templates.
- Choose from more shapes and background options.

### Projects and workflow

- Recover work after an unexpected shutdown and reopen recent projects.
- Import individual labels from another project.
- Search, filter and edit multiple labels together.
- Detect duplicate labels before sharing a pack.

### Import, export and distribution

- Import previously exported packs for further editing.
- Validate packs before export and explain how to fix any problems.
- Customise set icons, pack descriptions and author details.
- Offer optional installation directly into the game.
- Explore Steam Workshop support if the game provides a compatible integration.

### Quality and documentation

- Test older projects and verify that updating a pack preserves placed labels.
- Compare exported previews with printed labels in the game.
- Improve error messages and expand the [Wiki](https://github.com/RebornReaper85/Reapers-Label-Maker/wiki) with illustrated walkthroughs.
- Measure memory use on large projects and keep background work to a minimum when the editor is idle.

## Feedback

[Suggest a feature or report a problem](https://github.com/RebornReaper85/Reapers-Label-Maker/issues). Tell us what you were trying to make and which step was difficult.
