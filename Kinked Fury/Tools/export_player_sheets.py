"""Re-cuts the player sprite sheets from Assets/Art/Player/Spearwoman-Sheet_NOSPEAR.psd.

Run after editing the PSD:  python Tools/export_player_sheets.py [sheet ...]   (from the 'Kinked Fury' folder)
With no names it re-cuts every sheet; with names (idle, run, air, hurt, death) only those, leaving the others as they are.
Needs:  pip install pillow numpy psd-tools

Writes only the PNGs. Their .meta files are left alone, so Unity keeps the same sprite IDs and the
scene's references survive. Layout assumptions (checked below; the script stops if a frame no longer fits):
  - the PSD is a grid of 128x115 cells, with the feet on row 99 of each cell and the body centred on column 55
  - idle = PSD row 1, run = row 3, air = rows 7-9 (3 frames each), hurt = row 24 (4 frames), death = row 25 (9 frames)
  - output cells are 64x64, feet 3 px above the bottom, body centred (pivot is set by the .meta files)
  - the death sheet uses wider 96x64 cells starting at the PSD cell's left edge, because the character falls backwards
    and lies further left than the body centre; its pivot is on the body column (55 / 96), set in PlayerSpriteSheets.cs
"""
import sys
import numpy as np
from PIL import Image
from psd_tools import PSDImage

PSD = 'Assets/Art/Player/Spearwoman-Sheet_NOSPEAR.psd'
CELL_W, CELL_H = 128, 115
OUT = 64
FEET_Y, BODY_X = 99, 55
# name: (cells as (row, column), output cell width, output file name, left edge of the crop inside the PSD cell)
SHEETS = {
    'idle': ([(0, c) for c in range(8)], OUT, 'spearwoman_idle_64px', BODY_X - OUT // 2),
    'run': ([(2, c) for c in range(8)], OUT, 'spearwoman_run_64px', BODY_X - OUT // 2),
    'air': ([(r, c) for r in (6, 7, 8) for c in range(3)], OUT, 'spearwoman_air_64px', BODY_X - OUT // 2),
    'hurt': ([(23, c) for c in range(4)], OUT, 'spearwoman_hurt_64px', BODY_X - OUT // 2),
    'death': ([(24, c) for c in range(9)], 96, 'spearwoman_death_96x64', 0),
}
wanted = sys.argv[1:] or list(SHEETS)
unknown = [name for name in wanted if name not in SHEETS]
if unknown:
    raise SystemExit(f'unknown sheet(s) {unknown}; choose from {list(SHEETS)}')

# Read only the sprite (pixel) layer. Shape layers, such as a solid background colour added to see the art
# against, are ignored, so they never end up in the sheets.
document = PSDImage.open(PSD)
sprite_layer = next(layer for layer in document if layer.kind == 'pixel')
psd = Image.new('RGBA', document.size, (0, 0, 0, 0))
psd.paste(sprite_layer.composite(), (sprite_layer.bbox[0], sprite_layer.bbox[1]))
top = FEET_Y + 3 - OUT
for name in wanted:
    cells, width, file_name, left = SHEETS[name]
    sheet = Image.new('RGBA', (width * len(cells), OUT), (0, 0, 0, 0))
    for i, (row, col) in enumerate(cells):
        cell = psd.crop((col * CELL_W, row * CELL_H, (col + 1) * CELL_W, (row + 1) * CELL_H))
        ys, xs = (np.array(cell)[:, :, 3] > 0).nonzero()
        if len(xs) == 0:
            raise SystemExit(f'{name} frame {i} (PSD row {row + 1}, column {col + 1}) is empty')
        if xs.min() < left or xs.max() >= left + width or ys.min() < top or ys.max() >= top + OUT:
            raise SystemExit(f'{name} frame {i} (PSD row {row + 1}, column {col + 1}) does not fit the {width}x{OUT} cell')
        sheet.paste(cell.crop((left, top, left + width, top + OUT)), (i * width, 0))
    sheet.save(f'Assets/Art/Player/{file_name}.png')
    print('wrote', name, len(cells), 'frames')
