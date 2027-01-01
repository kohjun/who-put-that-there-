"""0.47 Game View 원본에서 시계 잔량, 숫자 칸 전환과 옛 단축키 막대의 재등장을 검사한다."""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image

INK = (17, 41, 78)
MINT = (83, 237, 195)
GOLD = (255, 201, 51)


def read(folder, key):
    with Image.open(folder / (key + '.png'), formats=['PNG']) as image:
        if image.size != (1280, 720):
            raise ValueError(f'{key}의 원본 크기를 확인하세요.')
        return np.asarray(image.convert('RGB'), dtype=np.int16)


def has_color(region, rgb):
    return np.max(np.abs(region - rgb), axis=-1) <= 3


def ring_fill(frame, color):
    # 바늘과 두 경계의 앤티앨리어싱을 제외하고 호의 안쪽만 측정한다.
    y, x = np.ogrid[0:80, 0:80]
    radius = np.hypot(x + .5 - 40, y + .5 - 40)
    inner = frame[18:98, 600:680][(radius >= 19) & (radius <= 25)]
    return has_color(inner, color).mean()


def check(folder):
    baseline = None
    for key, tint, expected in (
        ('film/Pack_012', MINT, 1.0),
        ('77_Half', MINT, .50),
        ('78_Finish', GOLD, .15),
    ):
        frame = read(folder, key)
        fill = ring_fill(frame, tint)
        print(f'{key} 시계 {fill:.1%}')
        if abs(fill - expected) > .035:
            raise ValueError(f'{key} 잔량이 기대 범위를 벗어났습니다.')
        if has_color(frame[658:686, 400:880], INK).mean() > .60:
            raise ValueError(f'{key} 하단에 넓은 남색 막대가 있습니다.')

        # 이 시나리오에서 출발과 절반 지점은 16/0, 완주 장면만 12/4다.
        # 수는 방의 PlayMode 단언으로 검사한다. 여기서는 두 칸이 각각 다시 그려지는지만 본다.
        icons = [frame[32:72, x:x+40] for x in (1058, 1155)]
        digits = [frame[34:70, x:x+44] for x in (1099, 1196)]
        if baseline is None:
            # 넓은 민트 로봇과 가는 금색 깃대의 면적은 다르다. 깃대와 흰 체크를 각각 확인한다.
            if (has_color(icons[0], MINT).sum() < 350 or
                    has_color(icons[1], GOLD).sum() < 55 or
                    has_color(icons[1], (255, 255, 255)).sum() < 80):
                raise ValueError('주자 또는 깃발 아이콘 색이 부족합니다.')
            baseline = icons, digits
        else:
            for old, new in zip(baseline[0], icons):
                if not np.array_equal(old, new):
                    raise ValueError(f'{key} 아이콘 위치가 달라졌습니다.')
            for old, new in zip(baseline[1], digits):
                changed = np.any(old != new, axis=-1).sum()
                if (key == '78_Finish' and changed < 30) or (key == '77_Half' and changed > 0):
                    raise ValueError(f'{key} 주행 또는 완주 숫자 칸을 확인하세요.')


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('folder', type=Path, help='film 폴더를 포함한 Unity 촬영 원본 경로')
    check(cli.parse_args().folder)
