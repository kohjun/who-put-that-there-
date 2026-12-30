"""동적 지형과 강착지의 일회성 효과음을 합성한다. python3 Tools/Audio/Transit.py

파일을 변경하지 않고 확인하려면 python3 Tools/Audio/Transit.py --check
외부 음원·프리셋 없이 필터링한 잡음, 금속의 비정수 배음, 짧은 천이음을 겹친다.
jsfxr의 소음·엔벌로프 처리 개념 참고 (Unlicense). 구현과 파라미터는 WPTT 전용이다.
https://github.com/chr15m/jsfxr/blob/b7b6aa27d62f8f356db267276bf54b451555c49d/sfxr.js
"""
import argparse
from array import array
from math import exp, sin, tau, sqrt
from pathlib import Path
import random
import sys
import wave

RATE = 48000
BANK = Path(__file__).resolve().parents[2] / 'Assets/_Project/Audio/Resources/Transit'


class Sound:
    def __init__(self, name, ms):
        self.name = name
        self.rng = random.Random('WPTT_' + name)
        self.pcm = [0.] * (ms * 48)

    def layer(self, at, length, level, hz, end, *, attack=1, decay=4., band=0):
        # 동일한 엔벌로프를 짧은 공명과 마찰음에 적용한다. 필터 컷오프도 시간에 따라 바뀐다.
        phase = high = low = 0.
        for i in range(min(length * 48, len(self.pcm) - at * 48)):
            t = i / RATE
            u = t * 1000 / length
            env = min(1, t * 1000 / attack) * min(1, 9 * (1 - u)) * exp(-decay * u)
            frequency = hz + (end - hz) * u
            if band:
                # 같은 난수에서 얻은 두 저역 통과 필터의 차로 좁은 대역의 공기 소리를 낸다.
                x = self.rng.uniform(-1, 1)
                high += (1 - exp(-tau * frequency / RATE)) * (x - high)
                low += (1 - exp(-tau * frequency * band / RATE)) * (x - low)
                sample = high - low
            else:
                phase += tau * frequency / RATE
                sample = sin(phase)
            self.pcm[at * 48 + i] += sample * level * env

    def metal(self, at, body, gain):
        self.layer(at, 54, gain * 2, 8900, 1860, band=.22)
        for partial, length, level in [(1, 228, .55), (2.36, 144, .31), (4.83, 88, .16)]:
            self.layer(at, length, level * gain, body * partial, .986 * body * partial)

    def save(self, check, bank=BANK):
        # DC 차단 후 처음과 끝을 0으로 맞춘다. 기존 현장음과 비슷한 피크 여유를 둔다.
        baseline = 0.
        for i, sample in enumerate(self.pcm):
            baseline += .003 * (sample - baseline)
            self.pcm[i] = (sample - baseline) * min(1., (len(self.pcm) - 1 - i) / 720)
        gain = 14600 / max(map(abs, self.pcm))
        frames = array('h', (round(v * gain) for v in self.pcm))
        assert frames[0] == frames[-1] == 0 and abs(sum(frames) / len(frames)) < 32
        print(self.name, len(frames) // 48, 'ms, RMS', round(sqrt(sum(v*v for v in frames) / len(frames))))
        if sys.byteorder != 'little':
            frames.byteswap()
        target = bank / (self.name + '.wav')
        if check:
            with wave.open(str(target), 'rb') as actual:
                fmt = (actual.getframerate(), actual.getsampwidth(), actual.getnchannels())
                if fmt != (RATE, 2, 1) or actual.readframes(actual.getnframes()) != frames.tobytes():
                    raise ValueError(f'{self.name} 오디오 형식 또는 합성 결과가 일치하지 않습니다.')
            if not target.with_suffix('.wav.meta').is_file():
                raise FileNotFoundError(f'{self.name} 임포트 설정이 없습니다.')
            return
        with wave.open(str(target), 'wb') as out:
            out.setparams((1, 2, RATE, 0, 'NONE', ''))
            out.writeframes(frames.tobytes())


def render(check=False):
    if not check:
        BANK.mkdir(exist_ok=True)
    s = Sound('GearLatch', 352)
    for ms, power in [(0, .38), (37, .58), (84, 1)]:
        s.metal(ms, 324 + ms, power)
    s.layer(82, 221, .73, 166, 42, attack=4)
    s.save(check)

    s = Sound('RailJoint', 296)
    for ms, power in [(0, 1), (103, .76)]:
        s.metal(ms, 277, power)
        s.layer(ms, 174, power, 163, 48, attack=3)
    s.layer(6, 266, 2.1, 1245, 366, band=.18)
    s.save(check)

    s = Sound('SteamBrake', 988)
    s.layer(0, 950, 1, 9700, 2200, attack=85, decay=1.45, band=.39)
    s.layer(52, 912, .93, 1980, 420, attack=160, decay=2, band=.24)
    for offset in (0, 11):
        s.layer(8, 644, .13, 861 + offset, 680 + offset, attack=64, decay=2.9)
    s.metal(594, 218, .42)
    s.save(check)

    s = Sound('TowerStrain', 846)
    for ms, power in [(0, .46), (284, .72), (518, .94), (664, .84)]:
        s.metal(ms, 565, power)
        s.layer(ms, 242, power, 183, 117, attack=4)
    s.layer(0, 826, 1.42, 590, 1700, band=.42, attack=330, decay=.7)
    s.save(check)

    s = Sound('FacadeBreak', 1260)
    s.layer(0, 984, 9, 590, 84, band=.18, attack=35, decay=2.3)
    s.layer(0, 634, 1.23, 113, 28, attack=7)
    s.layer(0, 1110, 1.8, 5600, 380, band=.13, attack=8)
    for i in range(23):
        ms = s.rng.randint(0, 1000)
        s.metal(ms, s.rng.uniform(320, 1510), .74 * (1 - ms / 1450))
    s.save(check)

    s = Sound('TowerRise', 831)
    s.layer(0, 717, .51, 69, 220, attack=195, decay=.34)
    s.layer(0, 701, 2.3, 365, 1920, attack=240, decay=.63, band=.19)
    s.metal(638, 195, .85)
    s.save(check)

    s = Sound('HeavyTouchdown', 454)
    s.layer(0, 292, 1.2, 132, 43, attack=3)
    s.layer(0, 243, 3.4, 1030, 210, attack=3, band=.12)
    s.metal(19, 372, .54)
    s.metal(117, 552, .32)
    s.save(check)


if __name__ == '__main__':
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument('--check', action='store_true', help='PCM과 임포트 설정 존재 여부만 검사')
    render(args.parse_args().check)
