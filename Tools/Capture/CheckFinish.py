"""같은 카메라에서 찍은 마감별 사진과 해상도별 사진을 점검한다. 분포 폭은 품질 점수가 아니다."""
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


# 0.58에서 한 틱에 두 번 렌더한 사진만 묶는다. 다른 버전의 캡처를 섞지 않는다.
PHOTOS = (
    ('93_Wave', '14_Wave'), ('94_Cheer', '15_Cheer'),
    ('95_Course', 'film/Run1_059'), ('96_Course', 'film/Run2_020'),
    ('97_Course', 'film/Run3_062'), ('98_Course', 'film/Pack_012'),
    ('99_Drive', '27_Drive'),
)


def check_photos(folder):
    def center(key, size):
        file = folder / f'{key}.png'
        with Image.open(file, formats=['PNG']) as image:
            if image.size != size:
                raise ValueError(f'{file} {size[0]}×{size[1]} 원본이 필요합니다.')
            # 경기 HUD가 없는 화면 중앙만 축소해서 대조한다.
            region = image.convert('RGB').resize((160, 90), Image.Resampling.BOX).crop((40, 20, 120, 70))
            pixels = np.asarray(region, dtype=np.float32)
            if np.all(pixels == pixels[0, 0]):
                raise ValueError(f'{file} 중앙이 단색입니다.')
            return pixels

    references = {key: center(key, (1280, 720)) for _, key in PHOTOS}
    for key, expected in PHOTOS:
        high = center(key, (1920, 1080))
        distance = {name: np.abs(high - pixels).mean() for name, pixels in references.items()}
        closest = min(distance, key=distance.get)
        if closest != expected or list(distance.values()).count(distance[closest]) != 1:
            raise ValueError(f'{key}의 구도가 {expected}에 대응하는지 확인하세요. 가장 가까운 장면 {closest}')
        print(f'{key}  {expected}  중앙 RGB 평균 절대 차이 {distance[expected]:.2f}')


def print_edges(folder, start, index):
    # 같은 자세와 같은 요철에서 인쇄를 평균색으로 바꿨을 때 사라지는 이웃 픽셀의 색차만 잰다.
    # 카메라 구도가 바뀌면 단순한 전후 차이에 건물, 그림자나 캐릭터가 함께 들어간다.
    ink = floor(folder, index) - floor(folder, start + 2)
    return .5 * sum(float(np.abs(np.diff(ink, axis=axis)).mean()) for axis in (0, 1))


def check_passages(folder, previous=None):
    from Routes import PASSAGES, sequence

    def photo(path, size):
        with Image.open(path, formats=['PNG']) as frame:
            if frame.size != size:
                raise ValueError(f'{path} 원본 크기 불일치')
            pixels = np.asarray(frame.convert('RGB').resize((128, 72), Image.Resampling.BOX), dtype=np.float32)
            if pixels.max() - pixels.min() < 5:
                raise ValueError(f'{path}에 화면이 기록되지 않았습니다.')
            return pixels

    for i, (prefix, count, rate, label) in enumerate(PASSAGES):
        sequence(folder, prefix, count, rate)
        entrance = photo(folder / f'{52+i:02}_Drive.png', (1920, 1080))
        interior = photo(folder / f'{32+i:02}_Drive.png', (1920, 1080))
        frames = [photo(folder / 'film' / f'{prefix}{n:03}.png', (1280, 720)) for n in (0, 6, 59)]
        if np.array_equal(frames[0], frames[2]) or np.array_equal(entrance, interior):
            raise ValueError(f'{label} 입구와 주행 장면이 같습니다.')
        # 13번 틱 직후 기록한 1080p와 같은 시점인 6번 720p를 비교한다.
        # 화면 상단의 한시적 맵 이름과 왼쪽 발동 안내는 고해상도 사진에 포함되지 않는다.
        delta = [np.abs(interior[12:, 36:] - frame[12:, 36:]).mean() for frame in frames]
        if delta[1] >= min(delta[0], delta[2]):
            raise ValueError(f'{label} 내부 사진과 {prefix}006의 촬영 시점을 확인하세요.')
        print(f'{label}  {prefix}006  해상도 간 평균 RGB 차이 {delta[1]:.2f}')
    if previous:
        for start, index, name in STUDIES:
            a, b = (print_edges(source, start, index) for source in (previous, folder))
            print(f'{name}  하단 인쇄의 이웃 픽셀 색차  이전 {a:.3f}  현재 {b:.3f}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('--previous', type=Path)
    parser.add_argument('--photos', action='store_true', help='0.58에서 추가한 1080p 일곱 장의 크기와 구도 확인')
    parser.add_argument('--passages', action='store_true', help='0.60 통로 13곳의 사진과 주행 시퀀스 확인')
    args = parser.parse_args()
    check(args.folder, args.previous)
    if args.photos:
        check_photos(args.folder)
    if args.passages:
        check_passages(args.folder, args.previous)
