"""Generate unique 32x32 monster sprites into PathfinderQuest/Assets/Source/Images/Tiles/placeholder-tiles.

Run from the repository root:
    python Tools/generate-monster-sprites.py
Then regenerate atlases with:
    Tools\\generate-atlases.bat
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "PathfinderQuest" / "Assets" / "Source" / "Images" / "Tiles" / "placeholder-tiles"

SHADOW = "#151a30"
SHADOW_LIGHT = "#202744"
WHITE = "#e8e4d4"
BONE = "#d8cfae"
DARK = "#20233a"
GOLD = "#e8b94a"
SILVER = "#b9c2cf"
BROWN = "#7a5638"
LEATHER = "#8a5a35"
BLACK = "#11131f"


def R(d, x, y, w, h, c):
    d.rectangle((x, y, x + w - 1, y + h - 1), fill=c)


def shadow(d, w=18):
    R(d, (32 - w) // 2, 29, w, 2, SHADOW)
    R(d, (32 - w) // 2 + 2, 30, w - 4, 1, SHADOW_LIGHT)


def eyes(d, x1, x2, y, color, size=2):
    R(d, x1, y, size, size, color)
    R(d, x2, y, size, size, color)


def draw_weapon(d, kind, size, color, accent):
    if kind == "none":
        return
    if size == "small":
        wx, top, bot = 24, 8, 25
    elif size == "normal":
        wx, top, bot = 26, 6, 25
    elif size == "dwarf":
        wx, top, bot = 25, 7, 25
    elif size == "big":
        wx, top, bot = 27, 4, 26
    else:
        wx, top, bot = 28, 4, 27

    if kind == "sword":
        R(d, wx, top + 2, 2, 12, color)
        R(d, wx, top + 2, 1, 12, WHITE)
        R(d, wx - 2, top + 14, 6, 2, accent)
        R(d, wx, top + 16, 2, 4, BROWN)
    elif kind == "dagger":
        R(d, wx, top + 10, 2, 7, color)
        R(d, wx, top + 10, 1, 7, WHITE)
        R(d, wx - 2, top + 17, 5, 1, accent)
        R(d, wx, top + 18, 2, 3, BROWN)
    elif kind == "scimitar":
        for i in range(6):
            R(d, wx - 2 + (5 - i) // 2, top + i * 2, 3, 2, color)
            if i < 4:
                R(d, wx - 1 + (5 - i) // 2, top + i * 2, 1, 2, WHITE)
        R(d, wx - 3, top + 12, 4, 2, accent)
        R(d, wx - 3, top + 14, 2, 4, BROWN)
    elif kind == "axe":
        R(d, wx, top + 4, 2, 18, BROWN)
        R(d, wx - 4, top + 4, 5, 6, color)
        R(d, wx - 4, top + 4, 1, 6, WHITE)
        R(d, wx - 4, top + 8, 4, 2, color)
    elif kind == "greataxe":
        R(d, wx - 1, top + 2, 3, 22, BROWN)
        R(d, wx - 7, top + 3, 8, 9, color)
        R(d, wx - 7, top + 3, 2, 9, WHITE)
        R(d, wx - 7, top + 9, 7, 3, color)
        R(d, wx - 3, top + 12, 3, 3, accent)
    elif kind == "club":
        R(d, wx, top + 6, 3, 16, BROWN)
        R(d, wx - 2, top + 2, 7, 7, "#6b4a30")
        R(d, wx - 1, top + 1, 5, 2, "#8a6240")
        R(d, wx + 1, top + 5, 2, 2, accent)
    elif kind == "maul":
        R(d, wx, top + 5, 3, 19, BROWN)
        R(d, wx - 4, top + 1, 9, 7, color)
        R(d, wx - 4, top + 1, 9, 2, WHITE)
        R(d, wx, top + 7, 2, 2, accent)
    elif kind == "spear":
        R(d, wx, top + 6, 2, 20, BROWN)
        R(d, wx - 1, top + 2, 4, 4, color)
        R(d, wx, top, 2, 3, WHITE)
    elif kind == "bow":
        R(d, wx, top + 4, 2, 14, BROWN)
        R(d, wx - 2, top + 2, 2, 3, BROWN)
        R(d, wx - 2, top + 17, 2, 3, BROWN)
        R(d, wx + 2, top + 2, 1, 18, WHITE)
        R(d, wx - 5, top + 9, 7, 1, accent)
        R(d, wx - 6, top + 8, 2, 3, color)
    elif kind == "staff":
        R(d, wx, top + 4, 2, 21, BROWN)
        R(d, wx - 1, top + 1, 4, 4, color)
        R(d, wx, top, 2, 2, WHITE)


def head_basics(d, hx, hy, hw, skin, eye_color, head, beard=None, helmet=None, hood=None,
                crown=False, horns=False, ears=False, tusks=False, skull=False, hair=None):
    if hood is not None:
        R(d, hx - 2, hy - 2, hw + 4, 6, hood)
        R(d, hx - 2, hy + 2, 2, 8, hood)
        R(d, hx + hw, hy + 2, 2, 8, hood)
        R(d, hx, hy, hw, 8, BLACK)
    elif skull:
        R(d, hx + 1, hy, hw - 2, 8, BONE)
        R(d, hx, hy + 2, hw, 6, BONE)
        R(d, hx + 2, hy + 3, 2, 2, BLACK)
        R(d, hx + hw - 4, hy + 3, 2, 2, BLACK)
        R(d, hx + hw // 2 - 1, hy + 5, 2, 1, BLACK)
        for tx in (hx + 2, hx + 5, hx + hw - 5, hx + hw - 2):
            R(d, tx, hy + 7, 1, 1, BLACK)
    else:
        R(d, hx, hy, hw, 9, skin)
        R(d, hx - 1, hy + 1, 1, 6, skin)
        R(d, hx + hw, hy + 1, 1, 6, skin)
        if ears:
            R(d, hx - 4, hy + 3, 3, 3, skin)
            R(d, hx + hw + 1, hy + 3, 3, 3, skin)
            R(d, hx - 4, hy + 5, 3, 2, "#3d6a35")
            R(d, hx + hw + 1, hy + 5, 3, 2, "#3d6a35")
        if head == "orc":
            R(d, hx + 1, hy + 6, 2, 2, WHITE)
            R(d, hx + hw - 3, hy + 6, 2, 2, WHITE)
            R(d, hx - 2, hy + 2, 2, 3, skin)
            R(d, hx + hw, hy + 2, 2, 3, skin)
        if head == "kobold":
            R(d, hx + hw - 2, hy + 4, 4, 4, skin)
            R(d, hx + 1, hy - 2, 2, 3, "#d7b35a")
            R(d, hx + hw - 3, hy - 2, 2, 3, "#d7b35a")
        if head == "dwarf":
            R(d, hx + 1, hy - 1, hw - 2, 2, skin)
        eyes(d, hx + 2, hx + hw - 4, hy + 3, eye_color)
        R(d, hx + 2, hy + 6, hw - 4, 1, "#3b2a25")
        if tusks:
            R(d, hx + 3, hy + 7, 2, 2, WHITE)
            R(d, hx + hw - 5, hy + 7, 2, 2, WHITE)
        if beard is not None:
            R(d, hx + 1, hy + 5, hw - 2, 5, beard)
            R(d, hx + 3, hy + 9, hw - 6, 3, beard)
            R(d, hx + 5, hy + 11, max(2, hw - 8), 2, beard)
    if helmet is not None:
        R(d, hx - 1, hy - 2, hw + 2, 4, helmet)
        R(d, hx - 1, hy - 2, hw + 2, 1, WHITE)
        R(d, hx, hy + 1, 2, 5, helmet)
        R(d, hx + hw - 2, hy + 1, 2, 5, helmet)
    if crown:
        R(d, hx - 1, hy - 3, hw + 2, 2, GOLD)
        for cx in (hx - 1, hx + 3, hx + hw // 2, hx + hw - 4, hx + hw):
            R(d, cx, hy - 5, 2, 3, GOLD)
        R(d, hx + hw // 2, hy - 2, 2, 2, "#d44b3f")
    if horns:
        R(d, hx, hy - 4, 2, 4, BONE)
        R(d, hx + hw - 2, hy - 4, 2, 4, BONE)
        R(d, hx - 2, hy - 5, 2, 2, BONE)
        R(d, hx + hw, hy - 5, 2, 2, BONE)
    if hair is not None and not skull and helmet is None and hood is None:
        R(d, hx, hy - 1, hw, 2, hair)
        R(d, hx - 1, hy, 1, 3, hair)
        R(d, hx + hw, hy, 1, 3, hair)


def biped(img, skin, cloth, legs, accent, *, size="normal", head="human", eye="#ffd23f",
          weapon="sword", weapon_color=SILVER, shield=None, cape=None, beard=None,
          helmet=None, hood=None, crown=False, horns=False, ears=False, tusks=False,
          skull=False, ribs=False, claws=False, armor=False, belt=LEATHER, hair=None,
          zombie=False, hunched=False, magic=None):
    d = ImageDraw.Draw(img)
    if size == "small":
        shadow(d, 14)
        hx, hy, hw, hh = 10, 8, 12, 9
        tx, ty, tw, th = 10, 17, 12, 8
        leg_y, leg_h = 25, 4
        leg_l, leg_r = (11, 4), (18, 4)
        arm_y, arm_h = 18, 6
        arm_l, arm_r = 7, 23
    elif size == "dwarf":
        shadow(d, 20)
        hx, hy, hw, hh = 10, 6, 12, 9
        tx, ty, tw, th = 8, 14, 16, 10
        leg_y, leg_h = 24, 5
        leg_l, leg_r = (9, 6), (18, 5)
        arm_y, arm_h = 15, 9
        arm_l, arm_r = 5, 24
    elif size == "big":
        shadow(d, 24)
        hx, hy, hw, hh = 11, 3, 10, 9
        tx, ty, tw, th = 7, 12, 18, 12
        leg_y, leg_h = 24, 5
        leg_l, leg_r = (8, 6), (18, 6)
        arm_y, arm_h = 13, 10
        arm_l, arm_r = 3, 25
    elif size == "giant":
        shadow(d, 26)
        hx, hy, hw, hh = 11, 2, 10, 9
        tx, ty, tw, th = 6, 11, 20, 13
        leg_y, leg_h = 24, 5
        leg_l, leg_r = (7, 7), (18, 7)
        arm_y, arm_h = 12, 11
        arm_l, arm_r = 2, 26
    else:
        shadow(d, 18)
        hx, hy, hw, hh = 10, 5, 12, 9
        tx, ty, tw, th = 9, 14, 14, 11
        leg_y, leg_h = 25, 4
        leg_l, leg_r = (10, 5), (18, 5)
        arm_y, arm_h = 15, 9
        arm_l, arm_r = 6, 23

    if cape is not None:
        R(d, tx - 2, ty - 1, tw + 4, 14, cape)
        R(d, tx - 1, ty + 12, tw + 2, 3, cape)
    if magic is not None:
        R(d, arm_l - 3, arm_y + 2, 5, 5, magic)
        R(d, arm_l - 2, arm_y + 1, 3, 7, magic)
        R(d, arm_l - 1, arm_y + 3, 1, 3, WHITE)

    # legs
    R(d, leg_l[0], leg_y, leg_l[1], leg_h, legs)
    R(d, leg_r[0], leg_y, leg_r[1], leg_h, legs)
    R(d, leg_l[0], leg_y + leg_h - 1, leg_l[1], 1, DARK)
    R(d, leg_r[0], leg_y + leg_h - 1, leg_r[1], 1, DARK)

    # torso
    R(d, tx, ty, tw, th, cloth)
    if armor:
        R(d, tx, ty, tw, 3, accent)
        R(d, tx, ty + 3, 2, th - 3, accent)
        R(d, tx + tw - 2, ty + 3, 2, th - 3, accent)
        R(d, tx + 2, ty + 5, tw - 4, 1, WHITE if cloth == SILVER else accent)
    elif ribs:
        R(d, tx + 2, ty + 1, tw - 4, 1, BONE)
        R(d, tx + 2, ty + 4, tw - 4, 1, BONE)
        R(d, tx + 2, ty + 7, tw - 4, 1, BONE)
        R(d, tx + tw // 2 - 1, ty, 2, th, BONE)
    else:
        R(d, tx + 1, ty + 2, tw - 2, 2, accent)
    R(d, tx, ty + th - 2, tw, 2, belt)
    if belt is not None:
        R(d, tx + tw // 2 - 1, ty + th - 2, 2, 2, GOLD)

    # arms
    if zombie:
        R(d, arm_l - 2, arm_y + 2, arm_l + 4, 3, cloth)
        R(d, arm_r, arm_y + 2, 32 - arm_r, 3, cloth)
        R(d, arm_l - 3, arm_y + 2, 3, 3, skin)
        R(d, arm_r + (32 - arm_r) - 3, arm_y + 2, 3, 3, skin)
    else:
        R(d, arm_l, arm_y, 3, arm_h, cloth)
        R(d, arm_r + (0 if size in ("big", "giant") else 0), arm_y, 3, arm_h, cloth)
        hand_y = arm_y + arm_h - 2
        R(d, arm_l, hand_y, 2, 3, skin)
        R(d, arm_r + 1, hand_y, 2, 3, skin)
        if claws:
            R(d, arm_l - 2, hand_y + 2, 3, 2, BONE)
            R(d, arm_r + 2, hand_y + 2, 3, 2, BONE)
            R(d, arm_l - 2, hand_y + 1, 1, 3, BONE)
            R(d, arm_r + 4, hand_y + 1, 1, 3, BONE)

    # head
    if zombie:
        hy += 1
    if hunched:
        hy += 2
    if skull:
        R(d, hx + 2, hy + 8, hw - 4, 2, BONE)
    head_basics(d, hx, hy, hw, skin, eye, head, beard, helmet, hood, crown, horns, ears,
                tusks, skull, hair=hair)

    if shield is not None:
        R(d, arm_l - 2, arm_y, 6, 9, shield)
        R(d, arm_l - 1, arm_y + 1, 4, 7, accent)
        R(d, arm_l, arm_y + 4, 2, 2, GOLD)

    draw_weapon(d, weapon, size, weapon_color, accent)


def spirit(img, color, glow, eye, *, size="normal", crown=False, horns=False, crown_color=GOLD,
           objects=False):
    d = ImageDraw.Draw(img)
    if size == "small":
        shadow(d, 10)
        top, hx, hw, bottom = 10, 11, 10, 26
    elif size == "tall":
        shadow(d, 16)
        top, hx, hw, bottom = 3, 10, 12, 27
    else:
        shadow(d, 14)
        top, hx, hw, bottom = 6, 10, 12, 27
    R(d, hx + 2, top, hw - 4, 3, color)
    R(d, hx, top + 2, hw, 8, color)
    R(d, hx - 2, top + 9, hw + 4, 8, color)
    R(d, hx - 4, top + 15, hw + 8, 6, color)
    for i, x in enumerate(range(hx - 4, hx + hw + 4, 2)):
        R(d, x, bottom, 2, 3 if i % 2 == 0 else 2, color if i % 2 == 0 else glow)
    R(d, hx - 5, top + 11, 3, 6, glow)
    R(d, hx + hw + 2, top + 11, 3, 6, glow)
    R(d, hx + 2, top + 4, hw - 4, 5, BLACK)
    eyes(d, hx + 3, hx + hw - 5, top + 6, eye)
    R(d, hx + 1, top + 15, hw - 2, 1, glow)
    if crown:
        R(d, hx, top - 2, hw, 2, crown_color)
        for cx in (hx, hx + 3, hx + hw // 2, hx + hw - 4, hx + hw - 2):
            R(d, cx, top - 4, 2, 2, crown_color)
    if horns:
        R(d, hx, top - 3, 2, 4, glow)
        R(d, hx + hw - 2, top - 3, 2, 4, glow)
    if objects:
        for ox, oy, c in ((3, 12, BROWN), (24, 9, SILVER), (26, 19, "#8a6240")):
            R(d, ox, oy, 4, 4, c)
            R(d, ox + 1, oy + 1, 2, 2, WHITE)


def quadruped(img, body, dark, belly, eye, *, size="normal", ears="point", tail="bushy",
              fangs=False, mane=None, snout=None):
    d = ImageDraw.Draw(img)
    if size == "small":
        shadow(d, 16)
        bx, by, bw, bh = 10, 18, 14, 7
        legs_y = 25
        head_x, head_y, hw, hh = 5, 15, 8, 7
    elif size == "large":
        shadow(d, 22)
        bx, by, bw, bh = 7, 13, 20, 10
        legs_y = 23
        head_x, head_y, hw, hh = 2, 11, 10, 8
    else:
        shadow(d, 18)
        bx, by, bw, bh = 8, 15, 17, 8
        legs_y = 23
        head_x, head_y, hw, hh = 4, 13, 9, 7
    # tail
    if tail == "bushy":
        R(d, bx + bw - 1, by - 1, 4, 3, dark)
        R(d, bx + bw + 2, by - 3, 2, 5, dark)
    elif tail == "thin":
        R(d, bx + bw, by + 1, 6, 1, dark)
        R(d, bx + bw + 5, by, 2, 2, dark)
    else:
        R(d, bx + bw - 1, by + 1, 4, 2, dark)
    # body
    R(d, bx, by, bw, bh, body)
    R(d, bx + 2, by + bh - 2, bw - 4, 2, belly)
    if mane is not None:
        R(d, bx, by - 2, bw // 2, 3, mane)
        R(d, bx + 1, by - 3, 3, 2, mane)
    # legs
    for lx in (bx + 1, bx + 4, bx + bw - 7, bx + bw - 4):
        R(d, lx, legs_y, 3, 29 - legs_y, dark)
    # head
    R(d, head_x, head_y, hw, hh, body)
    if snout:
        R(d, head_x + hw - 1, head_y + 3, 4, 4, snout)
        R(d, head_x + hw + 2, head_y + 4, 1, 1, BLACK)
    else:
        R(d, head_x + hw - 1, head_y + 3, 3, 3, dark)
    if ears == "point":
        R(d, head_x + 1, head_y - 3, 2, 4, body)
        R(d, head_x + hw - 3, head_y - 3, 2, 4, body)
    elif ears == "round":
        R(d, head_x, head_y - 2, 3, 3, body)
        R(d, head_x + hw - 3, head_y - 2, 3, 3, body)
    eyes(d, head_x + 4, head_x + hw - 3, head_y + 2, eye, 2)
    if fangs:
        R(d, head_x + hw + 1, head_y + 6, 1, 2, WHITE)
        R(d, head_x + hw - 3, head_y + 6, 1, 2, WHITE)
    R(d, head_x + 2, head_y + 5, hw - 4, 1, BLACK)


def spider(img, body, dark, eye, *, size="normal", mark=None):
    d = ImageDraw.Draw(img)
    if size == "small":
        shadow(d, 16)
        cx, cy, bw, bh = 11, 16, 12, 8
    else:
        shadow(d, 20)
        cx, cy, bw, bh = 10, 14, 14, 10
    # legs
    for side in (-1, 1):
        for i in range(4):
            sx = cx + bw // 2 + side * (2 + i * 2)
            sy = cy + 3 + i * 2
            ex = sx + side * (4 + (i % 2))
            ey = sy - 5 + (i % 2) * 4
            d.line((sx, sy, ex, ey), fill=dark, width=2)
            d.line((ex, ey, ex + side * 2, 29), fill=dark, width=1)
    # abdomen
    R(d, cx + 2, cy + 2, bw, bh - 1, body)
    R(d, cx + 8, cy + 4, 6, bh - 4, dark)
    R(d, cx + 4, cy + 4, bw - 8, 2, dark)
    if mark:
        R(d, cx + bw - 4, cy + 5, 2, 3, mark)
    # thorax + head
    R(d, cx - 4, cy + 3, 7, bh - 3, dark)
    R(d, cx - 6, cy + 4, 4, bh - 5, body)
    eyes(d, cx - 6, cx - 3, cy + 5, eye, 2)
    R(d, cx - 5, cy + bh, 1, 3, WHITE)
    R(d, cx - 2, cy + bh, 1, 3, WHITE)


def bat(img, body, dark, eye):
    d = ImageDraw.Draw(img)
    shadow(d, 14)
    # wings
    R(d, 4, 12, 8, 3, dark)
    R(d, 2, 15, 7, 4, body)
    R(d, 5, 18, 5, 2, dark)
    R(d, 20, 12, 8, 3, dark)
    R(d, 23, 15, 7, 4, body)
    R(d, 22, 18, 5, 2, dark)
    R(d, 10, 11, 2, 3, dark)
    R(d, 20, 11, 2, 3, dark)
    R(d, 12, 12, 8, 11, body)
    R(d, 13, 14, 6, 2, dark)
    R(d, 14, 9, 4, 5, dark)
    R(d, 13, 7, 2, 4, body)
    R(d, 17, 7, 2, 4, body)
    eyes(d, 14, 17, 11, eye, 1)
    R(d, 15, 14, 1, 2, WHITE)
    R(d, 17, 14, 1, 2, WHITE)
    R(d, 13, 23, 2, 4, dark)
    R(d, 17, 23, 2, 4, dark)


def centipede(img, body, dark, eye):
    d = ImageDraw.Draw(img)
    shadow(d, 18)
    for i in range(7):
        x = 5 + i * 3
        y = 16 + (2 if i in (0, 1, 5, 6) else 0)
        R(d, x, y, 4, 6, body if i % 2 == 0 else dark)
        R(d, x, y - 1, 4, 1, dark)
        R(d, x + 1, 25, 1, 4, dark)
        R(d, x + 2, 25, 1, 4, dark)
    R(d, 3, 14, 5, 6, dark)
    R(d, 1, 11, 2, 4, body)
    R(d, 5, 11, 2, 4, body)
    eyes(d, 3, 6, 16, eye, 1)
    R(d, 1, 20, 1, 3, WHITE)
    R(d, 4, 20, 1, 3, WHITE)


def scorpion(img, body, dark, eye):
    d = ImageDraw.Draw(img)
    shadow(d, 20)
    # claws
    for side, x in ((-1, 3), (1, 24)):
        R(d, x, 15, 4, 4, body)
        R(d, x - (1 if side == -1 else 0), 13, 2, 4, dark)
        R(d, x + 2 if side == -1 else x + 1, 18, 2, 3, dark)
    # body
    R(d, 10, 15, 12, 8, body)
    R(d, 12, 17, 8, 2, dark)
    R(d, 14, 19, 4, 2, dark)
    R(d, 13, 23, 2, 4, dark)
    R(d, 17, 23, 2, 4, dark)
    # tail
    R(d, 22, 14, 3, 4, dark)
    R(d, 24, 10, 3, 5, body)
    R(d, 22, 7, 4, 4, dark)
    R(d, 19, 5, 4, 2, dark)
    R(d, 18, 7, 2, 3, WHITE)
    eyes(d, 9, 11, 16, eye, 1)


def stirge(img):
    d = ImageDraw.Draw(img)
    shadow(d, 10)
    R(d, 4, 12, 7, 3, "#5a3b33")
    R(d, 2, 9, 5, 5, "#7a4f3f")
    R(d, 21, 12, 7, 3, "#5a3b33")
    R(d, 25, 9, 5, 5, "#7a4f3f")
    R(d, 12, 10, 8, 9, "#7c4b4a")
    R(d, 13, 12, 6, 4, "#472c39")
    R(d, 14, 19, 4, 5, "#5c3433")
    R(d, 15, 23, 2, 5, BONE)
    eyes(d, 13, 17, 11, "#ffd23f", 1)
    R(d, 14, 7, 2, 3, "#5a3b33")
    R(d, 17, 7, 2, 3, "#5a3b33")
    R(d, 10, 20, 2, 4, "#2a1e2a")
    R(d, 20, 20, 2, 4, "#2a1e2a")


def owl(img):
    d = ImageDraw.Draw(img)
    shadow(d, 18)
    R(d, 8, 12, 16, 13, "#6d5a45")
    R(d, 6, 16, 3, 8, "#4d3c30")
    R(d, 23, 16, 3, 8, "#4d3c30")
    R(d, 9, 21, 5, 5, "#8a7455")
    R(d, 18, 21, 5, 5, "#8a7455")
    R(d, 9, 8, 14, 9, "#7d6950")
    R(d, 7, 6, 3, 4, "#4d3c30")
    R(d, 22, 6, 3, 4, "#4d3c30")
    R(d, 10, 11, 5, 5, "#e8d79a")
    R(d, 17, 11, 5, 5, "#e8d79a")
    R(d, 12, 12, 2, 2, BLACK)
    R(d, 18, 12, 2, 2, BLACK)
    R(d, 15, 14, 2, 3, GOLD)
    R(d, 12, 18, 8, 1, "#4d3c30")
    R(d, 13, 20, 6, 1, "#4d3c30")
    R(d, 12, 25, 3, 2, GOLD)
    R(d, 17, 25, 3, 2, GOLD)


def cockatrice(img):
    d = ImageDraw.Draw(img)
    shadow(d, 16)
    R(d, 8, 16, 14, 10, "#6b7d45")
    R(d, 10, 18, 8, 4, "#92a35a")
    R(d, 20, 14, 6, 4, "#4e5c35")
    R(d, 24, 12, 4, 2, "#4e5c35")
    R(d, 27, 10, 2, 2, "#4e5c35")
    R(d, 14, 9, 8, 8, "#778a4a")
    R(d, 14, 7, 2, 3, "#c94b3f")
    R(d, 18, 6, 2, 3, "#c94b3f")
    R(d, 21, 11, 4, 2, GOLD)
    eyes(d, 17, 19, 11, "#ffd23f", 1)
    R(d, 11, 19, 4, 5, "#56633b")
    R(d, 8, 15, 3, 4, "#56633b")
    R(d, 12, 26, 2, 3, GOLD)
    R(d, 18, 26, 2, 3, GOLD)
    R(d, 12, 29, 4, 1, "#6b7d45")


def raven_swarm(img):
    d = ImageDraw.Draw(img)
    shadow(d, 14)
    for cx, cy, f in ((10, 12, 1), (19, 16, -1), (14, 22, 1)):
        R(d, cx - 4, cy, 4, 2, "#191c2c")
        R(d, cx - 3, cy + 2, 5, 3, "#2b2f42")
        R(d, cx + 2, cy, 4, 2, "#191c2c")
        R(d, cx + 1, cy + 2, 4, 2, "#2b2f42")
        R(d, cx + (4 if f > 0 else -3), cy + 1, 3, 3, "#2b2f42")
        R(d, cx + (6 if f > 0 else -4), cy + 2, 1, 2, GOLD)
        R(d, cx - 8, cy + 3, 2, 2, "#2b2f42")
        R(d, cx + 7, cy + 3, 2, 2, "#2b2f42")


def ooze(img, color, dark, eye):
    d = ImageDraw.Draw(img)
    shadow(d, 22)
    R(d, 6, 20, 20, 5, color)
    R(d, 4, 22, 24, 4, color)
    R(d, 8, 17, 14, 5, color)
    R(d, 11, 15, 8, 4, color)
    R(d, 8, 25, 16, 2, dark)
    R(d, 12, 21, 5, 2, dark)
    R(d, 7, 19, 3, 2, WHITE)
    R(d, 22, 20, 3, 2, WHITE)
    eyes(d, 11, 17, 20, eye, 2)
    R(d, 13, 24, 5, 1, dark)
    R(d, 21, 17, 2, 2, color)
    R(d, 23, 14, 2, 2, color)


def dragon(img, body, belly, wing, eye, horn=BONE):
    d = ImageDraw.Draw(img)
    shadow(d, 22)
    # wings
    R(d, 4, 8, 9, 4, wing)
    R(d, 2, 12, 8, 5, wing)
    R(d, 5, 17, 6, 3, body)
    R(d, 19, 8, 9, 4, wing)
    R(d, 22, 12, 8, 5, wing)
    R(d, 21, 17, 6, 3, body)
    # tail
    R(d, 23, 21, 6, 3, body)
    R(d, 27, 18, 3, 4, body)
    R(d, 29, 15, 2, 3, wing)
    # legs/body
    R(d, 9, 19, 4, 6, body)
    R(d, 19, 19, 4, 6, body)
    R(d, 10, 25, 4, 3, belly)
    R(d, 18, 25, 4, 3, belly)
    R(d, 9, 13, 15, 12, body)
    R(d, 12, 19, 9, 5, belly)
    # neck/head
    R(d, 13, 7, 6, 8, body)
    R(d, 10, 6, 12, 6, body)
    R(d, 8, 8, 4, 4, body)
    R(d, 7, 10, 2, 2, belly)
    R(d, 16, 2, 2, 5, horn)
    R(d, 21, 2, 2, 5, horn)
    R(d, 12, 4, 1, 3, horn)
    eyes(d, 12, 17, 8, eye, 2)
    R(d, 14, 11, 6, 1, BLACK)
    R(d, 15, 12, 1, 2, WHITE)
    R(d, 18, 12, 1, 2, WHITE)
    # back spikes
    for sx in (10, 14, 18, 22):
        R(d, sx, 11, 2, 2, horn)


def basilisk(img):
    d = ImageDraw.Draw(img)
    quadruped(img, "#5a7d5c", "#30483b", "#9aa36b", "#ffcf3f", size="large", ears="none",
              tail="thin", fangs=True, snout="#3d5a42")
    dd = ImageDraw.Draw(img)
    # spines and crest
    for sx in (8, 12, 16, 20, 24):
        R(dd, sx, 10 + (sx % 3), 2, 4, "#3d5a42")
    R(dd, 3, 9, 3, 4, "#8a7d3f")
    R(dd, 1, 5, 2, 5, "#c7b04c")
    R(dd, 5, 4, 2, 5, "#c7b04c")
    R(dd, 14, 18, 2, 2, "#3d5a42")
    R(dd, 18, 20, 2, 2, "#3d5a42")


def centipede_like_ankheg(img):
    d = ImageDraw.Draw(img)
    shadow(d, 24)
    for i in range(4):
        x = 7 + i * 4
        y = 16 + (1 if i in (0, 3) else 0)
        R(d, x, y, 5, 7, "#8a6a3c" if i % 2 == 0 else "#6a4e2b")
        R(d, x, y + 6, 5, 1, "#3d2c1e")
        R(d, x + 1, 24, 1, 5, "#4a3822")
        R(d, x + 3, 24, 1, 5, "#4a3822")
    R(d, 4, 14, 7, 8, "#7a5a30")
    R(d, 2, 12, 3, 4, "#a9834a")
    R(d, 8, 11, 3, 4, "#a9834a")
    R(d, 2, 20, 3, 3, BONE)
    R(d, 8, 20, 3, 3, BONE)
    eyes(d, 5, 8, 16, "#ff8b3d", 1)


def giant_ant(img):
    d = ImageDraw.Draw(img)
    shadow(d, 18)
    R(d, 5, 17, 7, 7, "#4b2f3d")
    R(d, 12, 15, 7, 9, "#5d3a45")
    R(d, 18, 16, 7, 7, "#4b2f3d")
    R(d, 20, 18, 3, 2, "#7a4f58")
    for lx in (7, 11, 16, 20):
        R(d, lx, 24, 2, 5, "#2e1e2b")
    R(d, 5, 11, 2, 4, "#2e1e2b")
    R(d, 9, 11, 2, 4, "#2e1e2b")
    eyes(d, 5, 8, 18, "#ffd23f", 1)
    R(d, 3, 19, 2, 2, BONE)
    R(d, 9, 21, 2, 2, BONE)


def rust_monster(img):
    d = ImageDraw.Draw(img)
    shadow(d, 18)
    R(d, 8, 14, 16, 10, "#8a6a3c")
    R(d, 10, 12, 12, 4, "#a9834a")
    R(d, 11, 17, 10, 4, "#5e4425")
    R(d, 11, 22, 3, 7, "#4a3520")
    R(d, 18, 22, 3, 7, "#4a3520")
    R(d, 5, 16, 4, 4, "#6d5130")
    R(d, 23, 16, 4, 4, "#6d5130")
    R(d, 9, 6, 2, 7, "#3f2d1e")
    R(d, 13, 4, 2, 9, "#3f2d1e")
    R(d, 17, 5, 2, 8, "#3f2d1e")
    R(d, 21, 7, 2, 6, "#3f2d1e")
    R(d, 8, 15, 5, 5, "#c7a25e")
    R(d, 8, 15, 2, 2, "#4a3520")
    eyes(d, 17, 20, 17, "#ffd23f", 1)
    R(d, 16, 20, 5, 1, "#3f2d1e")


def statue_construct(img, body, dark, light, eye, *, size="normal", moss=None, cracks=True,
                     armor=False):
    d = ImageDraw.Draw(img)
    if size == "tall":
        shadow(d, 22)
        hx, hy, hw, hh = 11, 2, 10, 9
        tx, ty, tw, th = 8, 11, 16, 14
        leg_y, leg_h = 25, 4
        leg_l, leg_r = (9, 5), (18, 5)
        arm_y, arm_h = 12, 11
    else:
        shadow(d, 20)
        hx, hy, hw, hh = 11, 5, 10, 8
        tx, ty, tw, th = 8, 13, 16, 11
        leg_y, leg_h = 24, 5
        leg_l, leg_r = (9, 5), (18, 5)
        arm_y, arm_h = 14, 10
    R(d, leg_l[0], leg_y, leg_l[1], leg_h, dark)
    R(d, leg_r[0], leg_y, leg_r[1], leg_h, dark)
    R(d, tx, ty, tw, th, body)
    R(d, tx + 1, ty + th - 2, tw - 2, 2, dark)
    R(d, 5, arm_y, 4, arm_h, dark if armor else body)
    R(d, 23, arm_y, 4, arm_h, dark if armor else body)
    R(d, 5, arm_y + arm_h - 2, 4, 3, dark)
    R(d, 23, arm_y + arm_h - 2, 4, 3, dark)
    R(d, hx, hy, hw, hh, body)
    R(d, hx - 1, hy + 1, 1, hh - 2, dark)
    R(d, hx + hw, hy + 1, 1, hh - 2, dark)
    if armor:
        R(d, hx, hy + 3, hw, 3, dark)
        R(d, hx + 2, hy + 4, 2, 1, eye)
        R(d, hx + hw - 4, hy + 4, 2, 1, eye)
        R(d, tx + 2, ty + 2, tw - 4, 2, light)
    else:
        eyes(d, hx + 2, hx + hw - 4, hy + 3, eye, 2)
        R(d, hx + 3, hy + 6, hw - 6, 1, dark)
    if cracks:
        for cx, cy, ch in ((tx + 4, ty + 3, 4), (tx + 11, ty + 5, 3), (hx + 6, hy + 1, 3)):
            R(d, cx, cy, 1, ch, dark)
    if moss is not None:
        R(d, hx, hy, 3, 2, moss)
        R(d, tx, ty, 4, 2, moss)
        R(d, tx + tw - 5, leg_y, 3, 2, moss)
    if light:
        R(d, tx + tw // 2 - 1, ty + 4, 2, 4, light)


def xorn(img):
    d = ImageDraw.Draw(img)
    shadow(d, 24)
    R(d, 8, 11, 16, 15, "#6d6348")
    R(d, 10, 8, 12, 6, "#8a7d58")
    R(d, 6, 14, 4, 7, "#514a36")
    R(d, 22, 14, 4, 7, "#514a36")
    R(d, 11, 23, 4, 6, "#514a36")
    R(d, 18, 23, 4, 6, "#514a36")
    # third arm
    R(d, 14, 4, 4, 8, "#8a7d58")
    R(d, 12, 2, 3, 4, "#6d6348")
    R(d, 17, 2, 3, 4, "#6d6348")
    eyes(d, 12, 18, 14, "#ffd23f", 2)
    R(d, 14, 18, 4, 1, "#2e2a21")
    R(d, 13, 20, 6, 2, "#2e2a21")
    R(d, 14, 21, 1, 2, WHITE)
    R(d, 17, 21, 1, 2, WHITE)


def animated_object(img):
    d = ImageDraw.Draw(img)
    shadow(d, 16)
    # floating stone brazier/idol with little arms
    R(d, 10, 10, 12, 5, "#7b7f8c")
    R(d, 8, 14, 16, 9, "#5e6170")
    R(d, 10, 23, 12, 3, "#464957")
    R(d, 6, 15, 3, 6, "#7b7f8c")
    R(d, 23, 15, 3, 6, "#7b7f8c")
    R(d, 8, 8, 3, 2, "#8f93a0")
    R(d, 19, 8, 3, 2, "#8f93a0")
    R(d, 12, 12, 2, 2, "#6bd3ff")
    R(d, 18, 12, 2, 2, "#6bd3ff")
    R(d, 13, 16, 6, 1, "#2b2d3a")
    R(d, 14, 19, 4, 2, "#2b2d3a")
    R(d, 10, 6, 2, 3, "#9a6a3c")
    R(d, 20, 6, 2, 3, "#9a6a3c")
    R(d, 15, 4, 2, 2, "#d9a54a")
    R(d, 25, 22, 2, 2, "#7b7f8c")
    R(d, 4, 23, 2, 2, "#7b7f8c")


def golem(img, body, dark, eye, *, big=True, glow=None, moss=None):
    statue_construct(img, body, dark, dark, eye, size="tall" if big else "normal",
                     moss=moss, cracks=True)
    if glow:
        d = ImageDraw.Draw(img)
        R(d, 12, 14, 8, 3, glow)
        R(d, 14, 17, 4, 2, glow)
        R(d, 11, 17, 2, 2, "#2b2d3a")
        R(d, 19, 17, 2, 2, "#2b2d3a")


def earth_elemental(img):
    d = ImageDraw.Draw(img)
    shadow(d, 24)
    R(d, 7, 13, 18, 13, "#6f6250")
    R(d, 5, 16, 4, 8, "#514838")
    R(d, 23, 16, 4, 8, "#514838")
    R(d, 9, 25, 5, 4, "#514838")
    R(d, 18, 25, 5, 4, "#514838")
    R(d, 10, 7, 12, 8, "#8a7b62")
    R(d, 8, 10, 3, 4, "#6f6250")
    R(d, 21, 10, 3, 4, "#6f6250")
    R(d, 11, 11, 3, 2, "#ffcf3f")
    R(d, 18, 11, 3, 2, "#ffcf3f")
    R(d, 13, 15, 6, 2, "#3d362b")
    for x, y, c in ((9, 9, "#3e7a4c"), (23, 20, "#3e7a4c"), (12, 22, "#9a8a6e"), (20, 17, "#5b5040")):
        R(d, x, y, 3, 3, c)


def gargoyle(img):
    d = ImageDraw.Draw(img)
    # wings behind
    R(d, 2, 9, 8, 4, "#56606e")
    R(d, 0, 13, 8, 5, "#6a7481")
    R(d, 4, 18, 5, 3, "#454e5a")
    R(d, 22, 9, 8, 4, "#56606e")
    R(d, 24, 13, 8, 5, "#6a7481")
    R(d, 23, 18, 5, 3, "#454e5a")
    R(d, 9, 24, 5, 5, "#4b535e")
    R(d, 18, 24, 5, 5, "#4b535e")
    R(d, 8, 12, 16, 13, "#6a7481")
    R(d, 10, 16, 12, 5, "#858f9b")
    R(d, 10, 5, 12, 9, "#7b8591")
    R(d, 8, 7, 3, 5, "#56606e")
    R(d, 21, 7, 3, 5, "#56606e")
    R(d, 10, 2, 2, 5, BONE)
    R(d, 20, 2, 2, 5, BONE)
    R(d, 10, 1, 2, 2, "#9a9fa6")
    R(d, 20, 1, 2, 2, "#9a9fa6")
    eyes(d, 12, 18, 8, "#ff6b3d", 2)
    R(d, 13, 12, 6, 1, "#2b2f3a")
    R(d, 14, 13, 1, 2, BONE)
    R(d, 18, 13, 1, 2, BONE)
    R(d, 6, 14, 3, 9, "#4b535e")
    R(d, 23, 14, 3, 9, "#4b535e")
    shadow(d, 22)


def wasp(img):
    d = ImageDraw.Draw(img)
    shadow(d, 14)
    R(d, 4, 10, 8, 5, "#b8d4e0")
    R(d, 2, 13, 8, 4, "#7fa6bb")
    R(d, 20, 10, 8, 5, "#b8d4e0")
    R(d, 22, 13, 8, 4, "#7fa6bb")
    R(d, 13, 15, 6, 11, "#e8b83a")
    for y in (17, 20, 23):
        R(d, 13, y, 6, 2, "#2b2520")
    R(d, 12, 10, 8, 6, "#3b3024")
    R(d, 11, 7, 2, 4, "#2b2520")
    R(d, 19, 7, 2, 4, "#2b2520")
    eyes(d, 13, 17, 11, "#c94b3f", 2)
    R(d, 15, 26, 2, 4, "#2b2520")
    for lx in (11, 14, 18, 21):
        R(d, lx, 20, 1, 5, "#3b3024")


def mantis(img):
    d = ImageDraw.Draw(img)
    shadow(d, 18)
    R(d, 14, 6, 6, 6, "#6ea34f")
    R(d, 12, 4, 2, 5, "#4d7a39")
    R(d, 20, 4, 2, 5, "#4d7a39")
    eyes(d, 13, 18, 8, "#ffd23f", 2)
    R(d, 15, 12, 4, 10, "#8fbe63")
    R(d, 20, 13, 4, 9, "#7aa852")
    R(d, 13, 14, 4, 8, "#6a9248")
    R(d, 11, 13, 4, 8, "#8fbe63")
    R(d, 8, 10, 4, 3, "#6ea34f")
    R(d, 5, 8, 4, 3, "#4d7a39")
    R(d, 4, 10, 4, 3, "#8fbe63")
    R(d, 22, 10, 4, 3, "#6ea34f")
    R(d, 25, 8, 4, 3, "#4d7a39")
    R(d, 24, 10, 4, 3, "#8fbe63")
    R(d, 12, 22, 3, 7, "#5d8742")
    R(d, 19, 22, 3, 7, "#5d8742")
    R(d, 14, 21, 4, 3, "#7a5a35")


def leech(img):
    d = ImageDraw.Draw(img)
    shadow(d, 22)
    R(d, 7, 18, 18, 8, "#4e6b45")
    R(d, 10, 16, 12, 5, "#6a8a57")
    R(d, 6, 20, 4, 5, "#3f533b")
    R(d, 25, 20, 3, 4, "#3f533b")
    R(d, 4, 20, 4, 5, "#809761")
    R(d, 5, 22, 2, 2, "#2a3424")
    R(d, 11, 19, 4, 1, "#a4b985")
    R(d, 16, 21, 4, 1, "#a4b985")
    R(d, 21, 22, 3, 1, "#a4b985")
    for x in (9, 13, 17, 21, 24):
        R(d, x, 26, 2, 2, "#2e3d2b")


def bat_swarm(img):
    d = ImageDraw.Draw(img)
    shadow(d, 12)
    for cx, cy, s in ((8, 11, 1), (20, 14, -1), (13, 21, 1), (23, 23, -1)):
        R(d, cx - 5 * (1 if s > 0 else -1), cy, 5, 2, "#2a2438")
        R(d, cx - 4, cy + 2, 8, 4, "#463e5e")
        R(d, cx - 2, cy - 2, 2, 3, "#2a2438")
        R(d, cx + 1, cy - 2, 2, 3, "#2a2438")
        R(d, cx - 1, cy + 1, 2, 4, "#332b46")
        R(d, cx - 2, cy + 2, 1, 1, "#ffd23f")
        R(d, cx + 2, cy + 2, 1, 1, "#ffd23f")
        R(d, cx + 5 * (1 if s > 0 else -1), cy + 2, 4, 2, "#2a2438")
        R(d, cx - 3, cy + 5, 1, 2, "#2a2438")
        R(d, cx + 2, cy + 5, 1, 2, "#2a2438")


def dryad(img):
    d = ImageDraw.Draw(img)
    shadow(d, 16)
    R(d, 12, 16, 8, 11, "#6b8f4d")
    R(d, 9, 21, 14, 7, "#5a7a41")
    R(d, 7, 26, 18, 3, "#4a6537")
    R(d, 14, 15, 2, 12, "#3e552f")
    R(d, 10, 20, 2, 5, "#88a860")
    R(d, 20, 22, 2, 4, "#88a860")
    R(d, 10, 7, 12, 9, "#c7a47f")
    R(d, 9, 4, 14, 4, "#4f7a3e")
    R(d, 7, 6, 3, 5, "#3f6332")
    R(d, 22, 6, 3, 5, "#3f6332")
    R(d, 15, 2, 2, 3, "#4f7a3e")
    R(d, 10, 9, 3, 2, "#ffd23f")
    R(d, 19, 9, 3, 2, "#ffd23f")
    R(d, 14, 12, 4, 1, "#6b4a3d")
    R(d, 9, 15, 3, 8, "#7a6a4a")
    R(d, 20, 15, 3, 8, "#7a6a4a")
    R(d, 15, 18, 3, 3, "#e8a8c0")
    R(d, 12, 24, 3, 3, "#8a5a35")
    R(d, 18, 24, 3, 3, "#8a5a35")


def nymph(img):
    d = ImageDraw.Draw(img)
    shadow(d, 14)
    R(d, 10, 7, 12, 9, "#b8d8dd")
    R(d, 8, 5, 16, 5, "#6fb5c2")
    R(d, 6, 9, 3, 8, "#4f94a6")
    R(d, 23, 9, 3, 8, "#4f94a6")
    R(d, 12, 9, 3, 2, "#24495c")
    R(d, 18, 9, 3, 2, "#24495c")
    R(d, 15, 12, 2, 1, "#8fa8b8")
    R(d, 11, 16, 10, 10, "#7fc4cf")
    R(d, 8, 19, 16, 8, "#5fa9b8")
    R(d, 6, 24, 20, 4, "#4b8e9e")
    R(d, 9, 16, 3, 7, "#b8d8dd")
    R(d, 20, 16, 3, 7, "#b8d8dd")
    R(d, 12, 18, 8, 4, "#a5dbe2")
    R(d, 13, 24, 2, 3, "#d8f6f4")
    R(d, 17, 24, 2, 3, "#d8f6f4")
    R(d, 4, 12, 2, 2, "#c5f6ff")
    R(d, 26, 16, 2, 2, "#c5f6ff")
    R(d, 16, 3, 2, 2, "#c5f6ff")


def tiny_fey(img, skin, hair, cloth, wing, accent, tool):
    d = ImageDraw.Draw(img)
    shadow(d, 10)
    R(d, 4, 9, 5, 4, wing)
    R(d, 2, 12, 5, 3, wing)
    R(d, 23, 9, 5, 4, wing)
    R(d, 25, 12, 5, 3, wing)
    R(d, 11, 8, 10, 8, skin)
    R(d, 10, 5, 12, 4, hair)
    R(d, 9, 9, 2, 5, hair)
    R(d, 21, 9, 2, 5, hair)
    eyes(d, 13, 17, 11, "#26303a", 1)
    R(d, 11, 16, 10, 7, cloth)
    R(d, 13, 16, 6, 2, accent)
    R(d, 9, 17, 2, 5, skin)
    R(d, 21, 17, 2, 5, skin)
    R(d, 12, 23, 3, 5, skin)
    R(d, 17, 23, 3, 5, skin)
    if tool == "fiddle":
        R(d, 3, 16, 4, 5, "#8a5a35")
        R(d, 4, 16, 2, 2, "#d8cfae")
        R(d, 1, 15, 8, 1, "#c7b084")
    elif tool == "dart":
        R(d, 24, 14, 5, 1, "#c7b084")
        R(d, 28, 13, 2, 3, "#d8cfae")
    elif tool == "spark":
        R(d, 3, 14, 2, 2, "#f6e58a")
        R(d, 27, 18, 2, 2, "#f6e58a")
        R(d, 8, 4, 2, 2, "#f6e58a")


def satyr(img):
    d = ImageDraw.Draw(img)
    shadow(d, 18)
    R(d, 9, 17, 14, 8, "#b58558")
    R(d, 11, 19, 10, 3, "#8a5e3c")
    R(d, 10, 14, 12, 5, "#cc9a68")
    R(d, 11, 6, 10, 8, "#cc9a68")
    R(d, 10, 4, 12, 3, "#7a5638")
    R(d, 10, 5, 2, 4, "#d8cfae")
    R(d, 20, 5, 2, 4, "#d8cfae")
    R(d, 8, 2, 3, 3, "#d8cfae")
    R(d, 21, 2, 3, 3, "#d8cfae")
    eyes(d, 13, 17, 9, "#ffd23f", 2)
    R(d, 13, 12, 5, 3, "#8a5e3c")
    R(d, 7, 15, 3, 7, "#cc9a68")
    R(d, 22, 15, 3, 7, "#cc9a68")
    # goat legs
    R(d, 10, 24, 4, 4, "#8a5e3c")
    R(d, 17, 24, 4, 4, "#8a5e3c")
    R(d, 9, 27, 4, 2, "#3e2c20")
    R(d, 18, 27, 4, 2, "#3e2c20")
    R(d, 23, 8, 2, 16, "#6b4a30")
    R(d, 21, 6, 5, 3, "#d8cfae")
    R(d, 24, 24, 2, 2, "#d8cfae")


def treant(img):
    d = ImageDraw.Draw(img)
    shadow(d, 24)
    R(d, 10, 11, 13, 15, "#7a5e3e")
    R(d, 8, 24, 6, 5, "#5e472f")
    R(d, 19, 24, 6, 5, "#5e472f")
    R(d, 5, 15, 5, 9, "#5e472f")
    R(d, 23, 14, 5, 10, "#5e472f")
    R(d, 3, 20, 4, 4, "#6b5137")
    R(d, 26, 18, 4, 4, "#6b5137")
    R(d, 6, 4, 20, 9, "#4f7a3e")
    R(d, 4, 8, 6, 5, "#3f6332")
    R(d, 23, 8, 6, 5, "#3f6332")
    R(d, 10, 2, 6, 4, "#6a9a4b")
    R(d, 18, 2, 6, 4, "#6a9a4b")
    R(d, 11, 13, 3, 3, "#ffcf3f")
    R(d, 19, 13, 3, 3, "#ffcf3f")
    R(d, 13, 18, 7, 2, "#302318")
    R(d, 12, 22, 3, 2, "#4d3a26")
    R(d, 18, 22, 3, 2, "#4d3a26")
    R(d, 14, 15, 2, 3, "#9a7c52")
    R(d, 22, 6, 2, 2, "#c94b3f")


def assassin_vine(img):
    d = ImageDraw.Draw(img)
    shadow(d, 20)
    for pts in ([(6, 28), (8, 20), (13, 15), (11, 9), (6, 6)],
                [(26, 28), (24, 21), (18, 16), (21, 9), (26, 5)],
                [(16, 27), (14, 22), (18, 18), (16, 12)]):
        d.line(pts, fill="#3f6b3a", width=3)
    R(d, 4, 4, 6, 5, "#4f8a4a")
    R(d, 24, 3, 6, 5, "#4f8a4a")
    R(d, 14, 9, 6, 6, "#6aa85a")
    R(d, 13, 14, 8, 5, "#4f8a4a")
    R(d, 15, 15, 2, 2, "#a43e3e")
    R(d, 19, 15, 2, 2, "#a43e3e")
    R(d, 15, 17, 4, 1, "#d8cfae")
    for x, y in ((9, 17), (22, 18), (12, 24), (20, 23), (9, 7), (25, 8)):
        R(d, x, y, 2, 2, "#b7d68a")
    R(d, 15, 3, 4, 4, "#e8a8c0")
    R(d, 16, 2, 2, 2, "#d8cfae")


def shambling_mound(img):
    d = ImageDraw.Draw(img)
    shadow(d, 24)
    R(d, 6, 17, 20, 11, "#4e6b3f")
    R(d, 4, 20, 24, 7, "#3e5734")
    R(d, 8, 14, 16, 6, "#62854c")
    R(d, 11, 11, 10, 5, "#4e6b3f")
    R(d, 9, 24, 3, 5, "#3e5734")
    R(d, 16, 25, 4, 4, "#3e5734")
    R(d, 21, 24, 3, 5, "#3e5734")
    R(d, 13, 15, 3, 2, "#ffb03f")
    R(d, 18, 15, 3, 2, "#ffb03f")
    R(d, 14, 20, 5, 2, "#26301e")
    R(d, 11, 22, 11, 1, "#26301e")
    for x, y, c in ((8, 16, "#8a6a3c"), (23, 18, "#8a6a3c"), (12, 9, "#6a9a4b"), (20, 8, "#6a9a4b")):
        R(d, x, y, 3, 3, c)


def will_o_wisp(img):
    d = ImageDraw.Draw(img)
    shadow(d, 8)
    R(d, 12, 11, 8, 9, "#4f9ec2")
    R(d, 10, 13, 12, 5, "#6fc7dc")
    R(d, 13, 9, 6, 13, "#6fc7dc")
    R(d, 14, 12, 4, 7, "#e8fbff")
    R(d, 15, 14, 2, 3, "#ffffff")
    R(d, 11, 22, 3, 4, "#4f9ec2")
    R(d, 18, 21, 2, 5, "#3f84a6")
    R(d, 9, 16, 2, 3, "#5cb3cc")
    R(d, 21, 15, 2, 3, "#5cb3cc")


def boar(img, body, dark, belly, eye, tusk=BONE, blighted=False):
    d = ImageDraw.Draw(img)
    shadow(d, 22 if not blighted else 22)
    R(d, 9, 16, 17, 9, body)
    R(d, 10, 23, 15, 2, dark)
    R(d, 5, 15, 9, 9, body)
    R(d, 2, 18, 5, 5, dark)
    R(d, 4, 20, 3, 2, "#d8a8a8")
    R(d, 3, 22, 3, 2, tusk)
    R(d, 8, 22, 2, 2, tusk)
    R(d, 5, 10, 3, 6, dark)
    R(d, 8, 11, 3, 5, dark)
    eyes(d, 6, 9, 16, eye, 2)
    for lx in (8, 13, 18, 22):
        R(d, lx, 25, 4, 4, dark)
    R(d, 26, 15, 2, 4, dark)
    if blighted:
        for x, y in ((13, 18), (18, 21), (22, 17), (15, 22)):
            R(d, x, y, 2, 2, "#8b5ec9")
        R(d, 7, 12, 2, 2, "#8b5ec9")


def banshee(img):
    d = ImageDraw.Draw(img)
    shadow(d, 12)
    R(d, 11, 5, 10, 9, "#c6d8e4")
    R(d, 8, 7, 4, 14, "#7a9bb0")
    R(d, 20, 7, 4, 14, "#7a9bb0")
    R(d, 9, 12, 14, 13, "#9fbfd0")
    R(d, 6, 16, 20, 9, "#b9d3df")
    for i, x in enumerate(range(5, 27, 2)):
        R(d, x, 25, 2, 4 if i % 2 == 0 else 2, "#9fbfd0" if i % 2 == 0 else "#6f8fa4")
    R(d, 4, 15, 3, 8, "#7a9bb0")
    R(d, 25, 14, 3, 9, "#7a9bb0")
    R(d, 12, 9, 3, 2, "#1b2740")
    R(d, 17, 9, 3, 2, "#1b2740")
    R(d, 14, 13, 4, 3, "#1b2740")
    R(d, 15, 15, 2, 2, "#1b2740")
    R(d, 13, 6, 2, 2, "#e8fbff")
    R(d, 18, 6, 2, 2, "#e8fbff")


def giant_bear(img, body, dark, belly, eye, blighted=False):
    quadruped(img, body, dark, belly, eye, size="large", ears="round", tail="none",
              fangs=True, snout=dark, mane=dark)
    d = ImageDraw.Draw(img)
    if blighted:
        for x, y in ((10, 16), (16, 14), (20, 19), (8, 20), (23, 17)):
            R(d, x, y, 3, 2, "#8b5ec9")
        R(d, 5, 12, 2, 2, "#8b5ec9")


def mummy(img):
    d = ImageDraw.Draw(img)
    shadow(d, 18)
    R(d, 10, 25, 5, 4, "#9a8464")
    R(d, 18, 25, 5, 4, "#9a8464")
    R(d, 9, 14, 14, 11, "#cdbb8d")
    R(d, 6, 15, 3, 9, "#bfa97f")
    R(d, 23, 15, 3, 9, "#bfa97f")
    R(d, 10, 5, 12, 9, "#d8c69c")
    R(d, 9, 7, 2, 5, "#bfa97f")
    R(d, 21, 7, 2, 5, "#bfa97f")
    for y in (17, 20, 23):
        R(d, 9, y, 14, 1, "#8a7656")
    for y in (7, 10, 12):
        R(d, 10, y, 12, 1, "#b6a07a")
    R(d, 10, 22, 5, 1, "#8a7656")
    R(d, 17, 16, 5, 1, "#8a7656")
    R(d, 11, 8, 3, 2, "#ffd23f")
    R(d, 18, 8, 3, 2, "#ffd23f")
    R(d, 14, 11, 3, 1, "#59452e")
    R(d, 4, 20, 2, 5, "#cdbb8d")
    R(d, 26, 19, 2, 5, "#cdbb8d")
    R(d, 3, 24, 2, 2, "#bfa97f")
    R(d, 27, 23, 2, 2, "#bfa97f")


def morvane(img):
    d = ImageDraw.Draw(img)
    shadow(d, 24)
    # tattered dark robe
    R(d, 8, 12, 16, 13, "#2c2840")
    R(d, 5, 18, 22, 8, "#211d30")
    R(d, 4, 25, 24, 3, "#171425")
    for i, x in enumerate(range(4, 29, 3)):
        R(d, x, 27, 3, 2 if i % 2 else 3, "#4b3a72")
    R(d, 3, 14, 4, 8, "#2c2840")
    R(d, 25, 14, 4, 8, "#2c2840")
    R(d, 3, 21, 4, 3, "#c7b59b")
    R(d, 25, 21, 4, 3, "#c7b59b")
    R(d, 11, 7, 10, 8, "#c7b59b")
    R(d, 12, 11, 8, 4, "#9d8c78")
    R(d, 13, 9, 2, 2, "#c48bff")
    R(d, 17, 9, 2, 2, "#c48bff")
    R(d, 15, 12, 2, 2, "#5a5070")
    # hollow crown
    R(d, 9, 4, 14, 3, "#8a7a5a")
    for cx in (8, 12, 16, 20, 23):
        R(d, cx, 1, 2, 4, "#8a7a5a")
        R(d, cx, 1, 2, 1, "#c48bff")
    R(d, 14, 4, 4, 2, "#c48bff")
    # scepter
    R(d, 27, 7, 2, 21, "#6b563c")
    R(d, 26, 4, 4, 4, "#3e3358")
    R(d, 27, 3, 2, 2, "#c48bff")
    R(d, 25, 24, 6, 2, "#8a7a5a")


def pale_herald(img):
    spirit(img, "#8aa3b5", "#d5e8ef", "#b8f4ff", size="tall", crown=True, horns=True,
           crown_color="#d8e2e8")
    d = ImageDraw.Draw(img)
    R(d, 3, 6, 2, 21, "#aab6c2")
    R(d, 2, 4, 4, 4, "#c7e8f0")
    R(d, 3, 3, 2, 2, "#ffffff")
    R(d, 2, 24, 4, 2, "#7f93a5")


def allip(img):
    d = ImageDraw.Draw(img)
    shadow(d, 10)
    R(d, 12, 6, 8, 8, "#3d3556")
    R(d, 8, 10, 16, 9, "#4a4164")
    R(d, 6, 16, 20, 7, "#362e4c")
    R(d, 9, 22, 14, 4, "#2b2540")
    R(d, 13, 4, 6, 3, "#5d5378")
    R(d, 11, 3, 4, 3, "#3d3556")
    R(d, 17, 3, 4, 3, "#3d3556")
    R(d, 12, 9, 3, 2, "#fff4b8")
    R(d, 18, 9, 3, 2, "#fff4b8")
    R(d, 14, 13, 4, 3, "#1b1729")
    R(d, 15, 14, 2, 2, "#d8b8ff")
    R(d, 4, 15, 2, 4, "#5d5378")
    R(d, 26, 13, 2, 4, "#5d5378")
    R(d, 11, 25, 4, 3, "#2b2540")
    R(d, 17, 24, 4, 4, "#3d3556")


def wyvern(img):
    d = ImageDraw.Draw(img)
    shadow(d, 22)
    R(d, 4, 8, 9, 4, "#5c4a34")
    R(d, 2, 12, 8, 5, "#7a6244")
    R(d, 5, 17, 6, 3, "#4b3c2b")
    R(d, 19, 8, 9, 4, "#5c4a34")
    R(d, 22, 12, 8, 5, "#7a6244")
    R(d, 21, 17, 6, 3, "#4b3c2b")
    R(d, 12, 14, 12, 9, "#7a6244")
    R(d, 14, 18, 8, 4, "#a58a62")
    R(d, 11, 21, 4, 7, "#5c4a34")
    R(d, 21, 21, 4, 7, "#5c4a34")
    R(d, 11, 24, 4, 3, "#4b3c2b")
    R(d, 21, 24, 4, 3, "#4b3c2b")
    R(d, 14, 7, 6, 8, "#7a6244")
    R(d, 10, 5, 12, 6, "#8a704e")
    R(d, 8, 8, 4, 4, "#a58a62")
    R(d, 14, 2, 2, 5, "#d8cfae")
    R(d, 20, 2, 2, 5, "#d8cfae")
    eyes(d, 11, 16, 8, "#ffd23f", 2)
    R(d, 14, 11, 6, 1, "#2b241c")
    # tail with stinger
    R(d, 23, 22, 3, 3, "#5c4a34")
    R(d, 25, 20, 3, 3, "#7a6244")
    R(d, 27, 16, 2, 5, "#4b3c2b")
    R(d, 26, 14, 3, 2, "#d8cfae")


def dragon_turtle(img):
    d = ImageDraw.Draw(img)
    shadow(d, 26)
    R(d, 6, 12, 20, 14, "#3f6b57")
    R(d, 8, 9, 16, 5, "#5c8f72")
    R(d, 4, 16, 24, 8, "#4f8066")
    R(d, 9, 12, 5, 4, "#2f5143")
    R(d, 16, 12, 5, 4, "#2f5143")
    R(d, 13, 17, 6, 4, "#2f5143")
    R(d, 7, 21, 4, 4, "#2f5143")
    R(d, 21, 21, 4, 4, "#2f5143")
    R(d, 9, 3, 8, 7, "#5c8f72")
    R(d, 4, 5, 7, 5, "#6a9e80")
    R(d, 14, 2, 2, 6, "#d8cfae")
    R(d, 19, 2, 2, 6, "#d8cfae")
    eyes(d, 8, 12, 4, "#ffd23f", 2)
    R(d, 5, 7, 5, 1, "#26382f")
    R(d, 3, 8, 2, 3, "#d8cfae")
    R(d, 4, 22, 4, 6, "#3b6a58")
    R(d, 14, 24, 4, 4, "#3b6a58")
    R(d, 24, 22, 4, 6, "#3b6a58")
    R(d, 26, 14, 5, 4, "#5c8f72")
    R(d, 29, 16, 2, 3, "#4f8066")


def fire_elemental(img):
    d = ImageDraw.Draw(img)
    shadow(d, 16)
    R(d, 10, 15, 12, 11, "#d65a2a")
    R(d, 7, 18, 18, 7, "#b84223")
    R(d, 12, 10, 8, 8, "#e88332")
    R(d, 13, 6, 4, 6, "#f2b83d")
    R(d, 15, 3, 2, 5, "#ffe66b")
    R(d, 9, 7, 3, 6, "#e88332")
    R(d, 21, 8, 3, 6, "#d65a2a")
    R(d, 6, 20, 4, 4, "#e88332")
    R(d, 22, 20, 4, 4, "#e88332")
    R(d, 13, 15, 3, 2, "#fff4b8")
    R(d, 18, 15, 3, 2, "#fff4b8")
    R(d, 14, 20, 5, 2, "#6e2a1a")


def water_elemental(img):
    d = ImageDraw.Draw(img)
    shadow(d, 22)
    R(d, 7, 15, 18, 10, "#3e8ab5")
    R(d, 5, 19, 22, 7, "#2f6f94")
    R(d, 12, 10, 9, 8, "#5faed6")
    R(d, 15, 6, 4, 6, "#8bd6ef")
    R(d, 18, 9, 4, 5, "#5faed6")
    R(d, 5, 13, 4, 8, "#5faed6")
    R(d, 23, 13, 4, 8, "#5faed6")
    R(d, 11, 16, 3, 2, "#e8fbff")
    R(d, 18, 16, 3, 2, "#e8fbff")
    R(d, 12, 22, 8, 2, "#1e4e6b")
    R(d, 8, 26, 3, 2, "#8bd6ef")
    R(d, 16, 26, 3, 2, "#8bd6ef")
    R(d, 11, 4, 2, 3, "#8bd6ef")
    R(d, 20, 3, 2, 3, "#8bd6ef")


def air_elemental(img):
    d = ImageDraw.Draw(img)
    shadow(d, 12)
    R(d, 11, 8, 10, 10, "#a7d8df")
    R(d, 8, 11, 16, 7, "#c7edf0")
    R(d, 6, 15, 20, 6, "#8bc4cd")
    R(d, 13, 5, 6, 5, "#d8f6f4")
    R(d, 10, 25, 5, 3, "#6faab5")
    R(d, 18, 24, 5, 4, "#8bc4cd")
    R(d, 12, 12, 3, 2, "#2d5e6a")
    R(d, 18, 12, 3, 2, "#2d5e6a")
    R(d, 15, 16, 2, 1, "#4f8792")
    R(d, 3, 13, 4, 3, "#8bc4cd")
    R(d, 25, 11, 4, 3, "#c7edf0")
    R(d, 4, 22, 3, 3, "#c7edf0")
    R(d, 26, 20, 3, 3, "#8bc4cd")


def imp(img):
    d = ImageDraw.Draw(img)
    shadow(d, 10)
    R(d, 4, 10, 7, 4, "#5c2a3a")
    R(d, 2, 13, 7, 4, "#7a3448")
    R(d, 21, 10, 7, 4, "#5c2a3a")
    R(d, 23, 13, 7, 4, "#7a3448")
    R(d, 11, 9, 10, 9, "#b8423a")
    R(d, 10, 7, 2, 4, "#d8cfae")
    R(d, 20, 7, 2, 4, "#d8cfae")
    eyes(d, 13, 17, 11, "#ffe66b", 2)
    R(d, 13, 14, 6, 1, "#3a1c1f")
    R(d, 12, 18, 8, 7, "#9c3430")
    R(d, 14, 21, 4, 4, "#3a1c1f")
    R(d, 9, 20, 2, 3, "#b8423a")
    R(d, 21, 20, 2, 3, "#b8423a")
    R(d, 15, 25, 2, 4, "#7a2830")
    R(d, 17, 27, 4, 2, "#7a2830")
    R(d, 20, 26, 2, 2, "#d8cfae")


def quasit(img):
    d = ImageDraw.Draw(img)
    shadow(d, 10)
    R(d, 4, 11, 7, 4, "#3f5a5a")
    R(d, 2, 14, 7, 4, "#527878")
    R(d, 21, 11, 7, 4, "#3f5a5a")
    R(d, 23, 14, 7, 4, "#527878")
    R(d, 12, 10, 8, 8, "#7da36a")
    R(d, 9, 6, 2, 5, "#d8cfae")
    R(d, 21, 6, 2, 5, "#d8cfae")
    eyes(d, 13, 17, 12, "#c48bff", 2)
    R(d, 14, 15, 4, 2, "#2e3d2a")
    R(d, 11, 18, 10, 7, "#658a56")
    R(d, 8, 18, 3, 5, "#7da36a")
    R(d, 21, 18, 3, 5, "#7da36a")
    R(d, 12, 24, 3, 3, "#658a56")
    R(d, 17, 24, 3, 3, "#658a56")
    R(d, 15, 25, 3, 3, "#527878")
    R(d, 19, 27, 2, 2, "#d8cfae")


def couatl(img):
    d = ImageDraw.Draw(img)
    shadow(d, 20)
    R(d, 4, 8, 9, 4, "#3e8f9c")
    R(d, 2, 12, 8, 5, "#6fc7cf")
    R(d, 5, 17, 5, 3, "#3e8f9c")
    R(d, 19, 8, 9, 4, "#3e8f9c")
    R(d, 22, 12, 8, 5, "#6fc7cf")
    R(d, 22, 17, 5, 3, "#3e8f9c")
    R(d, 7, 22, 16, 4, "#5fb3b8")
    R(d, 5, 24, 7, 3, "#8fd8d2")
    R(d, 20, 24, 7, 3, "#8fd8d2")
    R(d, 3, 25, 6, 2, "#d6b854")
    R(d, 24, 25, 6, 2, "#d6b854")
    R(d, 11, 12, 10, 11, "#4fa6b0")
    R(d, 13, 17, 6, 4, "#c9e8b0")
    R(d, 13, 3, 7, 10, "#6fc7cf")
    R(d, 10, 3, 12, 6, "#4fa6b0")
    R(d, 8, 5, 4, 4, "#8fd8d2")
    R(d, 14, 0, 2, 4, "#d6b854")
    R(d, 19, 0, 2, 4, "#d6b854")
    eyes(d, 12, 17, 5, "#ffe66b", 2)
    R(d, 13, 8, 6, 1, "#244c50")


def rat_swarm(img):
    d = ImageDraw.Draw(img)
    shadow(d, 14)
    for cx, cy, flip in ((8, 13, 1), (19, 16, -1), (12, 22, 1), (22, 24, -1)):
        R(d, cx - 3, cy, 7, 4, "#7d6a60")
        R(d, cx + (4 if flip > 0 else -5), cy - 1, 4, 4, "#8d7a6f")
        R(d, cx + (6 if flip > 0 else -7), cy, 2, 2, "#d8b8b8")
        R(d, cx + (4 if flip > 0 else -4), cy + 3, 2, 3, "#55463f")
        R(d, cx - 2, cy + 4, 2, 3, "#55463f")
        R(d, cx + (6 if flip > 0 else -6), cy - 2, 1, 2, "#ffd23f")
        R(d, cx + (3 if flip > 0 else -9), cy + 1, 3, 1, "#55463f")


def spider_swarm(img):
    d = ImageDraw.Draw(img)
    shadow(d, 14)
    for cx, cy, c in ((8, 12, "#5c4038"), (20, 15, "#4f5f4f"), (12, 22, "#5c4038"), (23, 24, "#4f5f4f")):
        R(d, cx - 2, cy, 5, 4, c)
        R(d, cx - 4, cy + 1, 2, 1, "#2e2626")
        R(d, cx + 4, cy + 1, 2, 1, "#2e2626")
        R(d, cx - 3, cy + 4, 2, 2, "#2e2626")
        R(d, cx + 2, cy + 4, 2, 2, "#2e2626")
        R(d, cx, cy + 2, 1, 1, "#ff6b3d")
        R(d, cx + 2, cy + 2, 1, 1, "#ff6b3d")


def insect_swarm(img):
    d = ImageDraw.Draw(img)
    shadow(d, 12)
    for cx, cy, c in ((8, 11, "#6b5a36"), (21, 14, "#7a603a"), (12, 21, "#4e6038"), (22, 23, "#6b5a36")):
        R(d, cx - 3, cy, 6, 4, c)
        R(d, cx - 2, cy - 2, 5, 2, "#b8d4e0")
        R(d, cx - 3, cy + 4, 2, 2, "#2e2620")
        R(d, cx + 2, cy + 4, 2, 2, "#2e2620")
        R(d, cx - 1, cy + 1, 2, 1, "#2e2620")
        R(d, cx + 2, cy + 1, 2, 1, "#2e2620")


def draw_monster(img, mid):
    d = ImageDraw.Draw(img)
    # Humanoids
    if mid == "goblin-warrior":
        biped(img, "#5d9c47", "#7a5a35", "#4c5a3c", "#b8483f", size="small", head="goblin",
              ears=True, eye="#ffd23f", weapon="scimitar", weapon_color="#c8ccd0", belt=BROWN)
    elif mid == "hobgoblin":
        biped(img, "#7d6b4a", "#6b4b52", "#3d3a45", "#c99a4a", size="normal", head="orc",
              eye="#ffd23f", weapon="sword", armor=True, shield="#7a4d4a", belt=BROWN)
    elif mid == "hobgoblin-archer":
        biped(img, "#7d6b4a", "#50604a", "#3d3a45", "#b8873f", size="normal", head="orc",
              eye="#ffd23f", weapon="bow", weapon_color=LEATHER, belt=BROWN)
    elif mid == "bandit":
        biped(img, "#d6a07a", "#4f4558", "#292837", "#9c3f42", size="normal",
              weapon="sword", hood="#3d3648", belt=LEATHER)
    elif mid == "duergar":
        biped(img, "#8c99a8", "#5e4a54", "#34313d", "#b6783f", size="dwarf", head="dwarf",
              beard="#6f7785", eye="#ffd23f", weapon="sword", armor=True, belt=BROWN)
    elif mid == "duergar-taskmaster":
        biped(img, "#8c99a8", "#4e3d4c", "#34313d", "#c48b4b", size="dwarf", head="dwarf",
              beard="#596273", eye="#ff9d3f", weapon="maul", armor=True, helmet="#6d7886", belt=BROWN)
    elif mid == "kobold":
        biped(img, "#9a6b3d", "#6b4a58", "#3d2d35", "#c9a25c", size="small", head="kobold",
              eye="#ffd23f", weapon="spear", weapon_color="#b7bdc2")
    elif mid == "kobold-warrior":
        biped(img, "#9a6b3d", "#5c5a4a", "#3d2d35", "#b8483f", size="small", head="kobold",
              eye="#ffd23f", weapon="sword", helmet="#8a8f96", shield="#6b4a3d")
    elif mid == "derro":
        biped(img, "#b6c0bd", "#473b55", "#2a2638", "#8d4a6a", size="small", head="human",
              eye="#d7e8e6", weapon="spear", hair="#d8d6cc", belt="#3b2f4c")
    elif mid == "orc":
        biped(img, "#5e7a43", "#6a4b38", "#3b2e2a", "#b8483f", size="normal", head="orc",
              eye="#ffcf3f", weapon="axe", tusks=True, belt=BROWN)
    elif mid == "orc-brute":
        biped(img, "#526d3b", "#54402f", "#332a26", "#9c3f42", size="big", head="orc",
              eye="#ff8f3f", weapon="greataxe", tusks=True, armor=True, belt=BROWN)
    elif mid == "ogre":
        biped(img, "#8b7a5a", "#6a553f", "#463d33", "#7a4d3b", size="giant", head="orc",
              eye="#ffcf3f", weapon="club", tusks=True, belt=BROWN)
    elif mid == "ogre-mage":
        biped(img, "#7384a7", "#3b4670", "#242a42", "#e9b94a", size="giant", head="orc",
              eye="#7de1ff", weapon="club", magic="#5ec8ff", armor=True, helmet="#6b5b8f",
              tusks=True, belt="#5a4c78")
    elif mid == "skeleton":
        biped(img, BONE, "#34313d", BONE, "#817458", size="normal", skull=True, ribs=True,
              weapon="sword", weapon_color="#8f979f", belt="#3a3442")
    elif mid == "skeleton-warrior":
        biped(img, BONE, "#5d6674", BONE, "#9c3f42", size="normal", skull=True, armor=True,
              weapon="sword", shield="#5b6574", helmet="#7e8794")
    elif mid == "skeleton-champion":
        biped(img, BONE, "#6d7286", "#4d5070", "#d6a33f", size="big", skull=True, armor=True,
              weapon="sword", cape="#5c304f", crown=True, shield="#777b91")
    elif mid == "zombie":
        biped(img, "#7d9678", "#5c525f", "#3e3944", "#6f5a5a", size="normal",
              eye="#d8e6c8", zombie=True, belt="#493d3a")
    elif mid == "ghoul":
        biped(img, "#8a9c8a", "#4a4354", "#302c3b", "#841f2d", size="normal", claws=True,
              eye="#ff5540", zombie=True, hunched=True)
    elif mid == "wight":
        biped(img, "#89959e", "#3f4a5c", "#272c3d", "#6d4d75", size="normal", armor=True,
              eye="#ff4f3f", weapon="sword", weapon_color="#9aa3ad", hood=None, helmet="#506078")
    elif mid == "animated-armor":
        biped(img, "#8b93a2", "#6f798a", "#4b5264", "#c7a25c", size="normal", head="human",
              eye="#6bd3ff", armor=True, helmet="#8b93a2", weapon="sword", shield="#778194", belt=BROWN)

    # Spirits
    elif mid == "wraith":
        spirit(img, "#4d7a73", "#7bc6a7", "#b8ffe0", size="normal")
    elif mid == "dread-wraith":
        spirit(img, "#273b56", "#4f86a6", "#9ce4ff", size="tall", crown=True, horns=True,
               crown_color="#6fa8b8")
    elif mid == "specter":
        spirit(img, "#38547f", "#6bb9e8", "#d1f3ff", size="small")
    elif mid == "ghost":
        spirit(img, "#9fb3bd", "#d9f1f2", "#33495c", size="normal")
    elif mid == "shadow":
        spirit(img, "#242435", "#55507d", "#c48bff", size="normal", horns=False)
    elif mid == "poltergeist":
        spirit(img, "#5f7382", "#9ec7c7", "#e8ff7d", size="small", objects=True)

    # Dragons
    elif mid == "young-red-dragon":
        dragon(img, "#b54132", "#e0a05c", "#7a2a26", "#ffd23f")
    elif mid == "young-blue-dragon":
        dragon(img, "#3c6dab", "#9bbbe0", "#28497a", "#d6f6ff")

    # Beasts / animals / vermin
    elif mid == "wolf":
        quadruped(img, "#7d8a9a", "#4c5668", "#b8c0ca", "#ffd23f", size="normal",
                  fangs=True, mane="#5c6676")
    elif mid == "dire-wolf":
        quadruped(img, "#5f6e80", "#3b4556", "#9aa8ba", "#ffb03f", size="large",
                  fangs=True, mane="#323b4b")
    elif mid == "worg":
        quadruped(img, "#5a4a52", "#342b36", "#87747c", "#ff7b3f", size="large",
                  fangs=True, mane="#2b232b")
    elif mid == "goblin-dog":
        quadruped(img, "#8c7d4a", "#5c502f", "#b7a567", "#ffd23f", size="small",
                  fangs=True, ears="point")
    elif mid == "giant-rat":
        quadruped(img, "#8a7566", "#56483f", "#b5a090", "#c8483f", size="small",
                  ears="round", tail="thin", fangs=True)
    elif mid == "giant-spider":
        spider(img, "#6d4a3c", "#38282e", "#ff6b3d", size="normal", mark="#a43e3e")
    elif mid == "hunting-spider":
        spider(img, "#4f5f52", "#283630", "#ffd23f", size="small", mark="#b9d86a")
    elif mid == "giant-bat":
        bat(img, "#5c4a66", "#342b40", "#ffd23f")
    elif mid == "stirge":
        stirge(img)
    elif mid == "giant-centipede":
        centipede(img, "#8f6b4d", "#533b30", "#ffd23f")
    elif mid == "cave-scorpion":
        scorpion(img, "#6f6a78", "#37353f", "#ff8f3f")
    elif mid == "giant-ant":
        giant_ant(img)
    elif mid == "ankheg":
        centipede_like_ankheg(img)
    elif mid == "rust-monster":
        rust_monster(img)
    elif mid == "gray-ooze":
        ooze(img, "#7b8794", "#4c5662", "#ffd23f")
    elif mid == "giant-owl":
        owl(img)
    elif mid == "cockatrice":
        cockatrice(img)
    elif mid == "raven-swarm":
        raven_swarm(img)
    elif mid == "basilisk":
        basilisk(img)

    # Sylvanwood / Silvanor
    elif mid == "giant-wasp":
        wasp(img)
    elif mid == "giant-mantis":
        mantis(img)
    elif mid == "giant-leech":
        leech(img)
    elif mid == "bat-swarm":
        bat_swarm(img)
    elif mid == "dryad":
        dryad(img)
    elif mid == "nymph":
        nymph(img)
    elif mid == "grig":
        tiny_fey(img, "#88b06a", "#3e5a36", "#6b8f4d", "#b8d4e0", "#e8b83a", "fiddle")
    elif mid == "pixie":
        tiny_fey(img, "#f0c8d8", "#e86a9a", "#7fc4cf", "#d8f6f4", "#ffe36b", "spark")
    elif mid == "sprite":
        tiny_fey(img, "#a6c48a", "#4f7a3e", "#5d8f4b", "#d8ecc7", "#c7a25c", "dart")
    elif mid == "satyr":
        satyr(img)
    elif mid == "treant":
        treant(img)
    elif mid == "assassin-vine":
        assassin_vine(img)
    elif mid == "shambling-mound":
        shambling_mound(img)
    elif mid == "will-o-wisp":
        will_o_wisp(img)
    elif mid == "giant-bear":
        giant_bear(img, "#6b4b34", "#3e2c20", "#9a7757", "#ffd23f", False)
    elif mid == "giant-boar":
        boar(img, "#5c4636", "#33251d", "#826650", "#ffd23f")
    elif mid == "blighted-bear":
        giant_bear(img, "#566b58", "#2e3a35", "#8aa38c", "#d08bff", True)
    elif mid == "blighted-boar":
        boar(img, "#64546b", "#372e3f", "#8f8198", "#d08bff", blighted=True)
    elif mid == "banshee":
        banshee(img)

    # Alden / Crownlands / Hollow Deep
    elif mid == "brigand":
        biped(img, "#d0a078", "#7a4b3e", "#332a2c", "#9c3f42", size="normal",
              weapon="axe", hair="#3a2a22", belt=BROWN)
    elif mid == "highwayman":
        biped(img, "#d0a078", "#313a55", "#262a3d", "#b8873f", size="normal",
              weapon="bow", weapon_color=LEATHER, hood="#28324a", cape="#39445f", belt=BROWN)
    elif mid == "cultist":
        biped(img, "#d6b49a", "#4c3a60", "#2c2638", "#d6a33f", size="normal",
              weapon="dagger", hood="#3c2d50", magic="#e8b94a", belt="#4b3b50")
    elif mid == "zealot":
        biped(img, "#d0a078", "#a8433f", "#3a3138", "#e2b34f", size="normal",
              weapon="maul", armor=True, helmet="#caa34a", belt=BROWN)
    elif mid == "dawnwarden-knight":
        biped(img, "#cfa07a", "#8b95a3", "#3d4a68", "#d6a33f", size="normal",
              weapon="sword", armor=True, helmet="#9aa4b2", shield="#3f5d92",
              cape="#3d5a8c", eye="#26364f", belt=BROWN)
    elif mid == "ghast":
        biped(img, "#9aa6a0", "#42435a", "#292b3a", "#7a2534", size="normal",
              claws=True, eye="#ff5540", zombie=True, hunched=True, belt="#3a3348")
    elif mid == "vampire-spawn":
        biped(img, "#c7c2cf", "#4b2738", "#221c2d", "#9c2f45", size="normal",
              claws=True, eye="#ff4f4f", hair="#1f1b28", belt="#2d2435")
    elif mid == "revenant":
        biped(img, BONE, "#55606b", "#37404b", "#4f8a8a", size="normal",
              skull=True, armor=True, weapon="sword", cape="#324350", eye="#8fe6d8",
              helmet="#6b7782")
    elif mid == "mummy":
        mummy(img)
    elif mid == "graveknight":
        biped(img, "#b9b3c4", "#28273b", "#181725", "#8a6aa8", size="big",
              armor=True, helmet="#3a3852", horns=True, cape="#3a2548", eye="#c48bff",
              weapon="sword", weapon_color="#a7a4b8", belt="#2b2438")
    elif mid == "pale-herald":
        pale_herald(img)
    elif mid == "morvane":
        morvane(img)

    # Blighted North / wider world
    elif mid == "allip":
        allip(img)
    elif mid == "mohrg":
        biped(img, "#b6b09a", "#3f3a4d", "#282533", "#7a2a3a", size="normal",
              skull=True, claws=True, zombie=True, hunched=True, belt="#3a2d33")
        R(ImageDraw.Draw(img), 15, 14, 2, 7, "#b84a5a")
    elif mid == "hill-giant":
        biped(img, "#7a7d5a", "#6b5137", "#40392e", "#8f4a35", size="giant", head="orc",
              eye="#ffd23f", weapon="club", tusks=True, hair="#3e3a28", belt=BROWN)
    elif mid == "frost-giant":
        biped(img, "#8ba9c7", "#4a5d82", "#2d3852", "#d8e6f0", size="giant", head="orc",
              eye="#9ce4ff", weapon="axe", weapon_color="#c7e8f2", armor=True, helmet="#6c86a8",
              beard="#e8f0f4", cape="#d8e6f0", belt="#3a4a66")
    elif mid == "winter-wolf":
        quadruped(img, "#d8e8f0", "#7f9bb0", "#eef6fa", "#7de1ff", size="large",
                  fangs=True, mane="#b7cfdd")
    elif mid == "forest-drake":
        dragon(img, "#4f7a3e", "#a8c27a", "#33502a", "#ffd23f", horn="#d8cfae")
    elif mid == "shadow-drake":
        dragon(img, "#3b2d55", "#6f5c8f", "#241b38", "#c48bff", horn="#9c8ab8")
    elif mid == "wyvern":
        wyvern(img)
    elif mid == "dragon-turtle":
        dragon_turtle(img)
    elif mid == "adult-red-dragon":
        dragon(img, "#8f2a25", "#e0a05c", "#5e1c1c", "#ffe66b", horn="#d6b854")
    elif mid == "adult-blue-dragon":
        dragon(img, "#244f8a", "#9bbbe0", "#18335e", "#d6f6ff", horn="#e8ecf0")
    elif mid == "winter-witch":
        biped(img, "#d8dce8", "#4a6484", "#2c3448", "#a7d8df", size="normal",
              head="human", weapon="staff", weapon_color="#8bd6ef", magic="#8bd6ef",
              hood="#3b4f6b", cape="#6b8fae", eye="#7de1ff", belt="#2f3b52")
    elif mid == "ice-troll":
        biped(img, "#8fb5c4", "#5a6f82", "#34414f", "#a7d8df", size="big", head="orc",
              eye="#9ce4ff", weapon="club", weapon_color="#c7e8f2", tusks=True,
              magic="#8bd6ef", belt="#3a4a5c")
    elif mid == "fire-elemental":
        fire_elemental(img)
    elif mid == "water-elemental":
        water_elemental(img)
    elif mid == "air-elemental":
        air_elemental(img)
    elif mid == "imp":
        imp(img)
    elif mid == "quasit":
        quasit(img)
    elif mid == "dretch":
        biped(img, "#8a8a52", "#5c4436", "#3a3028", "#7a3a4a", size="normal",
              head="orc", claws=True, hunched=True, eye="#ffcf3f", belt=BROWN)
    elif mid == "couatl":
        couatl(img)
    elif mid == "barghest":
        quadruped(img, "#3a3440", "#1f1b27", "#5e5668", "#ff6b3d", size="large",
                  fangs=True, mane="#191620")
    elif mid == "gelatinous-cube":
        d = ImageDraw.Draw(img)
        shadow(d, 22)
        R(d, 7, 13, 18, 16, "#4fa6b0")
        R(d, 9, 11, 14, 4, "#7fc4cf")
        R(d, 7, 13, 18, 2, "#a5dbe2")
        R(d, 9, 18, 14, 8, "#3e8a96")
        R(d, 12, 15, 5, 4, "#8fd8d2")
        R(d, 18, 20, 3, 3, "#2d6f7c")
        R(d, 11, 22, 4, 3, "#d8cfae")
        R(d, 17, 24, 2, 2, "#8fd8d2")
        eyes(d, 12, 18, 18, "#ffe66b", 2)
        R(d, 14, 22, 5, 1, "#2d5e66")
    elif mid == "ochre-jelly":
        ooze(img, "#b9963f", "#75602b", "#ffe66b")
    elif mid == "black-pudding":
        ooze(img, "#2a2a3a", "#171824", "#c48bff")
    elif mid == "rat-swarm":
        rat_swarm(img)
    elif mid == "spider-swarm":
        spider_swarm(img)
    elif mid == "insect-swarm":
        insect_swarm(img)

    # Constructs / elementals / gargoyle
    elif mid == "animated-statue":
        statue_construct(img, "#89909e", "#4d5565", "#b9c0cc", "#6bd3ff", size="normal",
                         moss="#4b7a4b", cracks=True)
    elif mid == "animated-object":
        animated_object(img)
    elif mid == "stone-golem":
        golem(img, "#858b96", "#4f5560", "#ffcf3f", big=True)
    elif mid == "clay-golem":
        golem(img, "#9a7b62", "#5f4a3d", "#ffd23f", big=False)
    elif mid == "earth-elemental":
        earth_elemental(img)
    elif mid == "gargoyle":
        gargoyle(img)
    elif mid == "xorn":
        xorn(img)
    else:
        raise ValueError(f"No sprite drawing defined for monster '{mid}'")


def apply_variant_template(base, template_id):
    if template_id == "young":
        img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
        small = base.resize((22, 22), Image.Resampling.NEAREST)
        img.alpha_composite(small, (5, 7))
        return img
    if template_id == "swarm":
        img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
        small = base.resize((13, 13), Image.Resampling.NEAREST)
        for ox, oy in ((2, 3), (17, 2), (3, 17), (17, 17)):
            img.alpha_composite(small, (ox, oy))
        return img

    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    source = base.load()
    target = img.load()
    for y in range(32):
        for x in range(32):
            r, g, b, a = source[x, y]
            if a == 0:
                continue
            if template_id == "elite":
                target[x, y] = (min(255, int(r * 1.15) + 25), min(255, int(g * 1.05) + 15), min(255, int(b * 0.8) + 5), a)
            elif template_id == "ancient":
                target[x, y] = (min(255, int(r * 0.85)), min(255, int(g * 0.8)), min(255, int(b * 0.65)), a)
            elif template_id == "blighted":
                target[x, y] = (min(255, int(r * 0.75) + 25), min(255, int(g * 0.7) + 15), min(255, int(b * 0.85) + 45), a)
            elif template_id == "skeletal":
                lum = int(0.3 * r + 0.59 * g + 0.11 * b)
                if lum > 160:
                    color = (232, 228, 208)
                elif lum > 85:
                    color = (184, 176, 150)
                elif lum > 38:
                    color = (112, 104, 88)
                else:
                    color = (38, 36, 46)
                target[x, y] = (*color, a)
            else:
                target[x, y] = (r, g, b, a)

    d = ImageDraw.Draw(img)
    if template_id == "elite":
        R(d, 11, 2, 10, 2, "#f2c94c")
        for cx in (10, 14, 18, 21):
            R(d, cx, 0, 2, 3, "#f2c94c")
        R(d, 15, 3, 2, 2, "#c94b3f")
        R(d, 13, 6, 6, 1, "#ffe68a")
    elif template_id == "ancient":
        R(d, 9, 1, 14, 3, "#d6b854")
        for cx in (8, 12, 16, 20, 23):
            R(d, cx, 0, 2, 4, "#d6b854")
        R(d, 15, 4, 2, 2, "#e08a3a")
        R(d, 14, 6, 4, 1, "#ffe68a")
    elif template_id == "blighted":
        for px, py in ((7, 13), (22, 11), (18, 22), (10, 24), (24, 18), (13, 6)):
            R(d, px, py, 2, 2, "#c48bff")
            R(d, px, py, 1, 1, "#8b5ec9")
    elif template_id == "skeletal":
        R(d, 13, 10, 2, 2, "#171425")
        R(d, 18, 10, 2, 2, "#171425")
        R(d, 15, 14, 4, 1, "#4a4338")
    return img


def main():
    import json
    SRC.mkdir(parents=True, exist_ok=True)
    monsters_dir = ROOT / "PathfinderQuest" / "Assets" / "Json" / "Monsters"
    variants_dir = ROOT / "PathfinderQuest" / "Assets" / "Json" / "MonsterVariants"

    def render_base(mid):
        img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
        if mid == "troll":
            biped(img, "#6f8f52", "#6b563c", "#3e4a32", "#8a3f3f", size="big", head="orc",
                  eye="#ffb03f", weapon="club", tusks=True, belt=BROWN)
        else:
            draw_monster(img, mid)
        return img

    monster_ids = sorted(
        json.loads(path.read_text(encoding="utf-8"))["id"]
        for path in monsters_dir.glob("*.json")
        if path.name != "schema.json"
    )
    for mid in monster_ids:
        render_base(mid).save(SRC / f"monster-{mid}.png")

    variants = sorted(
        (json.loads(path.read_text(encoding="utf-8")) for path in variants_dir.glob("*.json") if path.name != "schema.json"),
        key=lambda variant: variant["id"],
    ) if variants_dir.exists() else []
    for variant in variants:
        base_img = render_base(variant["baseMonsterId"])
        img = apply_variant_template(base_img, variant["templateId"])
        img.save(SRC / f"monster-{variant['id']}.png")

    print(f"Generated {len(monster_ids)} base monster sprites and {len(variants)} variant sprites in {SRC}")


if __name__ == "__main__":
    main()
