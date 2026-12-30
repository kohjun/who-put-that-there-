"""우승컵과 시상대의 효과음을 만든다. 외부 샘플이나 음악은 사용하지 않는다.

python3 Tools/Audio/Ceremony.py --check
python3 Tools/Audio/Ceremony.py --check --preview /tmp/ceremony.wav
"""
import argparse
from array import array
from pathlib import Path
import re
import sys
import wave

from Transit import BANK as TRANSIT, RATE, Sound


BANK = TRANSIT.with_name('Ceremony')


def render(check):
    if not check:
        BANK.mkdir(exist_ok=True)

    # 공기압 승강대가 풀리고 연속해서 걸쇠가 맞물린다.
    s = Sound('PodiumLift', 520)
    s.layer(0, 356, 1.4, 480, 2790, band=.16, attack=53, decay=.77)
    s.layer(0, 320, .47, 93, 360, attack=27, decay=1.22)
    for i, ms in enumerate((4, 61, 114, 159, 198, 229, 265)):
        s.metal(ms, 480 + 28*i, .19 if i else .47)
    s.layer(306, 198, .85, 172, 49, attack=4)
    s.metal(307, 283, .76)
    s.save(check, BANK)

    # 종이 대포 두 대와 바스락거리는 색종이
    s = Sound('PaperBlast', 917)
    for ms in (0, 43):
        s.layer(ms, 163, .85, 244, 42, attack=2)
        s.layer(ms, 387, 1.74, 5940, 970, band=.17, attack=4)
    for _ in range(73):
        ms = s.rng.randint(90, 818)
        s.layer(ms, s.rng.randint(29, 94), .72 * (1 - ms / 929), s.rng.randint(4000, 9800),
                1580, band=.18, attack=6)
    s.save(check, BANK)

    # 회전하는 손잡이가 공기를 가르는 세 번의 마찰음
    s = Sound('TrophyFlight', 820)
    for ms, strength in ((0, .55), (226, .8), (449, 1.)):
        s.layer(ms, 338, 1.82 * strength, 850, 4280, band=.28, attack=138, decay=1.88)
        s.layer(ms, 292, .89 * strength, 1380, 267, band=.12, attack=86, decay=1.47)
    s.save(check, BANK)

    # 컵의 가장자리가 울린 뒤 바닥에 자석이 닿는 소리
    s = Sound('CupLatch', 1006)
    s.metal(0, 563, .88)
    s.layer(24, 269, .71, 206, 56, attack=5)
    s.metal(32, 306, .5)
    for hz, gain in ((714, .34), (717, .23), (1346, .17), (2263, .071)):
        s.layer(6, 998, gain, hz, hz * .999, attack=6, decay=4.6)
    s.save(check, BANK)

    s = Sound('MedalPress', 289)
    s.metal(0, 1524, .55)
    s.layer(7, 181, .86, 288, 76, attack=3)
    s.layer(4, 95, .9, 3170, 262, band=.16, attack=4)
    s.metal(51, 668, .43)
    s.save(check, BANK)


def preview(path):
    # 녹화용 별도 효과음 트랙. 게임 시계 0초부터 7초, 3단 시상대와 특별상 두 개.
    source = BANK.parents[2] / 'Scripts/Audio/CeremonySound.cs'
    events = re.findall(r'\(([.\d]+)f, CeremonyCue\.(\w+), ([.\d]+)f, \d+, \d+\)', source.read_text())
    if len(events) != 8:
        raise ValueError('시상식 효과음 시각을 확인하세요.')
    track = [0.] * (RATE * 7)
    levels = [0.] * len(track)
    for start, name, gain in events:
        with wave.open(str(BANK / (name + '.wav')), 'rb') as sound:
            clip = array('h', sound.readframes(sound.getnframes()))
        if sys.byteorder != 'little':
            clip.byteswap()
        level = float(gain)
        for i, sample in enumerate(clip, round(float(start) * RATE)):
            track[i] += level * sample
            levels[i] += level
    # SfxVoices의 전경음 동시 재생 한도를 적용한다.
    frames = array('h', (round(v / max(1, mix / 1.12)) for v, mix in zip(track, levels)))
    if sys.byteorder != 'little':
        frames.byteswap()
    with wave.open(str(path), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', ''))
        out.writeframes(frames.tobytes())


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true', help='소스와 임포트한 PCM을 대조한다.')
    parser.add_argument('--preview', type=Path, help='시상식 효과음만 따로 재현할 WAV 경로')
    args = parser.parse_args()
    render(args.check)
    if args.preview:
        preview(args.preview)
