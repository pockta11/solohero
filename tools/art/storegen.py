"""Store images from the game's own art (launch plan P0-6): the feature graphics of ONE store (1024 x 578, D-187) and
Google Play (1024 x 500, D-189), without alpha, and the screenshots at the size ONE store takes (720 x 1280, at most 1 MB
each).

Meadow parallax layers and floor, the knight hero with a pet facing a goblin wave and the demon knight boss, the
title logo and a tagline in the game font. The ink-cel sheets (D-168) carry 3 texels per art pixel, so sprites are
scaled by <art scale> / 3 with Lanczos sampling.

The screenshots taken from the game (store/screenshots/phone-*.png, 1080 x 1920) are what Google Play gets; the copies
for ONE store go to store/screenshots/onestore/.

    python tools/art/storegen.py            -> _bmad-output/implementation-artifacts/store/feature-graphic-1024x578.png
                                               _bmad-output/implementation-artifacts/store/screenshots/onestore/phone-*.png
                                               _bmad-output/implementation-artifacts/store/google-play/feature-graphic-1024x500.png
    python tools/art/storegen.py out.png    -> a preview of ONE store's feature graphic elsewhere
"""
import glob
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
ART = os.path.join(ROOT, 'Assets', 'SoloHero', 'Art')
STORE = os.path.join(ROOT, '_bmad-output', 'implementation-artifacts', 'store')
FONT = os.path.join(ART, 'Fonts', 'SoloHeroJua.ttf')
W = 1024
# ground = y of the characters' feet, pet = the pet's height above it. The law asks for the odds line where the gems of the
# summons are sold (store/content-rating.md, "확률 공시"); nothing is sold on Google Play (D-189).
ONE_STORE = dict(out=os.path.join(STORE, 'feature-graphic-1024x578.png'), height=578, ground=496, logo=62, pet=120, odds=True)
GOOGLE_PLAY = dict(out=os.path.join(STORE, 'google-play', 'feature-graphic-1024x500.png'), height=500, ground=430, logo=46, pet=52, odds=False)
SHOT = (720, 1280)
SHOT_MAX_BYTES = 1000 * 1000  # the store takes up to 1 MB
TEXELS = 3  # texels per art pixel in the HD character, map and floor sheets


def frame(sheet, index, count):
    """Frame <index> of a horizontal strip with <count> frames."""
    img = Image.open(os.path.join(ART, sheet)).convert('RGBA')
    w = img.width // count
    return img.crop((index * w, 0, (index + 1) * w, img.height))


def trim(img):
    box = img.getbbox()
    return img.crop(box) if box else img


def scaled(img, k):
    """<img> at <k> times its art-pixel size."""
    f = k / float(TEXELS)
    return img.resize((max(1, round(img.width * f)), max(1, round(img.height * f))), Image.LANCZOS)


def mirrored(img):
    return img.transpose(Image.FLIP_LEFT_RIGHT)


def place(canvas, sprite, cx, feet):
    """Paste <sprite> centred on x = <cx> with its bottom edge on y = <feet>."""
    canvas.alpha_composite(sprite, (int(cx - sprite.width / 2), int(feet - sprite.height)))


def shadow(canvas, cx, feet, width):
    blob = Image.new('RGBA', (width, max(6, width // 5)), (0, 0, 0, 0))
    ImageDraw.Draw(blob).ellipse((0, 0, blob.width - 1, blob.height - 1), fill=(20, 30, 20, 90))
    canvas.alpha_composite(blob, (int(cx - width / 2), int(feet - blob.height / 2)))


def background(height, ground):
    canvas = Image.new('RGBA', (W, height), (0, 0, 0, 255))
    theme = os.path.join(ART, 'Backgrounds', 'Ch1_Meadow')
    for i in range(5):
        layer = scaled(Image.open(os.path.join(theme, 'layer_%d.png' % i)).convert('RGBA'), 2)
        # The layers are 320 px tall art drawn for the top of the battle view; lift them so the horizon meets the floor.
        top = ground - layer.height + 70
        for x in range(0, W, layer.width):
            canvas.alpha_composite(layer, (x, top))
    floor = scaled(Image.open(os.path.join(ART, 'Tiles', 'floor_1.png')).convert('RGBA'), 2)
    for x in range(0, W, floor.width):
        canvas.alpha_composite(floor, (x, ground - 46))
    return canvas


def outlined_text(draw, xy, text, font, fill, outline, width):
    x, y = xy
    for dx in range(-width, width + 1):
        for dy in range(-width, width + 1):
            if dx * dx + dy * dy <= width * width:
                draw.text((x + dx, y + dy), text, font=font, fill=outline)
    draw.text((x, y), text, font=font, fill=fill)


def feature_graphic(out, height, ground, logo, pet, odds):
    canvas = background(height, ground)

    # A soft light fading to the right keeps the logo readable over the sky.
    veil = Image.new('RGBA', (W, height), (0, 0, 0, 0))
    veil_draw = ImageDraw.Draw(veil)
    for x in range(0, 640):
        veil_draw.line((x, 0, x, height), fill=(255, 255, 255, int(70 * (1 - x / 640.0) ** 1.5)))
    canvas.alpha_composite(veil)

    boss = trim(frame('Bosses/demonknight_idle_12.png', 2, 12))
    goblin = trim(frame('Enemies/goblin_run_12.png', 3, 12))
    goblin_b = trim(frame('Enemies/goblin_run_12.png', 8, 12))
    hero = trim(frame('Hero/knight5_idle_12.png', 0, 12))
    phoenix = trim(frame('Pets/petphoenix_idle_12.png', 0, 12))

    shadow(canvas, 905, ground, 190)
    place(canvas, scaled(boss, 3), 905, ground + 4)
    for cx, sprite in ((760, goblin), (820, goblin_b), (700, goblin_b)):
        shadow(canvas, cx, ground, 70)
        place(canvas, scaled(sprite, 3), cx, ground + 2)
    shadow(canvas, 590, ground, 120)
    place(canvas, scaled(hero, 4), 590, ground + 4)
    place(canvas, scaled(phoenix, 3), 470, ground - pet)

    title = Image.open(os.path.join(ART, 'UI', 'Hd', 'hd_logo.png')).convert('RGBA')
    title = title.resize((int(title.width * 0.62), int(title.height * 0.62)), Image.LANCZOS)
    canvas.alpha_composite(title, (28, logo))

    draw = ImageDraw.Draw(canvas)
    font = ImageFont.truetype(FONT, 40)
    outlined_text(draw, (44, logo + title.height + 10), '손 놓아도 강해지는 나만의 영웅', font, (255, 255, 255, 255), (40, 26, 60, 255), 3)
    if odds:
        small = ImageFont.truetype(FONT, 20)
        outlined_text(draw, (24, height - 38), '확률형 아이템(캡슐형) 포함', small, (255, 255, 255, 255), (40, 26, 60, 255), 2)

    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    canvas.convert('RGB').save(out)
    print('feature graphic ->', out)


def screenshots():
    out = os.path.join(STORE, 'screenshots', 'onestore')
    os.makedirs(out, exist_ok=True)
    for path in sorted(glob.glob(os.path.join(STORE, 'screenshots', 'phone-*.png'))):
        img = Image.open(path).convert('RGB')
        if img.width * SHOT[1] != img.height * SHOT[0]:
            raise SystemExit('%s is %d x %d, not 9:16' % (path, img.width, img.height))
        target = os.path.join(out, os.path.basename(path))
        img.resize(SHOT, Image.LANCZOS).save(target, optimize=True)
        size = os.path.getsize(target)
        if size > SHOT_MAX_BYTES:
            raise SystemExit('%s is %d bytes, over the limit' % (target, size))
        print('screenshot ->', target, '%d KB' % (size // 1000))


if __name__ == '__main__':
    if len(sys.argv) > 1:
        feature_graphic(**dict(ONE_STORE, out=sys.argv[1]))
    else:
        feature_graphic(**ONE_STORE)
        feature_graphic(**GOOGLE_PLAY)
        screenshots()
