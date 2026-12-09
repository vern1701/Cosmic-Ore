SCI-FI LASER BEAMS
Animated 2D VFX for Games
Version 1.0 | Dolkyns

CONTENTS

Six horizontal beam styles with six color palettes each, for a total
of 36 animated variants.

- 1,728 individually numbered transparent PNG frames
- 36 animated GIF previews, one per variant
- 48 frames per variant at 30 FPS, for a 1.6-second seamless loop
- 512 x 512 px canvas with 8-bit RGBA color

BEAM STYLES AND PALETTES

Pulse Beam
  Cyan, Red, Green, Violet, Cyan + Violet, Orange + Red

Helix Beam
  Cyan + Violet, Cyan, Red, Green, Violet, Orange + Red

Intertwined Beam
  Cyan + Amber, Crimson + Ice, Emerald + Violet, Cobalt + Magenta,
  Mint + Gold, Lime + Pink

Filament Beam
  Mint, Cobalt, Crimson, Amber, Violet, Silver

Rift Beam
  Ice Blue, Emerald, Crimson, Gold, Violet, Magenta + Gold

Electric Discharge
  Ion Blue, Jade, Crimson, Amber, Violet, Cyan + Lime

FILES

Each beam folder contains one subfolder per palette.

<beam>/<palette>/frames_512/   Numbered PNG sequence, 0001 to 0048
<beam>/<palette>/previews/     Animated GIF on a dark background

Example frame path
  pulse_beam/cyan/frames_512/pulse_beam_cyan_0001.png

The full source collection contains 36 editable scenes in
"Blender Files/", one .blend per variant. The scenes use Eevee
and a fixed orthographic camera. The cover, gallery GIFs, banner
and page background are separate presentation graphics.

PLAYBACK AND PLACEMENT

- Import the PNGs in numerical order and loop them at 30 FPS. In
  GameMaker, load the files as subimages of a single sprite.
- Set the sprite origin to the canvas center at (256, 256) and keep
  the full square canvas for consistent positioning between frames.
- The beams are horizontal and face right. Rotate the sprite about
  its center to aim it in another direction.
- Use normal alpha blending with the PNG frames to preserve the glow
  on your own background. The GIFs are presentation previews.

LICENSE

Use and modification in personal and commercial projects are permitted.
Credit is optional. Standalone redistribution and resale are prohibited.
See LICENSE.txt for the full terms.
