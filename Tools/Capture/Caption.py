"""Unity 촬영 원본을 보존하고 검토용 정보를 별도 출력한다. Python 3.10+, Pillow 10+."""
from functools import lru_cache
from pathlib import Path
from sys import argv

from PIL import Image, ImageDraw, ImageFont

FONT = Path(__file__).resolve().parents[2] / "Assets/_Project/Art/Fonts/Pretendard-Bold.ttf"
INK = "#102B49"
CREAM = "#FFFFF4"
PEACH = "#FF7E4B"
GOLD = "#FFCF46"
MINT = "#66F2CF"
LILAC = "#D4B5FF"


@lru_cache(maxsize=64)
def face(size):
    return ImageFont.truetype(str(FONT), size=size)


def render(root, row):
    name, cut, *data = row.split("\t")
    path = root / (name + ".jpg")
    path.parent.mkdir(exist_ok=True)
    with Image.open(root / "raw" / (name + ".jpg")) as source:
        image = source.convert("RGB")
    width, height = image.size
    # 원본 픽셀을 유지한다. 반투명 표식만 두 배 해상도로 그렸다가 합성한다.
    layer = Image.new("RGBA", (width * 2, height * 2))
    pen = ImageDraw.Draw(layer)
    scale = width * 2 / 960

    def box(x, y, w, h, color, radius=12):
        pen.rounded_rectangle(tuple(round(v * scale) for v in (x, y, x+w, y+h)),
                              fill=color, radius=round(radius * scale))

    def label(x, y, value, size, color=INK, anchor="lm"):
        font = face(round(size * scale))
        pen.text((round(x * scale), round(y * scale)), value, fill=color,
                 font=font, anchor=anchor)

    def pill(x, y, w, h, color, radius=12):
        box(x, y + 3, w, h, "#0C1D3E50", radius)
        box(x, y, w, h, color, radius)

    if cut == "Tour":
        title, english = data
        pill(25, 426, 230, 84, INK, 15)
        box(39, 440, 4, 56, GOLD, 2)
        label(55, 450, english.upper(), 13, MINT)
        label(54, 482, title, 26, CREAM)
    else:
        chip = {"Build": "설치", "Impact": "주행", "Leaders": "결승"}[cut]
        pill(24, 23, 187, 42, INK)
        box(30, 29, 52, 30, GOLD, 9)
        label(56, 43, chip, 16, anchor="mm")
        label(93, 43, "Sky Factory", 16, CREAM)
    pill(803, 23, 133, 32, INK, 10)
    label(816, 38, "WPTT", 14, GOLD)
    label(865, 38, "촬영 모드", 12, CREAM)

    if cut == "Build":
        uv, balance, cost, status = data
        x, y = map(float, uv.split(","))
        x, y = round(960 * x), round(540 * y)
        placed = status == "placed"
        pill(24, 79, 155, 33, CREAM, 10)
        label(37, 94, "남은 설치 코인", 14)
        box(133, 83, 37, 25, GOLD, 8)
        label(151, 95, balance, 16, anchor="mm")
        pill(300, 463, 360, 50, INK)
        label(317, 487, "회전 망치", 20, CREAM)
        label(437, 487, cost + " 코인", 16, GOLD)
        box(519, 470, 133, 36, MINT, 10)
        label(585, 487, "설치 완료" if placed else "설치 가능", 16, anchor="mm")
        if not placed:
            px, py = x + 18, y + 6
            points = [(0, 0), (23, 15), (14, 16), (19, 26), (13, 29), (8, 19), (1, 26)]
            coords = [((px + dx)*scale, (py + dy)*scale) for dx, dy in points]
            pen.polygon(coords, fill=CREAM, outline=INK, width=max(1, round(2*scale)))
    elif cut == "Impact":
        age = int(data[0])
        if age < 0:
            pill(24, 460, 196, 51, GOLD)
            label(122, 485, "회전 망치 접근 중", 18, anchor="mm")
        elif age < 28:
            pill(24, 442, 251, 70, INK)
            label(40, 462, "자기 함정에 피격", 13, GOLD)
            label(39, 490, "누가 여기다 놨어?", 22, CREAM)
    elif cut == "Leaders":
        for k, row in enumerate(data):
            px, py, rank, nick, place = row.split(",")
            x = min(905, max(55, round(960 * float(px))))
            y = min(449, max(86, round(540 * float(py)) - 34))
            color = [PEACH, MINT, LILAC][k]
            pill(x - 42, y, 84, 30, INK, 10)
            box(x - 38, y + 4, 26, 22, color, 7)
            label(x - 25, y + 14, rank, 15, anchor="mm")
            label(x + 13, y + 14, nick, 14, CREAM, "mm")
            pen.polygon([(scale * u, scale * v) for u, v in
                         [(x - 6, y + 28), (x + 6, y + 28), (x, y + 35)]], fill=INK)
        if all(row.endswith((",1", ",2", ",3")) for row in data):
            pill(399, 470, 162, 39, GOLD)
            label(480, 488, "전원 완주!", 18, anchor="mm")

    layer = layer.resize(image.size, Image.Resampling.LANCZOS)
    image.paste(layer, mask=layer.getchannel("A"))
    image.save(path, quality=97, subsampling=0)


if __name__ == "__main__":
    folder = Path(argv[1])
    rows = (folder / "frames.txt").read_text(encoding="utf-8-sig").splitlines()
    for line in rows:
        render(folder, line)
    print("촬영 표식", len(rows), "장")
