"""Re-cuts the player sprite sheets from Assets/Art/Player/Spearwoman-Sheet_NOSPEAR.psd.

Run after editing the PSD:  python Tools/export_player_sheets.py   (from the 'Kinked Fury' folder)
Needs:  pip install pillow numpy psd-tools

Writes only the three PNGs. Their .meta files are left alone, so Unity keeps the same sprite IDs and the
scene's references survive. Layout assumptions (checked below; the script stops if a frame no longer fits):
  - the PSD is a grid of 128x115 cells, with the feet on row 99 of each cell and the body centred on column 55
  - idle = PSD row 1, run = row 3, air = rows 7-9 (3 frames each)
  - output cells are 64x64, feet 3 px above the bottom, body centred (pivot is set by the .meta files)
"""
import numpy as np
from PIL import Image
from psd_tools import PSDImage

PSD = 'Assets/Art/Player/Spearwoman-Sheet_NOSPEAR.psd'
CELL_W, CELL_H = 128, 115
OUT = 64
FEET_Y, BODY_X = 99, 55
SHEETS = {
    'idle': [(0, c) for c in range(8)],
    'run': [(2, c) for c in range(8)],
    'air': [(r, c) for r in (6, 7, 8) for c in range(3)],
}

# Read only the sprite (pixel) layer. Shape layers, such as a solid background colour added to see the art
# against, are ignored, so they never end up in the sheets.
document = PSDImage.open(PSD)
sprite_layer = next(layer for layer in document if layer.kind == 'pixel')
psd = Image.new('RGBA', document.size, (0, 0, 0, 0))
psd.paste(sprite_layer.composite(), (sprite_layer.bbox[0], sprite_layer.bbox[1]))
left, top = BODY_X - OUT // 2, FEET_Y + 3 - OUT
for name, cells in SHEETS.items():
    sheet = Image.new('RGBA', (OUT * len(cells), OUT), (0, 0, 0, 0))
    for i, (row, col) in enumerate(cells):
        cell = psd.crop((col * CELL_W, row * CELL_H, (col + 1) * CELL_W, (row + 1) * CELL_H))
        ys, xs = (np.array(cell)[:, :, 3] > 0).nonzero()
        if len(xs) == 0:
            raise SystemExit(f'{name} frame {i} (PSD row {row + 1}, column {col + 1}) is empty')
        if xs.min() < left or xs.max() >= left + OUT or ys.min() < top or ys.max() >= top + OUT:
            raise SystemExit(f'{name} frame {i} (PSD row {row + 1}, column {col + 1}) does not fit the 64x64 cell')
        sheet.paste(cell.crop((left, top, left + OUT, top + OUT)), (i * OUT, 0))
    sheet.save(f'Assets/Art/Player/spearwoman_{name}_64px.png')
    print('wrote', name, len(cells), 'frames')
