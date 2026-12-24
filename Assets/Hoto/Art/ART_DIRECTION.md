# HOTO / Coastal home visual direction

Original procedural pixel illustrations, authored for this project. No Wild n Chill artwork,
logos, fonts, screenshots or extracted assets are included. The reference informs the emphasis
on quiet wilderness, earthy material colours, natural silhouettes and a restrained interface.

## Rules

- Playable character override (October 2026): crisp near-black outlines, warm skin
  ramps, flat color clusters and bright hair highlights. The boy and girl have large
  sparkling eyes, oversized heads and short legs. Mom and the NPCs now use the
  supplied family/shopkeeper artwork, with cleaned transparent edges.
- `Tools/Character-Art.py` owns the procedural child fallback and is loaded by the
  main generator. It overrides only the hidden modular child fallback. `Tools/Character-Sheet-Art.py`
  composes all visible menu children and head-only HUD portraits from the supplied sheet.

- A warm coastal woodland: sage, moss, weathered cedar, sandy ochre and cream.
- Approximately 48–50 authored pixels per world unit. Point sampling, no texture compression,
  no mipmaps. The HUD stays at native resolution with TextMeshPro.
- Lit edges face upward/left. Deep olive shadows replace black outlines.
- Surface detail describes wood grain, shingles, stone and leaves; it does not obscure paths.
- Feet define collision and sorting. Replace artwork below an entity's Visual child.
- No persistent interaction labels above every object. A selected foot marker and the HUD's
  single contextual E prompt communicate the available interaction.

## Assets and regeneration

`Tools/SourceArt/FamilyNPC` preserves the supplied family and resident atlases.
`Tools/Prepare-Family-NPC-Art.py` uses the updated adult atlas for the clinic's
eight idle and eight talking frames, and the banker atlas for six idle and six
talking frames. Run `python Tools/Prepare-Family-NPC-Art.py --updated-npcs-only`
to refresh those two characters. The full coastal generator runs the family and
resident preparation automatically. Preparation requires Pillow and NumPy.
`HotoArtImporter` applies the Coastal texture settings when Unity imports the
finished frames. Each PNG supplies one complete runtime texture to `Sprite.Create`.

The supplied boy/girl animation sheet replaces visible procedural child art throughout
gameplay, title backgrounds, character cards, victory illustrations and HUD portraits.
Its editable preparation pipeline is `Tools/Prepare-Character-Sheet.py`; the prepared
atlas lives in `Resources/Characters`, with 80 frames and common foot pivots. Import
through `Tools/Import-Character-Sheet.cs` in the connected Unity Editor. The coastal
generator reads this atlas to regenerate menu art and portraits without redrawing the children. See `Deliverables/PreparedCharacters/README.md`
for the frame contract, previews, and verification evidence.

`Tools/Generate-Coastal-Art.py` generates 78 RGBA PNG illustrations using only
Python's standard library, fixed palettes and deterministic seeds. Run it from any directory.
It overwrites these generated PNGs, so change the generator before regenerating edited art.
`HotoArtImporter` applies the import settings inside Unity. `ProceduralArt.Art` caches sprites.

House stages use structural progression, authored in `Tools/Building-Art.py`:
a smaller sagging cottage with missing shingles and boarded windows; a taller,
broader repaired cedar home with a complete clay roof, working windows and lamp;
then a finished cream home with a high slate roof, large dormer, covered veranda,
rails, paired lamps and flowering vines. The door threshold stays fixed. Chimney
smoke follows each stage's chimney height.

Town businesses have different silhouettes and working materials: an open striped
produce canopy with fruit, bread and a fish hamper; a pale plaster clinic with a
hipped green roof, arched glass, medicine shelves, herbs and a medical chest; and a
timber workshop with a balanced closed cedar gable, shaded return wall,
recessed tool hatch, projecting joiner's counter, continuous plinth and lumber. The
business stock uses dedicated artwork layers or foot-anchored props. Generic duplicated crates
and barrels have been removed from the shop roots. Resident/roof/counter layering,
side hours signs, interaction anchors and physical footprints remain in use.
Market foreground art contains only posts, fabric and its plaque; the green rear
cloth and shelves stay behind the resident. The owner sits at height 1.30 with a
lower counter and no central scale bar or diagonal braces. Clinic and workshop
frontages are continuous building walls beneath service/work ledges, without
cabinet doors, drawers, handles or inset furniture panels. The latest combined
geometry and pose checks are `python Tools/Verify-Storefront-Cleanup.py`.

The market's detailed pass is authored in `Tools/Market-Art.py`: terracotta/cream
cloth has folds, weave, seam highlights and a stitched hem; the name board bolts
directly to the front valance. No interior roof spars, sign suspension cords or
single-rope hanging food remain. Wicker fruit trays sit directly on supported
rear shelves and safely inside the counter top plane. A ground-supported bread
hamper and recessed fish/ice box draw their front rims over the contents. The
counter front uses continuous cedar boards, grain, knots and nails instead of
cabinet insets or a middle rail. The separate `market_hours` illustration carries
matching materials and a centred produce emblem; hours remain live world text.
The market bunting connects its post to the clinic eave and stays behind the roof. Regenerate
only these four market textures with `python Tools/Generate-Coastal-Art.py
--market-only` and check them with `python Tools/Verify-Market-Art.py`.

The clinic's detailed pass is authored in `Tools/Clinic-Art.py`. Warm lime plaster,
plain corner bands and stone footing, lapped green slate, reflective arched glass
and painted timber retain its apothecary identity. Plaster gaps separate the
windows from the corners and service opening. The clinic uses a straight-on,
centred facade with equal left/right margins and no receding side-wall plane.
Blue-green corner lines continue through both illustration layers down to the
ground. A low two-course masonry base gives the lower wall architectural detail.
Two framed wall cabinets have
continuous uprights, shelf brackets and eight labelled bottles seated directly
on the shelves. The roof has no clinic sign, and the centred name plaque contains
only the clinic name. Every remaining medical symbol is flat and has equal arms,
including the plaster frontage, enamel hours board and medical chest. The pot
and chest are separate solid objects at ground depth with foot-aligned contact
shadows; leaves join their stems and their feet reach the source image bottom.
The `clinic_hours` board keeps its lower panel clear for live operating-hours
text. Regenerate the six clinic textures with
`python Tools/Generate-Coastal-Art.py --clinic-only`.
Check the current clinic layout, text-only plaque, trim continuity, base and pose
clearance with `python Tools/Verify-Clinic-Symmetry.py`.

The workshop's detailed pass is authored in `Tools/Workshop-Art.py`. Cedar grain,
knots, lapped shakes, a shaded return wall, filled gable and stone footing support
the workshop's balanced silhouette. A single clipped roof mask gives matched
slopes, eaves and tidy trim; return-wall strokes stay beneath it. The hammer, chisel and handled
saw hang from individual iron pegs on bolted wall boards. Standing lumber rests
in a retaining rack; the bound board bundle rests on pallet feet. A hand plane
and chisel tray meet the projecting work ledge above continuous timber cladding
and a solid plinth. A bolted gable nameplate matches the cedar frame. Two large,
flat, distinct hammer-and-saw symbols identify the frontage and hours board.
The hours board hangs from two
iron links on its own grounded timber frame and reserves a pale text field for
the live status. The carpenter sits at height 1.49, clear of the actual header in
all idle/talking poses. Regenerate only these four workshop textures with
`python Tools/Generate-Coastal-Art.py --workshop-only`.

Both bunting strands fit the source rope-end texels to explicit building
attachment points, including the height difference between eaves. Runtime
verification measures those endpoints against the fasteners; source checks also
confirm each fastener sits on opaque building structure. Run
`python Tools/Verify-Storefront-Cleanup.py` for current symbol symmetry, window
clearance, roof outline, pose clearance and unchanged unrelated PNG checks.

Regenerate all building layers and business hours boards with
`python Tools/Generate-Coastal-Art.py --buildings-only`, then run
`python Tools/Refresh-Character-Presentation.py` to carry the new houses into the
title and endings while reusing the current character and environment sources.
The complete coastal generator installs the same building module automatically.
Both playable appearances use the approved 80-frame sheet with aligned foot pivots and the existing physics.
Mom retains the breathing animation; the interior includes a timber room, rug and new furniture.

## Scope

`Tools/Tree-Art.py` owns the two coastal oak variants. Their bark has rounded
light and shade, broken vertical plates and furrows, branch collars,
root buttresses, restrained lichen and moss. Root tips meet a compact earth patch;
the crowns restore the rounded silhouettes from the saved pre-angular tree
version. The current leaf texture and palette are fitted inside those smooth
profiles. Warped, connected bough surfaces receive
coherent upper-left lighting, with warmer lit crests, cooler undersides and cast
shadows between overlapping foliage. Fine surface variation and directional
leaf sprays break up the lighting while keeping the larger forms legible.
The trunks have solid textured bark; the former dark oval cavities are
removed. Both variants are distributed
through the woodland and retain the cottage tree/fence order. Regenerate with
`python Tools/Generate-Coastal-Art.py --trees-only`, then run
`python Tools/Refresh-Character-Presentation.py` so the title, character cards
and ending illustrations use the same trees. Runtime feet and gathering anchors
are independent of their bark and roots.

`Tools/Landscape-Art.py` owns `world_landscape`, one continuous 64-unit panorama
for the ocean, curved coastal headlands, gradually thickening woodland and the
distant home mountain range. It replaces the two repeated landscape tiles and
the separate hard-edged beach rectangle in the outdoor scene. Two pale distant
peaks rise above the upgraded cottage. The same mountain range appears in menu
illustrations through dedicated source crops. Regenerate the backdrop with
`python Tools/Generate-Coastal-Art.py --landscape-only`, then refresh the menu
presentation. Walking bounds, shore props, fish/wood anchors and the foreground
sand/path remain independent of the background.

Beach stores and woodland timber are authored in `Tools/Environment-Props-Art.py`.
The open workboat has a weathered teal, lapped-plank hull, recessed floorboards,
fitted transverse seats, rowlocks and a complete stowed oar. The cask uses curved
staves, three riveted iron hoops and an inset, planked closed head with a bung.
The shipping crate shows its lid and return side, board gaps, nailed cleats,
carry recess and a shipping mark. Three silver-green fish sit inside a shaded,
woven reed hamper, behind its near braided rim. The forest pile contains six
overlapping, bark-textured cylinders with elliptical cut ends, growth rings,
radial cracks and bark chips. Its three lower logs share one source contact
line at y=72.5, fitted to the world foot independently of transparent margins.
A compact compressed-earth patch and tight shading touch those lower cut ends.
Solid feet and gathering anchors
remain independent of the art. Regenerate only these five illustrations with
`python Tools/Generate-Coastal-Art.py --environment-props-only`.

`Tools/Garden-Art.py` draws the cedar rest bench and two weathered fence variants.
The bench has three bevelled back boards, a receding slatted seat, four joined
legs, supported armrests and an open underside. Its front soles meet source
y=100.5 and the actual world foot. Both garden fences have five chamfered posts,
two rails with top planes, grain, knots and pegs at their joints. Source y=100.5
fits their post feet to garden ground. Shorter, spaced ferns leave the lower
rails visible.
The two nearby cottage trees draw in front of the garden fence rails; the cottage,
bench and short foreground planting retain their own depth above that backdrop.
Run `python Tools/Generate-Coastal-Art.py --garden-only` to
regenerate these three garden images and the grounded timber pile; run
`python Tools/Verify-Garden-Grounding.py` for source contacts and unchanged-art
checks. Bench rest interaction, foot sorting and outdoor routes remain in use.

The house, surrounding landscape, children, Mom, interior, HUD, town and beach share this style.
Town buildings have separate back, resident and counter layers: market/merchant, clinic/healer,
and workshop/carpenter. Residents breathe and blink on the existing animation clock. Cobbles,
crates, casks, plants, bunting and physical shop plaques establish the village.
The beach includes a distant sea/headland, shell sand, a rope-bound pier, a rowboat, catch hamper,
shore stones and gently moving foam. Foot anchors, collisions, action roles and quotas are preserved.
All new ambient animations freeze with the existing pause/modal/terminal rules. Route signs now
use illustrated wood. Remaining simple geometry is used for shadows, collision-free highlights,
small structural details and action effects, rather than the town NPCs and principal beach props.
Menus share the parchment palette. This is original procedural art, not a claim of matching the
production detail of the commercial reference.

## Illustrated menus

The main menu uses a dedicated cottage illustration, so its framing does not depend on the current
campaign location. Portrait cards show the same boy/girl art as gameplay. Pause is a household
journal with a tea/lantern still life and a snapshot of the paused run. Endings use a bright family
vignette for victory (with the chosen child) and a quiet blue cottage for permanent defeat.
Parchment pages, olive ink, sage buttons, pressed-leaf details and shared margins connect the screens.
Background images preserve their aspect and crop to fill; interactive cards stay within all tested
desktop sizes. Decorations do not receive pointer raycasts. The underlying HUD is hidden during
pause/help. Existing button names and controller callbacks are preserved.

The generator composes its own in-memory procedural drawings into seven new menu illustrations.
No image editor, downloaded art or third-party Python dependency is required.
