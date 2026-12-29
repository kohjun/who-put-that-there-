"""고정한 CC0 효과음과 기계식 합성을 조합해 게임용 샘플을 출력한다."""
import argparse
import base64
import csv
from hashlib import sha256
from pathlib import Path
import re
import subprocess
from urllib.request import urlopen

import numpy as np
from scipy import signal
from scipy.io import wavfile

HERE = Path(__file__).resolve().parent
HZ = 48000


def digest(blob):
    return sha256(blob).hexdigest()


def download(cache, source, expected):
    # 소스 파일은 데이터로만 취급한다. 변경되었거나 잘못 받은 경우 생성하지 않는다.
    path = cache / source.rsplit("/", 1)[1]
    if not path.is_file():
        with urlopen(source, timeout=30) as r:
            data = r.read(2_000_000)
    else:
        data = path.read_bytes()
    if digest(data) != expected:
        raise ValueError(f"원본이 목록과 다릅니다. {source}")
    if not path.exists():
        path.write_bytes(data)
    return data


def sources(cache):
    cache.mkdir(parents=True, exist_ok=True)
    result = {}
    with (HERE / 'Sources.tsv').open() as f:
        for row in csv.DictReader(f, delimiter='\t'):
            data = download(cache, row['source'], row['container_sha256'])
            if row['source'].endswith('.ts'):
                payload = re.search(rb'data:audio/mpeg;base64,([a-zA-Z0-9+/=]+)"', data)
                data = base64.b64decode(payload.group(1), validate=True)
            if digest(data) != row['audio_sha256']:
                raise ValueError(row['name'])
            frames = subprocess.check_output([
                'ffmpeg', '-loglevel', 'error', '-i', 'pipe:0', '-ac', '1',
                '-ar', str(HZ), '-f', 'f32le', '-'], input=data)
            result[row['name']] = band(np.frombuffer(frames, '<f4'), 55, 15100)
    return result


def count(ms):
    return round(ms * HZ / 1000)


def seconds(ms):
    return np.arange(count(ms)) / HZ


def band(x, low, high):
    coef = signal.butter(2, [low, high], btype='band', fs=HZ, output='sos')
    return signal.sosfilt(coef, x)


def normalize(x):
    return x / max(np.abs(x).max(), .00001)


def peak_window(x):
    # 짧은 소리는 전체 길이 대신 가장 큰 50ms 구간의 에너지로 크기를 맞춘다.
    length = min(count(50), len(x))
    power = np.cumsum(np.r_[0., x*x])
    return np.sqrt((power[length:] - power[:-length]).max() / length)


class Foley:
    def __init__(self, samples, output):
        self.samples = samples
        self.output = output
        self.provenance = []

    def start(self, name, ms, level=-17, peak=-6.5):
        self.name = name
        self.level = level
        self.peak = peak
        self.x = np.zeros(count(ms))
        self.ids = set()
        self.rng = np.random.default_rng(int(digest(name.encode())[:8], 16))

    def add(self, at, data, amplitude, attack=.65, tail=13):
        start = count(at)
        x = normalize(data[:len(self.x)-start])
        for i, duration in enumerate([attack, tail]):
            n = min(len(x), count(duration))
            if n > 0:
                (x if i == 0 else x[::-1])[:n] *= np.sin(np.linspace(0., np.pi/2, n))**2
        self.x[start:start+len(x)] += amplitude*x

    def sample(self, source, at=0, amp=1, rate=1, trim=0, ms=1500, low=55, high=14000):
        # 속도와 피치를 함께 조절한다. 상단을 미리 잘라 배속에 따른 접힘을 막는다.
        self.ids.add(source)
        x = self.samples[source][count(trim):count(trim+ms)]
        x = band(x, low, min(high, 17800/max(1, rate)))
        y = np.interp(np.arange(0, len(x), rate), np.arange(len(x)), x)
        self.add(at, y, amp, attack=.23, tail=min(22, ms*.13))

    def body(self, at, amp, length, start, end, decay=4.6, bend=5, flutter=0):
        # 고무의 탄성 변화와 가벼운 모터의 회전 불균형을 위상이 이어지는 활주로 만든다.
        t = seconds(length)
        u = t * 1000 / length
        track = end + (start - end) * np.exp(-bend * u)
        track *= 1 + flutter * np.sin(2*np.pi*(24*t - 9*t*t))
        phase = 2*np.pi*np.cumsum(track)/HZ
        x = np.sin(phase) + .14*np.sin(phase*2.03) - .065*np.sin(phase*3.05)
        self.add(at, np.exp(-decay*u)*x, amp, tail=18)

    def chime(self, at, amp, freq, length, ratios=(1, 2.68, 4.28, 6.26)):
        # 길이가 다른 금속 막대의 비정수 공명과 짧은 잔향.
        for i, ratio in enumerate(ratios):
            t = seconds(length)
            wave = np.sin(2*np.pi*freq*ratio*t)
            env = np.exp(-t * (4.9+i*2.4)*1000 / length)
            self.add(at, wave*env, amp * (.43 ** i), attack=.44)

    def hiss(self, at, amp, ms, low, high, curve=5, rise=.5):
        t = seconds(ms)
        f = band(self.rng.normal(0, 1, len(t)), low, high)
        self.add(at, np.exp(-curve*t*1000/ms)*f, amp, rise, min(ms*.25, 31))

    def click(self, at, amp=1, freq=1220):
        self.hiss(at, .79*amp, 21, 1300, 9300)
        self.chime(at, amp, freq, 34, (1, 1.74, 3.68))
        self.body(at+1, .75*amp, 36, 571, 170, bend=12)

    def thunk(self, at, amp=1, floor=80):
        self.body(at, amp, 220, 275, floor, decay=4, bend=17)
        self.hiss(at, .58*amp, 105, 170, 2000)
        self.click(at, .5*amp, 682)

    def export(self):
        x = self.x.copy()
        # 재질감을 살리기 위해 짧은 초기 반사음 두 개를 더한다. 공간 음원은 모노 상태로 유지한다.
        for ms, level in ((14, .098), (31, .066)):
            x[count(ms):] += band(self.x[:-count(ms)], 520, 4900) * level
        x = band(x, 60, 15200)
        n = count(min(30, len(x)/HZ*130))
        x[-n:] *= np.linspace(1, 0, n)**2
        x[:count(.18)] *= np.linspace(0, 1, count(.18))
        x *= 10**(self.level/20) / peak_window(x)
        limit = 10**(self.peak/20)
        x = limit * np.tanh(x/limit)
        pcm = np.rint(32767*x).astype('<i2')
        file = self.output/(self.name+'.wav')
        wavfile.write(file, HZ, pcm)
        self.provenance.append([file.name, ','.join(sorted(self.ids)) or 'synthesis',
                                round(len(x)*1000/HZ), round(20*np.log10(abs(x).max()), 1),
                                round(20*np.log10(peak_window(x)), 1), digest(file.read_bytes())])


def produce(samples, out):
    out.mkdir(parents=True, exist_ok=True)
    fx = Foley(samples, out)
    start, done, sample = fx.start, fx.export, fx.sample
    body, chime, click, hiss, thunk = fx.body, fx.chime, fx.click, fx.hiss, fx.thunk
    metal, pop = 'metal-hammer-hit-1', 'low-bubble-pop'
    swoosh, air = 'fast-metal-whoosh', 'party-popper-pop-with-air-rush'

    # 헬멧을 쓴 태엽 조립공의 조작음. 발걸음은 네 개의 다른 접지점을 사용한다.
    for i, trim in enumerate((0, 226, 412, 640)):
        start('Step'+('' if i==0 else str(i+1)), 141, -23, -11)
        sample('walking', 0, .66, 1.06, trim, 144, high=7000)
        body(6, .55, 85, 243, 108+9*i)
        click(13+2*i, .145, 905+i*31)
        done()

    start('Jump', 262, -18)
    sample('jump', 3, .42, 1.14)
    sample('land', 0, .72, 1.42)
    body(12, .73, 176, 231, 831, decay=3.9, bend=2.8, flutter=.012)
    hiss(6, .35, 171, 490, 6210, 3, 16)
    done()

    start('Land', 194, -19)
    sample('land', 0, .96)
    thunk(3, .78)
    click(33, .16, 770)
    done()

    start('Dive', 324)
    sample(swoosh, 3, .76, 1.25, 45)
    hiss(0, .85, 251, 634, 4960, 3, 42)
    body(23, .4, 220, 403, 106, bend=2.5)
    click(18, .25, 1690)
    done()

    start('Impact', 290)
    thunk(0, .87)
    sample(pop, 0, .55, 1.06, 56)
    sample(metal, 4, .46, .61, 0, 132, high=7500)
    done()

    start('Portal', 482)
    body(0, .59, 234, 911, 179, bend=3, flutter=.07)
    body(69, .42, 326, 222, 1300, bend=2.5)
    hiss(0, .6, 322, 717, 4300, 2, 66)
    sample(pop, 68, .46, 2.15, 62)
    done()

    start('Spring', 289)
    body(0, .73, 207, 193, 735, bend=6, flutter=.18)
    hiss(5, .51, 240, 957, 6054)
    click(0, .35, 451)
    done()

    start('Fall', 499, -19)
    sample('fall', 6, .65, .76)
    body(0, .6, 411, 623, 83, decay=3, bend=1.5, flutter=.085)
    hiss(38, .51, 359, 391, 3300, 2, 55)
    done()

    start('Respawn', 470)
    sample(pop, 3, .65, 1.66, 69)
    body(2, .61, 231, 148, 670, bend=3.8, flutter=.016)
    chime(61, .19, 1351, 352)
    done()

    # 조립과 회전은 기계식 두 단으로 들려 주고 잔향을 짧게 만든다.
    for i, tag in enumerate('abcd'):
        start('Lock'+('' if i==0 else str(i+1)), 240, -18)
        sample('placement-'+tag, 0, .84, .85+i*.04)
        click(1, .31, 1330)
        click(48, .47, 865)
        body(49, .5, 110, 236, 130)
        chime(48, .102, 1528, 155)
        done()

    start('Remove', 306, -18)
    sample('removal-b', 0, .91, 1.29, high=5200)
    sample('rotate', 0, .51, .82)
    click(23, .25, 852)
    done()

    start('Rotate', 136, -22, -10)
    sample('rotate', 0, .67, 1.15)
    for i in range(3):
        click(i*17, .42-i*.055, 1951-i*127)
    done()

    start('Select', 112, -22, -10)
    sample('toggle', 0, .51, .79)
    body(0, .45, 51, 1518, 925)
    click(10, .2, 1144)
    done()

    start('Score', 304, -19)
    sample('coin', 0, .76, 1.42)
    chime(2, .35, 1139, 239)
    done()

    start('Count', 209, -18)
    click(0, .51)
    body(3, .53, 154, 780, 716)
    done()

    start('Start', 509, -16)
    click(0, .48)
    body(0, .49, 286, 1080, 1427, decay=2.7, bend=10)
    hiss(0, .48, 309, 1720, 7820, 2.9)
    chime(40, .123, 1431, 431)
    done()

    start('Finish', 924, -15.6, -6)
    sample(air, 0, .83, 1, 49, low=116)
    thunk(1, .47)
    for i in range(21):
        click(46+17*i+fx.rng.uniform(0, 12), .084*(1-i/25), fx.rng.uniform(1050, 2340))
    chime(20, .31, 1166, 886)
    done()

    start('Result', 852, -17)
    sample(air, 5, .52, .82, 53, low=150)
    click(0, .47, 860)
    click(87, .42, 1020)
    chime(91, .34, 824, 684)
    chime(91, .16, 1238, 611)
    done()

    start('Warning', 362, -18)
    for at in (0, 111):
        body(at, .51, 137, 989, 778)
        hiss(at, .19, 60, 2500, 6050)
    done()

    start('Whoosh', 300, -18)
    sample(swoosh, 0, .9)
    hiss(0, .44, 238, 445, 6230, .33, 112)
    done()

    # 장치마다 소리의 질감과 지속 시간이 다르다. 충돌 판정은 바뀌지 않는다.
    start('MovingPlatform', 311, -21, -9)
    sample('placement-c', 0, .86, .89)
    body(16, .48, 245, 178, 237, flutter=.034)
    for at in (27, 76, 125):
        click(at, .115, 635)
    done()

    start('RotatingHammer', 397, -15.8, -6)
    sample(metal, 0, .71, .78, 0, 265, low=202, high=7000)
    sample(pop, 0, .68, 1.18, 58)
    thunk(1, 1.06, 98)
    body(17, .45, 227, 369, 172, bend=4.2, flutter=.095)
    done()

    start('TeleportPortal', 543)
    for i in range(3):
        body(i*36, .41/(i+1), 292, 1270, 226, bend=4, flutter=.055)
        body(87+i*25, .44/(i+1), 350, 244, 1186, bend=3.7, flutter=.043)
    hiss(4, .6, 424, 553, 2784, 1.7, 103)
    sample(pop, 84, .36, 1.75, 39)
    done()

    start('FakeFloor', 432)
    sample('break', 0, .8, 1.08)
    sample('removal-a', 0, .68, 1.23, low=95)
    for i in range(11):
        click(24+16*i+fx.rng.uniform(0, 15), .22*(1-i/11), fx.rng.uniform(720, 1850))
    done()

    start('JumpPad', 374, -16.8)
    sample('placement-b', 0, .81, .76)
    body(9, .65, 295, 177, 965, decay=3.6, bend=4.1, flutter=.115)
    hiss(10, .64, 310, 626, 7178, 3, 36)
    chime(12, .18, 1258, 283, (1, 1.13, 2.1, 3.4))
    done()

    start('IceFloor', 363, -20)
    hiss(0, .65, 306, 3320, 9720, 1.9, 32)
    hiss(0, .55, 338, 752, 2037, 2, 14)
    for i in range(5):
        chime(i*28, .16-.018*i, fx.rng.uniform(1340, 2340), 181)
    done()

    start('Fan', 505, -20)
    for i in range(5):
        hiss(69*i, .72, 177, 224, 1835+i*395, 1.86, 48)
    body(0, .29, 463, 124, 89, decay=1.1, flutter=.062)
    done()

    start('Conveyor', 354, -21)
    hiss(0, .38, 245, 670, 1583, 1.6, 14)
    for i in range(5):
        sample('rotate', i*49, .39, .78 + .07*(i%2))
        click(2+i*49, .25, 771+31*i)
    done()

    start('Cannon', 423, -17)
    sample(air, 0, .85, 1.45, 60, low=155)
    sample('removal-c', 0, .72, 1.28)
    body(4, .74, 181, 313, 67, bend=13)
    hiss(1, .42, 192, 748, 5137, 4.3)
    done()

    start('Mine', 541, -15.7, -6)
    sample('removal-d', 6, .78, .73)
    sample('break', 0, .52, 1.16)
    thunk(0, .86, 74)
    hiss(8, .78, 312, 259, 4385, 3.4)
    for i in range(4):
        click(107+40*i, .27-.052*i, 915+449*i)
    done()

    start('Turntable', 284, -20)
    body(0, .56, 215, 263, 545, bend=3, flutter=.12)
    for i in range(5):
        sample('toggle', i*33, .68, .52+i*.053)
    hiss(0, .51, 249, 510, 3134, 2.1, 32)
    done()

    start('Pendulum', 475)
    thunk(0, .92, 78)
    sample(metal, 0, .55, .42, 0, 165, high=6450)
    chime(2, .25, 296, 430, (1, 2.18, 3.42, 5.69))
    done()

    start('Punch', 301, -16.2)
    thunk(0, 1.11, 113)
    sample(pop, 2, .91, 1.55, 59)
    body(34, .59, 195, 384, 186, bend=6, flutter=.18)
    hiss(0, .76, 144, 744, 7019)
    done()

    start('Crusher', 387, -16.4)
    thunk(0, 1.04, 71)
    sample('removal-b', 7, .86, 1.23)
    sample('placement-c', 119, .27, .93)
    hiss(22, .57, 266, 1266, 5790, 3.4, 11)
    done()

    start('ElectricFloor', 312, -18)
    for at, length, freq in [(0, 47, 881), (63, 39, 754), (107, 163, 418)]:
        body(at, .4, length, 2115, freq, flutter=.39)
        hiss(at, .7, length, 1600, 7689, 2)
        body(at, .37, length, 269, 166, flutter=.26)
    done()

    start('SpeedPad', 344)
    sample(swoosh, 1, .65, 1.35, 65)
    for i in range(3):
        at = i*45
        hiss(at, .47, 162, 651+519*i, 3823+i*660, 3, 11)
        body(at, .39, 177, 220+133*i, 422+259*i)
    done()

    start('Banana', 368, -17.6)
    sample(pop, 0, .84, 1.38, 61)
    body(10, .53, 151, 304, 1127, bend=2.8, flutter=.049)
    body(86, .59, 223, 1179, 213, bend=2.9, flutter=.049)
    done()

    start('BlackHole', 574, -20)
    body(0, .31, 520, 416, 87, decay=1.4, bend=3.7, flutter=.132)
    for i in range(6):
        hiss(71*i, .67, 146, 301, 3041-i*443, 1.85, 31)
    done()

    start('Lava', 477, -17)
    hiss(3, .64, 414, 590, 6900, 3, 12)
    sample('fall', 1, .71, .88)
    for i, (at, speed) in enumerate(((8, .83), (79, 1.73), (134, 1.27), (251, 1.63))):
        sample(pop, at, .56-.052*i, speed, 61)
    done()

    start('BlinkPlatform', 272, -20)
    click(0, .5, 1871)
    sample('toggle', 42, .43, 1.6)
    body(2, .36, 187, 818, 354, bend=7)
    hiss(21, .66, 185, 1703, 6731, 2, 13)
    done()

    start('Laser', 247, -17.7)
    body(0, .41, 193, 2831, 244, bend=7)
    body(0, .38, 207, 1000, 138, bend=8)
    hiss(1, .37, 130, 945, 5100)
    done()

    start('Saw', 312, -18.7)
    sample(metal, 0, .36, 1.49, 6, 286, high=5400)
    for i in range(9):
        hiss(i*19, .48-i*.025, 58, 513, 3610, 3.7)
        click(i*19, .23-i*.014, 931+90*i)
    body(13, .33, 205, 487, 228, flutter=.14)
    done()

    start('StickyFloor', 312, -20)
    for i in range(3):
        sample(pop, i*74, .7-.13*i, .96+i*.48, 62)
        body(i*74, .3-.05*i, 136, 133+96*i, 447+147*i)
    done()

    start('Bumper', 356, -16.7)
    thunk(0, .86, 126)
    body(0, .59, 298, 471, 216, bend=4.7, flutter=.23)
    sample(pop, 29, .67, 1.31, 71)
    done()

    start('MovingWall', 359, -17)
    sample('placement-d', 0, .64, .86)
    thunk(19, .82, 93)
    hiss(0, .62, 248, 947, 4016, 2.5)
    click(120, .21, 695)
    done()

    with (out/'Mix.tsv').open('w') as f:
        w = csv.writer(f, delimiter='\t', lineterminator='\n')
        w.writerow(('file', 'sources', 'ms', 'peak_dbfs', 'max_50ms_rms_dbfs', 'wav_sha256'))
        w.writerows(fx.provenance)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('cache', type=Path, help='CC0 고정 원본을 내려받거나 읽을 폴더')
    parser.add_argument('out', type=Path, help='검토용 효과음과 Mix.tsv를 출력할 폴더')
    args = parser.parse_args()
    produce(sources(args.cache), args.out)
