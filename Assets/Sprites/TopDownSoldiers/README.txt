TOP-DOWN SOLDIERS - PIXEL ART PACK
v1.3

Thanks for downloading. Everything here is ready to drop into a game engine.


-------------------------------------------------------------------
WHAT'S NEW IN v1.3
-------------------------------------------------------------------

Shadows for every soldier: two new sheets beside each sprite sheet,
<Name>_Shadow.png (cast shadow) and <Name>_ShadowContact.png (contact
shadow). 1482 new files. The sprites are unchanged, so existing
projects keep working. See SHADOWS below.


-------------------------------------------------------------------
WHAT'S NEW IN v1.2 (everything since v1.1)
-------------------------------------------------------------------

Calmer, smoother Idle / Walking / Fire for all 4 soldiers, in all 8
directions (ClassicSoldier: Idle and Walking, he has no Fire):

  - Each frame is the same character moved by whole pixels: no
    shimmering between frames, planted feet on the walk, gentle
    breathing, a short recoil and a clearer muzzle flash on Fire.
  - RifleSoldier now has a real side view: East and West were copies
    of SouthEast and SouthWest. All 6 RifleSoldier animations (idle,
    walk, fire, hit, hit red, death) are redrawn for East and West.
  - ArmoredSoldier West walk and ClassicSoldier SouthEast / SouthWest
    walk now match their idle drawing.

Drop-in replacement: same file names, frame counts, timing, 64x64 grid
and ground rows as before. Hit, HitRed and Death are unchanged, except
RifleSoldier East and West.

NEW in v1.2 - 4 ARMIES. Every soldier also comes in 3 team colours, so
your game can have two (or four) sides:

  <Soldier>Grey   field grey uniform
  <Soldier>Red    rust red uniform
  <Soldier>Navy   dark navy uniform

  12 new characters (VanguardGrey, VanguardRed, VanguardNavy,
  ArmoredSoldierGrey ... ClassicSoldierNavy), each with the same
  animations, 8 directions, frame counts, timing, 64x64 grid and ground
  row as the original soldier. Only uniform / helmet colours differ.
  Files: <Soldier><Colour><Anim>/<Direction><Soldier><Colour><Anim>.png
  (for example RifleSoldierRedWalking/EastRifleSoldierRedWalking.png).

v1.2 also adds the new ground tiles and ClassicSoldier in 8 directions
(see below).


-------------------------------------------------------------------
WHAT'S INSIDE
-------------------------------------------------------------------

4 characters in 4 team colours (original, Grey, Red, Navy), 8 directions each.

  Vanguard          64x64   idle / walk / fire / hit / hit red / death   all 8 directions
  ArmoredSoldier    64x64   idle / walk / fire / hit / hit red / death   all 8 directions
  RifleSoldier      64x64   idle / walk / fire / hit / hit red / death   all 8 directions
  ClassicSoldier    64x64   idle / walk / hit / hit red / death          all 8 directions
                            (unarmed, so no fire)

NEW in v1.2 - ground tiles (see TILES below):

  StonePathTileset32   NEW, stone path in grass, same 4x4 layout as GrassDirtTileset32
  StoneTile32          NEW, the stone base on its own
  GrassTile32_B / _C / _D   NEW grass variants to mix with GrassTile32
  GrassTile32, DirtTile32, GrassDirtTileset32   redrawn; same names, sizes,
                       layout and edge shapes, so existing maps keep working

NEW in v1.2 - ClassicSoldier, the original soldier in all 8 directions
(40 animations, 192 frames):

  ClassicSoldierIdle     4 frames, loops
  ClassicSoldierWalking  8 frames, loops
  ClassicSoldierHit      hit reaction, white flash   (3 frames)
  ClassicSoldierHitRed   hit reaction, red flash     (3 frames)
  ClassicSoldierDeath    death, last frame = lying body (6 frames)

  Files: ClassicSoldier<Anim>/<Direction>ClassicSoldier<Anim>.png
  (for example ClassicSoldierWalking/NorthEastClassicSoldierWalking.png).

Also new in v1.2 - the original single-direction soldier in SoldiersSimple/
gets hit and death animations (3 animations, 12 frames):

  45DegSoldierHit      white flash   (3 frames)   sheet 168x56
  45DegSoldierHitRed   red flash     (3 frames)   sheet 168x56
  45DegSoldierDeath    death         (6 frames)   sheet 336x56

  NOTE: these three use the 56x56 cell of that soldier's idle sheet, not
  64x64. Slice them at 56 x 56.

Existing animations were improved in place (see WHAT'S NEW IN v1.2 above).

Pack total: 16 characters (4 soldiers x 4 colours) in 8 directions =
736 animations, 3456 frames
(plus the original single-direction soldier).

  Ground           32x32 grass, dirt and stone path tilesets + sample terrain
  SoldiersSimple    the original v0.8 soldier (kept for compatibility)

Every character is on the same 64x64 grid, so one import setting works
for the whole pack (only the SoldiersSimple soldier is 56x56).

Directions are named in full: North, NorthEast, East, SouthEast,
South, SouthWest, West, NorthWest.

Every animation ships twice:
  .png   horizontal sprite sheet - this is what you import
  .gif   preview - for looking at, not for importing
         (Idle / Walk / Fire previews loop; Hit, HitRed and Death
         previews play once and stop)


-------------------------------------------------------------------
FRAME COUNTS AND TIMING
-------------------------------------------------------------------

  Idle    4 frames   190 ms per frame   loops
  Walk    8 frames   100 ms per frame   loops
  Fire    4 frames    80 ms per frame   play once, then return to idle
  Hit     3 frames    80 ms per frame   play once, then return to idle
  HitRed  3 frames    80 ms per frame   play once, then return to idle
  Death   6 frames   110 ms per frame   play once, then hold the last frame

Hit and HitRed are the same animation; HitRed flashes red instead of
white. Use whichever fits your game.

Death: the last frame is the body lying on the ground. Stop on it and
keep showing it.

Sheets are laid out left to right in one row, so sheet width is
(frames x cell size) and height is one cell.

  Walk sheet:  512x64
  Death:       384x64
  Idle/Fire:   256x64
  Hit/HitRed:  192x64


-------------------------------------------------------------------
IMPORTING (Unity)
-------------------------------------------------------------------

Texture Type ......... Sprite (2D and UI)
Sprite Mode .......... Multiple
Pixels Per Unit ...... 64
Mesh Type ............ Full Rect
Filter Mode .......... Point (no filter)
Compression .......... None
Generate Mip Maps .... off
Wrap Mode ............ Clamp

Then Sprite Editor -> Slice -> Grid By Cell Size, 64 x 64,
Pivot: Bottom Center.

IMPORTANT: use Grid By Cell Size, not Automatic. Automatic slicing
trims each sprite to its content, and content bounds shift slightly
between frames (the muzzle flash extends the bounds during fire).
With a fixed cell that doesn't matter. With trimming it becomes
visible jitter.

Godot / GameMaker: same idea - slice on a fixed grid, disable texture
filtering, and anchor to the bottom centre of the cell.


-------------------------------------------------------------------
WHY THE CHARACTER WON'T JUMP BETWEEN STATES
-------------------------------------------------------------------

Within each character and direction, the ground line sits on the same
row in idle, walk and fire. Feet stay planted - a foot that is bearing
weight never moves, in any frame of any animation. So switching
animation state mid-game won't make the sprite pop up or down.


-------------------------------------------------------------------
TILES
-------------------------------------------------------------------

Ground/GrassDirtTileset32.png   128x128 sheet, sixteen 32x32 tiles
Ground/StonePathTileset32.png   128x128 sheet, sixteen 32x32 tiles (NEW in v1.2)

  Both sheets use the same layout (columns 0-3 left to right,
  rows 0-3 top to bottom). In the stone path sheet "dirt" reads "stone":

    row 0:  grass base | dirt base  |  -  | inner corner
    row 1:  corner TL  | edge top   | corner TR | inner corner
    row 2:  edge left  | dirt fill  | edge right| inner corner
    row 3:  corner BL  | edge bottom| corner BR | inner corner

  Rows 1-3, columns 0-2 form the standard 3x3 block for laying dirt
  or stone patches and paths into grass. Column 3 holds the four inner
  corners for concave joins. Both base tiles wrap seamlessly on their own.
  Make stone paths at least 2 tiles wide: the layout has no
  single-tile-wide path piece.

Ground/GrassTile32.png          the grass base on its own
Ground/GrassTile32_B.png        NEW grass variant, darker patches
Ground/GrassTile32_C.png        NEW grass variant with small flowers - use sparingly
Ground/GrassTile32_D.png        NEW grass variant, denser tufts
Ground/DirtTile32.png           the dirt base on its own
Ground/StoneTile32.png          NEW the stone base on its own
Ground/tilesetground.png        256x180 sample terrain, kept as a
                                reference image - it is a picture, not
                                a grid tileset. Use the tilesets above.

  All grass tiles join seamlessly in any order - mix GrassTile32, _B
  and _D freely for a natural field. All tiles are 32x32 with fully
  opaque pixels (the tilesets are transparent only where the layout has
  no tile). Import with Point filter and no compression, like the sprites.

-------------------------------------------------------------------
SHADOWS (new in v1.3)
-------------------------------------------------------------------

Every soldier sheet now has two shadow sheets beside it. They are extra
files: the sprites themselves are unchanged.

  <Name>.png                 the sprite
  <Name>_Shadow.png          CAST shadow - falls to the right (light
                             from the top-left); black at 38 % alpha
  <Name>_ShadowContact.png   CONTACT shadow - a soft dark oval under
                             the feet; #121626 at 47 % alpha with a
                             1 px edge at 24 %

  Example: RifleSoldierWalking/EastRifleSoldierWalking_Shadow.png

Same frames in the same order as the sprite. 741 cast + 741 contact
sheets (every animation, direction and team colour, and SoldiersSimple).
Ground tiles and the old SoldiersPixelArt sheets have no shadow files.
Shadow files have no GIF preview.

CELL AND PIVOT
                   sprite     cast       contact    pivot
  soldiers         64 x 64    96 x 64    64 x 64    Bottom Center
  SoldiersSimple   56 x 56    88 x 56    56 x 56    Bottom Center

  The cast shadow leans to the right, so its cell is WIDER: 16 empty
  columns are added on the left and on the right. Slice it at 96 x 64.
  Bottom Center stays the same point as on the sprite.
  The contact oval stays still during an animation. In Death both
  shadows follow the falling body and end as a thin shadow along the
  lying body.

USING THEM
  Put the shadow at the SAME position as its sprite and show the SAME
  frame number. Draw every shadow above the ground and below every
  unit, so a shadow never covers another sprite. Do not flip or rotate
  a shadow. Use one type per sprite, not both at once.

  Unity: import like the sprites (PPU 64, Point filter, no compression,
    Full Rect), Grid By Cell Size with the SHADOW cell and the pivot
    from the table. Add a child SpriteRenderer at local position 0,0
    on a Sorting Layer between the ground and the units (not inside
    the unit's Sorting Group). Animated sheets: give the shadow the
    same frame index as the sprite (one more sprite track in the clip).
    The default sprite material works; leave the colour white.
  Godot 4: Sprite2D / AnimatedSprite2D with the shadow sheet,
    Hframes = frames, texture filter Nearest, same position and frame
    as the unit, same offset as the sprite; z_index below every unit.

  Lighter or darker: change the shadow sprite's alpha.
  Where two shadows overlap they get darker. To avoid that, draw all
  shadows into one layer and blend that layer once (contact shadows:
  keep the stronger alpha where two meet).

-------------------------------------------------------------------
LICENCE
-------------------------------------------------------------------

✅ Commercial use allowed — use these assets in free or paid games and other projects.
✅ You may modify the assets to fit your project.
✅ Credit is appreciated, but not required.
❌ Do not redistribute, share, or resell the assets themselves, including modified versions, as standalone files, asset packs, or templates.
You may distribute the assets as part of your finished game or project.

-------------------------------------------------------------------
FEEDBACK
-------------------------------------------------------------------

This is an early release and comments genuinely shape the next one.
If something is missing, broken, or awkward to use, please say so on
the itch.io page.

If you build something with these, I'd love to see it.

Made with Pixelorama.
