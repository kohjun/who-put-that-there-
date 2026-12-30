"""Unity Game View의 1280×720 원본에서 긴 남색 UI 테두리를 검사한다."""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image

from Compare035 import VERSIONS, shots


OUTLINED = {'02_Lobby', '08_LobbyFull', '07_Settings', '03_Shop', '11_Shop', '12_Shop'}


def count_lines(ink):
    # 2~4px 남색 띠의 시작점만 남긴다. 넓은 단색 패널과 이름표는 제외한다.
    rows = np.pad(ink, ((6, 9), (0, 0)))

    def row(delta):
        return rows[6 + delta:6 + delta + len(ink)]

    start = ~row(-6) & ~row(-1) & row(0) & row(1) & ~row(9)
    thin = start & ~(row(2) & row(3) & row(4))
    # 양 끝을 0으로 채워 화면 바깥까지 이어지는 선의 길이도 계산한다.
    changes = np.diff(np.pad(thin, ((0, 0), (1, 1))).astype(np.int8), axis=1)
    lengths = np.where(changes == -1)[1] - np.where(changes == 1)[1]
    return int(np.count_nonzero(lengths >= 60))


def measure(file):
    with Image.open(file, formats=['PNG']) as image:
        if image.size != (1280, 720):
            raise ValueError(f'{file} 크기를 확인하세요. 1280×720만 지원합니다.')
        red, green, blue = np.asarray(image.convert('RGB')).transpose(2, 0, 1)
    ink = (red == 17) & (green == 41) & (blue == 78)
    return count_lines(ink) + count_lines(ink.T)


def check(folder, previous=None, release='038'):
    unexpected = []
    for _, _, key, pair in shots(release):
        name = key + '.png'
        count = measure(folder / name)
        before = f'{measure(previous / name):>2} → ' if previous and pair else ''
        print(f'{name:<22}{before}{count:>2}')
        if bool(count) != (key in OUTLINED):
            unexpected.append(key)
    if unexpected:
        raise SystemExit('UI 윤곽선을 확인하세요. ' + ', '.join(unexpected))


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('folder', type=Path, help='촬영 원본 폴더')
    cli.add_argument('--release', choices=VERSIONS[VERSIONS.index('038'):], default='038',
                     help='촬영 버전. 이전 폴더와 비교할 때 각 버전에 포함된 화면만 검사합니다.')
    cli.add_argument('--previous', type=Path, help='직전 버전의 촬영 원본 폴더')
    args = cli.parse_args()
    check(args.folder, args.previous, args.release)
