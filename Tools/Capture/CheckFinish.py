"""0.57 주행판을 같은 카메라에서 찍은 네 장으로 점검한다. 분포 폭은 품질 점수가 아니다."""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image

# UiReel.StudyFinish가 한 틱에서 저장한 평균색, 인쇄, 상세 마감과 양쪽을 모두 켠 장면.
STUDIES = ((84, 20, '사탕 조립소'), (87, 22, '비눗방울 만'), (90, 23, '한밤의 작업장'))


def floor(folder, index):
    file = folder / f'{index}_Drive.png'
    with Image.open(file, formats=['PNG']) as image:
        if image.size != (1280, 720):
            raise ValueError(f'{file} 1280×720 Game View 원본이 필요합니다.')
        return np.asarray(image.crop((128, 600, 1152, 720)).convert('RGB'), dtype=np.float32)


def spread(frame):
    luma = frame @ np.array([.2126, .7152, .0722], dtype=np.float32)
    low, high = np.percentile(luma, [5, 95])
    return high - low


def check(folder, previous=None):
    for start, index, name in STUDIES:
        base, ink, relief = (floor(folder, start + i) for i in range(3))
        full = floor(folder, index)
        for layer, off, on in (('인쇄', base, ink), ('상세 마감', base, relief),
                               ('결합 후 인쇄', relief, full), ('결합 후 마감', ink, full)):
            if np.array_equal(off, on):
                raise ValueError(f'{name} {layer} 설정을 바꿔도 바닥 픽셀이 같습니다.')
        print(f'{name} 하단 명도 폭  평균색 {spread(base):.2f}  인쇄 {spread(ink):.2f}  '
              f'상세 마감 {spread(relief):.2f}  모두 {spread(full):.2f}')
    if previous:
        for i in range(20, 32):
            print(f'{i}_Drive  이전 {spread(floor(previous, i)):.2f}  현재 {spread(floor(folder, i)):.2f}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('--previous', type=Path)
    args = parser.parse_args()
    check(args.folder, args.previous)
