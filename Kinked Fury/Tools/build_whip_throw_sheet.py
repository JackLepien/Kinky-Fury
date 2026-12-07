"""Builds Assets/Art/Player/spearwoman_whip_64px.png from the AI-generated 8x strip in ArtSource/.

Run from the 'Kinked Fury' folder:  python Tools/build_whip_throw_sheet.py   (needs pillow, numpy)

The generated strip is clean pixel art but had a few animation weaknesses, so this script:
  1. downscales it to 64x64 cells (every art pixel is an exact 8x8 block, so nothing is lost),
  2. redraws frame 1 as a clear wind-up: upper arm out to the side, forearm vertical, fist raised beside the face
     (the generated frame folded the arm into the dress, where it was unreadable),
  3. shears the hips sideways by up to one pixel with the lean, so the body bends instead of the head and
     torso sliding over fixed hips,
  4. lets the hair lag behind the head in the two forward-leaning frames.
Only palette colours from the existing player sheets are used.
"""
import numpy as np
from PIL import Image

SRC = 'ArtSource/spearwoman_whip_throw_8x_transparent.png'
DST = 'Assets/Art/Player/spearwoman_whip_64px.png'
CELL = 64
COLOURS = {  # letter -> colour, all taken from the player sheets' palette
    'A': '4e7ac7', 'F': 'eec39a', 'G': 'd4ad89', 'H': 'b8997b', 'J': '79553d',
    'O': '9c9c9c', 'P': '8f8f8f', 'Q': 'b3b3b3', 'T': '4e4f50', 'X': '303031',
}


def rgba(letter):
    h = COLOURS[letter]
    return [int(h[i:i + 2], 16) for i in (0, 2, 4)] + [255]


big = np.array(Image.open(SRC).convert('RGBA'))
h, w = big.shape[:2]
blocks = big.reshape(h // 8, 8, w // 8, 8, 4)
assert (blocks == blocks[:, :1, :, :1]).all(), 'source is not on an exact 8x8 pixel grid'
strip = blocks[:, 0, :, 0].copy()          # 64 x 384
frames = [strip[:, i * CELL:(i + 1) * CELL].copy() for i in range(6)]


def put(frame, pixels):
    """pixels: {(x, y): letter}"""
    for (x, y), letter in pixels.items():
        frame[y, x] = rgba(letter)


# 2. Wind-up (frame 1). Remove the folded arm, then draw the cocked one.
f = frames[0]
arm_letters = {tuple(rgba(c)) for c in 'HTXP'}
for y in range(28, 35):
    for x in range(34, 42):
        if tuple(f[y, x]) in arm_letters:
            f[y, x] = [0, 0, 0, 0]
for y in range(28, 35):                      # skin shading right of the torso edge belongs to the old arm too
    for x in range(36, 42):
        if tuple(f[y, x]) == tuple(rgba('G')):
            f[y, x] = [0, 0, 0, 0]
for y in range(29, 32):                      # keep the torso's right edge solid where the old arm was removed
    for x in (34, 35):
        if f[y, x, 3] == 0:
            f[y, x] = rgba('A')
cocked = {}
for y, (sleeve, skin) in zip((28, 29, 30), (('QQ', 'GG'), ('OO', 'HH'), ('PP', 'HH'))):
    for i, c in enumerate(sleeve + skin):    # upper arm, x 35..38: grey sleeve then bare arm
        cocked[(35 + i, y)] = c
for y in range(24, 31):                      # forearm glove, x 39..41, rising to the fist
    for x, c in zip((39, 40, 41), 'TTX'):
        cocked[(x, y)] = c
for y, row in zip((21, 22, 23), ('FFG', 'FFG', 'GGG')):   # fist
    for x, c in zip((39, 40, 41), row):
        cocked[(x, y)] = c
put(f, cocked)

# 3. Hip shear: hips follow the lean by one pixel (rows 39-48 are the skirt/hips; legs stay planted).
HIP_SHIFT = {0: -1, 2: 1, 3: 1}
for i, dx in HIP_SHIFT.items():
    f = frames[i]
    band = f[39:49].copy()
    f[39:49] = 0
    if dx > 0:
        f[39:49, dx:] = band[:, :-dx]
    else:
        f[39:49, :dx] = band[:, -dx:]

# 4. Hair lag in the two forward-leaning frames (frames 3 and 4): a wisp trailing behind the head.
put(frames[2], {(29, 24): 'J', (28, 25): 'J', (29, 26): 'J'})
put(frames[3], {(30, 24): 'J', (29, 25): 'J', (28, 25): 'J', (29, 26): 'J', (30, 26): 'J'})

out = np.concatenate(frames, axis=1)
Image.fromarray(out).save(DST)
print('wrote', DST, out.shape)
