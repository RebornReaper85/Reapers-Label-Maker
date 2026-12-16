REAPER'S LABEL MAKER - BY REBORNREAPER
Version 0.2.52 for Windows x64

Run Reaper's Label Maker.exe. The single executable uses the .NET 9 Windows Desktop
Runtime already installed on this PC. No installer or administrator access
is required. The maker does not modify your installed game.

For a single coin, denomination roll, generic rolls or wrapped coin block,
choose a native design under Artwork and click Use native artwork. This
sets the heading and denomination too. You can still edit the text freely
or replace the image. Existing projects keep their saved artwork until
you apply a new design.

For GBP rolls and wrapped coin blocks, Use corrected GBP paper is on by
default. Click Use native artwork to replace an old image. Clear the box
before applying to use the original paper instead. No game mod is required.

To add a desktop icon without the .exe extension in its display name, extract
the package to a permanent folder and run Create desktop shortcut.cmd.
It creates Reaper's Label Maker on your desktop, pointing to that folder.

OPEN PROJECTS BY DOUBLE-CLICKING
Run Link project files.cmd once for your Windows user. After each update,
extract the new version to a permanent folder and launch it once. Double-clicks
use the newest linked version, including for projects created in older builds.
If you move or remove that copy, run Link project files.cmd from the current
folder. Windows may ask you to confirm the default app.

MAKE A LABEL PACK
The first background-colour swatch has a neon-green outline and remembers
your last chosen colour. Click it to reuse the colour on another label.
Choosing labels does not change that swatch. Colour picker, presets and valid
hex entries update it; saving the project retains it for the next session.

New project setup offers a Texture folder and Export folder. Both are
optional. Project folders at the top lets you change them at any time.
Artwork and band pickers start in the texture folder; ZIP and PNG exports
start in the export folder. The first project save also starts there.
Choosing another location remembers it for that project. Save the project
to retain these choices. Older projects work with blank folder preferences.
If a saved folder is unavailable on another PC, dialogs use their normal
default location. Artwork remains embedded in the project.

The preview selector switches between an enlarged Live preview and Game view
at 256 x 256 pixels. Both update as you edit. Game view uses the same image
resolution as export and compensates for Windows display scaling to show
actual pixels. It is also available in the cash artwork builder. In-game
camera distance and lighting still determine how a label appears in a scene.

1. Choose a label template. Browse the 16 cards under Cash, Coins and Marked.
2. The editor opens with official CL sample artwork and matching text.
3. Replace artwork to select your own PNG, screenshot or rendered object.
   Review the crop before applying it. Square banknote atlases are recognised
   for the Single banknote template, with their front selected automatically.
   Full image and manual cropping are available. Cropping does not remove a
   screenshot's background; transparent PNGs give the cleanest edges.
4. Edit the heading, denomination or bottom text, and background colour.
   Symbol beside denomination text offers common currencies and the six new
   currencies, plus custom symbols. Choose before/after placement and spacing.
   Applying a preset replaces a recognised existing symbol instead of doubling it.
   Fonts, border, stamp and layout retain Cleaner Labels styling.
5. Add more templates. New labels are grouped into a Custom Label Set that
can mix cash, coin and marked designs. Use Label sets to rename sets,
move labels by checking their membership, or create additional sets.
   Included labels shows a thumbnail for each design. Hover over a row
   for a larger preview. The checklist distinguishes mixed fans, loose
   blocks and wrapped blocks. It uses a matching banknote front to identify
   denominations when the label footer says Wrapped.
   Select all checks the labels for this set; click again to clear them.
   A partial selection shows a dash. If more than 64 labels are available,
   select all fills the set to 64 and leaves the remainder for another set.
Each checked design appears in its assigned V2 picker set. A set holds up to 64 designs.
   Sort now groups the label list in native GBP order. Group on save does
   the same automatically. Clear it to keep a manual order across groups.
   Each group retains your drag order. The setting is saved per project.
   New and Edited badges identify unsaved labels. Unsaved beside My label
   pack also covers changes to order, folders and sets. Saving the project
   clears these indicators. Exporting does not clear them.
   In My label pack, Ctrl+click to select or deselect individual labels.
   Shift+click selects a range. Drag any selected label to move the group
   in its existing list order. The green line shows where the group will
   land. Click one label to return to single-label editing. Save the project to keep the list order. Each label set
   keeps its own membership and export order.
   To reuse a design, select it and click Copy label, then Paste label. Ctrl+C
   and Ctrl+V work when the label list has focus; text fields keep their usual
   text-copy behaviour. Right-click copy/paste is also available. A pasted
   label keeps artwork, colours, symbols and text but has its own ID, so it can
   be edited independently. Copies can be pasted into another project or maker
   window. Copying an earlier imported note copies the currently previewed
   style as one finished label rather than duplicating all three variants.
6. Save a .clproject, then export an add-on ZIP or transparent label PNGs.
   Project and ZIP are saved separately. Each export asks for its destination.
   PNGs go in a pack-name/timestamp subfolder under the folder you choose.
   The status displays the full output path; Show export reveals it in Explorer.

NATIVE PROJECTS
Native projects open and save like other projects. The GBP, USD, EUR and
JPY native export folders are reserved for their original projects.
Use a unique pack name for custom add-ons. Moving or removing a design
can affect placed labels. Label Maker warns before exporting
if native label references differ from the original sets.

EXAMPLES
Examples/All 16 Templates.clproject contains every template in one label set.
The Examples button opens the bundled projects without overwriting them
when you first save your own copy. Earlier .clproject files remain supported.

16 TEMPLATES
Cash: single banknote, banknote fan, bundled banknotes with denomination,
wrapped cash block with denomination, generic bundled cash, generic wrapped
cash, loose cash pile, counterfeit cash.
Coins: single coin, denomination coin rolls, generic coin rolls, wrapped
coin block with denomination, mixed-denomination coins, generic wrapped
coins, loose coin pile.
Marked: mark artwork, heading and MARKED footer.

ARTWORK SOURCES AND BUILDERS
Batch import currency ZIP finds banknote images anywhere in the archive.
Names such as FAK2026_100.png supply the currency and denomination directly.
Numbered images such as 100.png can use a currency.lua that lists their
denominations. A definition can also supply the symbol and band colours.
Use _front or _atlas at the end of an image's name to identify its format.
Loose, bundled and wrapped designs use the matched images. More Currencies
packs also record their requirements automatically. For other mods, set
the requirement under Label sets. No imported Lua or DLL is run.
For banknote fans, counterfeit labels and cash piles, Build from this currency
uses only the chosen currency's imported notes. It does not change the
original cross-currency MIXED label in the CL mod.
For cash bundles and blocks, Build cash artwork accepts a banknote image,
reviews its crop, and applies it to the existing CL artwork composition with
your band colours. Alternatively replace it with a finished object render.
Coin rolls and coin blocks currently accept finished artwork; a separate
embedded 3D coin-block rendering tool is not included in this preview.
Included sample artwork is identified in the editor. Replace it when making
labels for a different currency. Headings do not change the money printed in
an image.

EDITABLE CASH BANDS
Paper band colours appear in the main editor for cash bundles and blocks.
Stripe and centre colours have #RRGGBB inputs and visual colour pickers.
The default denomination bundle/block templates are ready to recolour.
Build cash artwork from a note keeps the cropped source inside the project,
so later band edits rebuild the artwork without asking for the image again.
Copy/paste retains that source too; changing a copy leaves the original alone.
Finished PNGs do not carry separate band layers. Build their cash artwork
from a note once to enable these controls; unrelated image pixels are never
recoloured by guessing. Earlier built images whose source was not saved also
need that one-time rebuild. Existing imported three-style notes keep working.

PRINTED BAND TEXTURES
Mixed blocks reuse the chosen currency's per-denomination bundle bands.
For artwork built from a single note, the band editor retains its colour,
texture and rotation controls. Other cash templates retain their gold and
cream defaults. Your saved designs keep their colours unless you reset or
edit them.
Cash block - denomination offers Loose and Fine stretch film in the
banknote chooser and artwork builder. If the project contains the original
note front, use Loose block or Fine stretch film in Design to rebuild
directly with the saved bands. Existing images stay unchanged until you
rebuild them. Editing bands also rebuilds the image.
Generic bundled cash offers Rectangular block and Fanned bundles under
Bundle layout. The fan uses up to the three highest denominations available.
Both layouts use the currency's
banknotes and their individual bands. Changing the layout only replaces
the artwork when you click Build from this currency.
For Generic wrapped cash, choose an existing rectangular mixed block or
a currency's denominations and click Apply fine stretch film. The notes and
bands show through the film. Apply again after changing the source. The
saved image works without the original block. Use opaque wrapping restores
the neutral design with editable bands. Both options keep the footer.
Cash block labels have a soft shadow. Texture filtering and high-quality
image scaling reduce fine-detail noise in previews and 256px exports.
Existing saved artwork stays as saved until rebuilt or replaced.

PROJECTS, EXPORTS AND DEPENDENCIES
Choose required currency.lua records the owning mod and the definition's
path inside it. For More Currencies, the picker also accepts standalone
downloads and renamed definitions with a code and denomination table.
When a texture folder is configured, the picker starts beside its currency.lua
if present.
For a project with one label set, its name determines the exported ZIP and mod
folder: AMD Label Set becomes AMD_LabelSet.zip and Mods/AMD_LabelSet.
Projects with multiple sets use the label-pack name in the same format.
Internal label tags and product IDs stay stable. Keep exported names unique
between different add-ons. When replacing an old GUID-named export, remove
the old mod folder and matching tag INI; the exported README lists both.
Projects include their artwork and stable IDs. Reopen the same project to
update a released pack so its saved labels retain their IDs. Different
optional releases should use separate projects. An all-in-one download can
bundle their exported folders and tag INIs unchanged.
Exported add-ons contain artwork, pack definitions, gameplay tags and a small
loader. They require Cleaner Labels 2.2.1 or later and its UE4SS dependencies:
https://www.nexusmods.com/cashcleanersimulator/mods/197
With Label Gun V2 held, press L and find exported sets under Add-ons, or press
B to browse sets. Refill the gun with Blank Label Reels from Supplies.
CUSTOM LABELS
Open Custom labels and choose New custom label. Its name is shown in the
Label Gun V2 picker. Choose a shape, change the fill opacity and adjust the
border. Set fill opacity and border width to zero for artwork and text on
a transparent background.
Choose an image and adjust its size. Add text with an installed Windows font,
colour, size, bold and optional outline. Drag the image or text in the preview
to move it. Shift-drag to grab artwork under text. The arrow keys nudge the
selected layer. Game view previews the 256 x 256 PNG at actual size.
Use Rulers below the preview to show both pixel rulers and centre guides.
Dragged layers snap to each guide independently. Turn Rulers off for free
placement, or use the arrow keys to nudge by a pixel with Rulers on.
Save the project to keep editing its design and source image. Players receive
the rendered PNG, so they do not need the font or the source image.
Group custom and template designs together under Label sets and use the same
Export add-on ZIP button. Cleaner Labels 2.2.1 or later loads both.

REQUIRING A CURRENCY MOD
In Label sets, choose the pack's installed or extracted currency.lua under
ue4ss/Mods. For mods such as CurrencyFramework, the export checks that the
owning mod is enabled and the same definition path exists inside it. Select
each additional required definition from the same mod. You can also enter
only the UE4SS mod folder to require the mod as a whole.
For More Currencies, pick NewCurrencyCore/Currencies/AMD/currency.lua for
an AMD pack. You can also enter NewCurrencyCore and use Detect currency
codes from labels, or enter codes such as AMD, UAH. Its exported packs check
each specified currency's definition and NewCurrency<CODE>_P.pak at startup.
The exported README and manifest list the selected requirements.
Test selection, printing, save and load before publishing any exported pack.
Keep an add-on installed while its labels remain placed in a save.

WINDOW CONTROLS
Drag the top title strip to move; double-click to maximise or restore.
The upper-right buttons minimise, maximise and close. Drag an edge to resize.

DISCORD
Join RebornReaper's server: https://discord.gg/9w5kmZN6mP
The Discord button opens the invite in the installed Discord desktop app.
If its window is minimised, the maker restores it and brings it forward.
If Discord is not installed, it opens the web invite instead.

SOURCE AND CREDITS
https://github.com/RebornReaper85/Reapers-Label-Maker
See LICENSE.md and THIRD-PARTY-NOTICES.md for terms and game credits.

NATIVE BANKNOTE SOURCES
Native Game Note Atlases contains 14 colour-ready base-game note atlases
for USD, GBP, EUR and JPY, with their denomination band colours recorded
in notes.json. Keep this folder beside the executable. Build cash artwork
lets you choose a project note, a native note, import a currency ZIP, or
choose an original banknote image. Exported finished label PNGs are for
Replace artwork, not for building note faces.
Single-denomination cash blocks offer loose and wrapped designs.

Native atlas copies retain the original note fronts and backs. Their bottom
band panels are prepared with the game material colours for the Maker; raw
game atlases store shader masks there instead of the final coloured bands.
