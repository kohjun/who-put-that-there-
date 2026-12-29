"""Who Put That There? · 공중 조립 라인. 외부 음원 없이 합성하는 원곡과 믹스.
Python 3.11+, numpy, scipy, ffmpeg(libvorbis). 저장소에서 python3 Tools/Audio/Clockwork.py
한 트랙만 다시 만들 때에는 인자로 Loft, Assembly, Run, Overtime, Podium 중 하나를 지정한다.
"""
import json
import math
import subprocess
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
from scipy.signal import butter, sosfilt

RATE = 48000
OUTPUT = Path(__file__).resolve().parents[2] / "Assets/_Project/Audio/Resources/Music"
# 4/4. 레이스와 추가 타악기는 시작 위치와 길이가 완전히 같다.
FORM = {"Loft": (100, 32), "Assembly": (120, 24), "Run": (144, 64),
        "Overtime": (144, 64), "Podium": (120, 16)}
TAU = math.tau


def filter_at(x, hz, kind):
    return sosfilt(butter(2, hz, btype=kind, fs=RATE, output="sos"), x, axis=0).astype("f")


def note(name, pitch, secs, variant):
    # 원통 공명, 짧은 타격과 손에서 뗀 뒤 남는 배음을 분리한다.
    release = {"keys": .34, "pad": .65, "bar": .29, "bell": .45, "pluck": .16,
               "bass": .067, "lead": .15, "reed": .17, "chop": .045}[name]
    t = np.arange(int(RATE * (secs + release))) / RATE
    f = 440 * 2 ** ((pitch - 69 + (variant - 1) * .025) / 12)
    p = TAU * f * t
    decay = lambda k: np.exp(-t * k)
    sin = np.sin
    attack = .004
    if name == "bass":
        p += TAU * f * .00084 * (1 - decay(105))
        tone = sin(p + .6 * decay(14) * sin(p)) + (.43 + .2 * decay(13)) * sin(2*p)
        tone += .24 * decay(5) * sin(3*p) + .15 * decay(17) * sin(5*p)
        tone = np.tanh(1.15 * tone) * (.48 + .55*decay(5))
    elif name == "keys":
        # 두 갈래 리드와 둥근 타인의 독립적인 감쇄.
        tone = .73*sin(p + .93*decay(8)*sin(2*p+.19)) + .32*sin(p*1.0033)
        tone += .22 * decay(8) * sin(3.97*p) + .07 * decay(11) * sin(7*p)
        tone *= (.14 + .86*decay(2)) * (.94 + .06*sin(t*TAU*4.75))
    elif name == "pad":
        attack = .135
        tone = (sin(p*.9965)+sin(p*1.004)+.43*sin(2*p+.18*sin(19*t))+.22*sin(3.008*p))*.37
        tone *= .78 + .22*sin(4*t + pitch)
    elif name in ("bar", "bell"):
        attack = .0016
        wood = name == "bar"
        tone = sin(p + .27*decay(22)*sin(p*2)) * decay(5 if wood else 2.6)
        for a, mult, damp in ((.38, 3.99 if wood else 2.008, 10), (.21, 6.76 if wood else 4.21, 19),
                              (.16, 2.31 if wood else 2.74, 38)):
            tone += a*decay(damp)*sin(mult*p)
        tone = tone * .89 + .18 * decay(250)*sin(p*7.36)
    elif name == "lead":
        # 리드가 살짝 밀려 들어오는 느낌과 긴 음의 비브라토.
        p += .068*sin(t*TAU*5.65)*np.minimum(t*6, 1) - TAU*f*.00074*(1-decay(84))
        tone = sin(p + (.28+.41*decay(6))*sin(p)) + .18*sin(2.006*p) + .12*sin(3*p)
        tone = (.72+.22*decay(4))*np.tanh(1.23*tone)
    elif name == "reed":
        attack = .028
        tone = (.63*sin(p + .18*sin(34*t)) + .25*sin(p*1.006) + .23*sin(3*p) + .086*sin(5*p))
        tone *= (.85 + .15*sin(t*TAU*5.5))
    elif name == "chop":
        tone = (sin(p)+.62*sin(p*2.004)+.25*sin(p*3)+.15*sin(p*4)) * decay(16)
    else:
        tone = (sin(p + .92*decay(24)*sin(1.99*p))+.3*sin(p*1.997)+.12*sin(4*p))*decay(4.25)
    gate = (1 - decay(4/attack)) * np.maximum(0, 1 - np.maximum(t - secs, 0)/release) ** 2
    return (tone * gate).astype("f")


def perc(name, variant):
    rng = np.random.default_rng(5240 + variant + sum(map(ord, name)))
    t = np.arange(int(RATE * .72)) / RATE
    noise = rng.standard_normal(len(t))
    def swept(f, start, speed, fall):
        return np.sin(TAU * (f*t + start/speed * (1 - np.exp(-speed*t)))) * np.exp(-fall*t)
    def grit(low, high, fall):
        return filter_at(noise, [low, high], "bandpass") * np.exp(-fall*t)
    if name == "kick":
        v = np.tanh(1.5*swept(53, 129, 47, 10.8)) + .28*swept(116, 348, 122, 47) + .21*grit(1900,5100,212)
    elif name == "snare":
        v = .57*swept(192, 64, 47, 21) + .22*swept(359, 28, 85, 29)
        v += .78*grit(870,10200,17) + .39*grit(2700,8400,36)
    elif name == "clap":
        v = .68*grit(740,6900,13)
        for i in [0, .0095, .023]:
            v += np.roll(grit(940,5400,100),round(i*RATE))
    elif name in ("hat", "open", "brush"):
        length = {"hat": 55, "open": 12, "brush": 31}[name]
        v = grit(6100,14500,length) * .7 + grit(8900,13000,length*2) * .35
        if name == "brush":
            v *= 1-np.exp(-85*t)
    elif name == "rim":
        v = swept(590,200,250,67) + .45*swept(1552,62,180,53) + .51*grit(1200,6100,97)
    elif name == "tick":
        v = .6*swept(1245,110,214,99) + .3*swept(2410,170,243,78) + .5*grit(5200,9410,145)
        v += .49*np.roll(v,round(RATE*.021))
    elif name == "sweep":
        v = filter_at(noise, [1900,8900], "bandpass") * np.sin(np.pi * (t/.72)**2)**2
    else:
        f = {"low": 109, "mid": 157, "high": 227}[name] * (1 + .005*variant)
        v = swept(f, f*.72, 42, 13) + .33*swept(f*1.47,61,65,19) + .19*grit(3400,6500,90)
    v[:60] *= np.linspace(0,1,60)
    v[-960:] *= np.linspace(1,0,960)
    return v.astype("f")


@lru_cache(maxsize=768)
def sound(part, pitch, length, variant):
    return perc(part, variant) if pitch < 0 else note(part,pitch,length/RATE,variant)


# 근음과 건반 보이싱은 따로 둔다. 공통음을 유지하면서 프레이즈 끝에서만 종지한다.
CHORDS = {
    "D": (38, (54,57,61,64)), "D6": (38,(54,57,59,64)), "D/F": (42,(57,62,64,66)),
    "G": (31, (54,57,59,62)), "G6": (31,(52,57,59,62)), "Gm": (31,(52,55,58,62)),
    "A": (33,(52,55,59,61)), "As": (33,(52,57,59,62)), "A6": (33,(52,54,57,61)),
    "Bm": (35,(50,54,57,61)), "B7": (35,(51,54,57,61)), "Em": (40,(55,59,62,66)),
    "F#m": (42,(52,57,61,66)), "F#7": (30,(52,58,61,66)), "C": (36,(52,55,59,62)),
    "E7": (40,(56,59,62,66)), "Bb":(34,(53,57,62,65)), "Am":(33,(52,55,60,64))
}

# 각 구절은 한 마디 안의 16분음표 위치, 음높이와 길이로 적는다.
A = [
    [(0,66,2),(3,69,2),(6,76,3),(10,73,2),(13,71,2)],
    [(1,69,2),(4,66,4),(10,62,1),(12,64,2),(15,66,1)],
    [(0,67,3),(5,71,2),(8,74,2),(11,78,3)],
    [(0,76,4),(7,73,2),(10,69,3)],
    [(0,66,2),(3,69,2),(6,76,2),(9,78,3),(13,81,2)],
    [(1,78,3),(6,73,2),(9,71,2),(12,69,3)],
    [(0,67,3),(4,66,1),(7,64,4),(13,59,2)],
    [(0,62,3),(6,61,3),(11,64,1),(13,69,2)]
]
B = [
    [(2,71,4),(8,69,2),(11,66,4)], [(0,64,2),(3,66,1),(6,69,5),(13,66,2)],
    [(1,62,3),(6,66,3),(10,69,2),(13,71,2)], [(1,73,3),(6,76,6)],
    [(0,74,5),(7,73,1),(9,71,4)], [(0,69,5),(8,64,3),(13,66,2)],
    [(2,67,3),(6,71,2),(9,74,3),(12,78,3)], [(0,76,5),(8,73,2),(12,69,2)]
]
C = [
    [(0,79,2),(3,78,2),(6,74,4),(12,71,2)], [(1,69,2),(5,66,2),(8,73,3),(12,69,3)],
    [(0,76,4),(6,74,2),(9,71,3),(14,69,1)], [(1,66,2),(4,62,4),(11,64,2)],
    [(0,64,3),(5,67,2),(10,71,4)], [(2,69,3),(8,66,3),(12,61,3)],
    [(0,62,5),(8,66,3),(12,69,3)], [(1,71,2),(4,69,3),(9,64,2),(13,61,2)]
]
AIR = "D Bm G A D/F Bm Em As".split()
TURN = "G D/F Em A Bm F#m G A".split()
LIFT = "G F#m Em Bm C G D6 A".split()


def chart(name):
    if name == "Loft":
        return "D G D/F G6 Bm F#m Em As G D/F Em A Bm F#m C As Bm G D6 A Em F#m G Gm D6 B7 Em A G D/F Em As".split()
    if name == "Podium":
        return "G A D6 D6 G A Bm B7 Em A F#m Bm G Gm D As".split()
    if name == "Assembly":
        return (AIR + TURN + "D6 B7 Em A G D/F C As".split())
    return (AIR + TURN + AIR + LIFT + "Bm F#m G D/F Em F#m Gm As".split()
            + TURN + LIFT + AIR)


class Session:
    def __init__(self, name):
        self.name = name
        bpm, bars = FORM[name]
        self.step = 15 * RATE // bpm
        self.length = self.step * 16 * bars
        self.room, self.dry = (np.zeros((self.length,2),dtype="f") for _ in range(2))
        self.rng = np.random.default_rng(22024 + bpm)
        self.chords = chart(name)
        assert len(self.chords) == bars and self.step*bpm == RATE*15

    def play(self, part, at, level, pan=0, pitch=-1, steps=0, wet=.13):
        # 미세한 강약과 타이밍 편차. 킥과 멜로디의 첫 박자는 그대로 둔다.
        jitter = int(self.rng.normal(0, 57)) if at % 4 else 0
        swing = (.15 if self.name == "Loft" else .087) if at % 2 == 1 else 0
        start = (round((at + swing)*self.step)+jitter) % self.length
        tone = sound(part, pitch, round(self.step*steps), int(self.rng.integers(3)))
        a = (pan+1)*math.pi/4
        stereo = tone[:,None] * np.array([math.cos(a),math.sin(a)],dtype="f")
        stereo *= level*self.rng.uniform(.935,1.045)
        # 경계 뒤로 남는 감쇠음은 첫 마디에 더한다.
        for dest, amount in [(self.dry,1), (self.room,wet)]:
            if not amount:
                continue
            end = min(len(stereo),self.length-start)
            dest[start:start+end] += stereo[:end]*amount
            if end < len(stereo):
                dest[:len(stereo)-end] += stereo[end:]*amount

    def drums(self, i, section):
        p = i*16
        n = i%8
        def hits(key, pattern, amp, pan=0):
            for k,t in enumerate(pattern):
                self.play(key,p+t,amp*(.84 if k%2 else 1),pan,wet=.025 if key=="kick" else .15)
        if self.name == "Overtime":
            hits("brush", range(1,16,2),.107,.39)
            hits("rim", (3,10,15) if n%2==0 else (5,8,11),.077,-.41)
            hits("low", (0,6,11),.134,-.16)
            hits("high", (3,9,14) if n<7 else (8,10,12,13,14),.104,.25)
            hits("clap",(4,12),.106)
            hits("open",(2,10),.052,.12)
            if n==7:
                hits("snare", (12,13,14,15),.14)
            return
        if self.name == "Loft":
            if section != 2:
                hits("kick",(0,10) if n%2 else (0,7,10),.28)
                hits("rim",(4,12),.097,.1)
            hits("brush", (2,6,10,14), .063,-.37)
            if i%2: hits("tick",(9,15),.036,.37)
            if n==7: hits("mid",(12,14),.085)
            return
        if self.name == "Assembly":
            hits("kick", (0,6,10) if n%2 else (0,8,14), .39)
            hits("tick",(2,5,10,13), .075,.32)
            hits("rim",(4,12),.155,-.1)
            hits("brush",range(0,16,2),.058,-.34)
            if section==1: hits("clap",(4,12),.134)
            if n%4==3: hits("high",(13,15),.118)
            return
        if section == 4:
            hits("kick",(0,10),.327)
            hits("rim",(8,),.152)
            hits("brush",(2,6,9,14),.07,.35)
        else:
            hits("kick", (0,4,8,12) if section in (2,3,6) else ((0,6,8,14) if n%2 else (0,3,8,10)), .48)
            hits("snare",(4,12),.245)
            hits("clap",(4,12),.137,.08)
            hits("hat",range(0,16,2),.083,-.12)
            hits("brush",(3,7,11,15),.058,.45)
            if section in (1,2,3,6,7) or n%2: hits("open",(2,10),.055,.19)
            if n%4 == 1: hits("rim",(7,14),.069,.33)
        if n == 7:
            for k,t in enumerate([8,10,12,13,14]):
                self.play(("high","high","mid","mid","low")[k],p+t,.178,(k-2)*.19)
            hits("sweep",(10,),.047)
        if n==0: hits("open",(0,),.12)


    def band(self, i):
        section, n = divmod(i, 8)
        p = i*16
        root, chord = CHORDS[self.chords[i]]
        gentle = self.name == "Loft"
        factory = self.name == "Assembly"
        celebration = self.name == "Podium"
        breakbeat = self.name == "Run" and section==4
        self.drums(i,section)
        if self.name == "Overtime":
            return
        next_root = CHORDS[self.chords[(i+1)%len(self.chords)]][0]
        def riff(instrument, notes, amp, pan=0, wet=.3, shift=0):
            for t, pitch, length in notes:
                self.play(instrument,p+t,amp*(.87 if length<2 else 1),pan,pitch+shift,length,wet)
        def keys(part, at, length, level):
            for j,pitch in enumerate(chord):
                self.play(part,p+at+.047*j,level,(j-1.5)*.26,pitch,length,.31)
        if gentle or breakbeat:
            keys("keys",0,7.8,.163)
            keys("keys",10 if n%2 else 9,4.2,.102)
            keys("pad",.1,14,.066)
            riff("bass",[(0,root,5.7),(7,root+12,1.7),(10,root+7,3.8)],.26,wet=.035)
            if i%2: riff("bass",[(15,next_root-1,.8)],.12,wet=.02)
        else:
            # 1마디마다 단단한 저음과 짧은 반박을 교차시킨다.
            groove = [(0,root,2.8),(4,root+12,1.2),(6,root+7,1.7),(9,root,2.1),
                      (12,root+12,1.6),(15,next_root-1,.83)]
            if n%2:
                groove = [(0,root,3.9),(6,root+7,1.9),(8,root+12,1.5),
                          (11,root,2.6),(14,next_root+7,1)]
            if section in (2,6) and not factory:
                groove = [(t, root+(12 if t==10 else 7 if t==14 else 0),1.75) for t in (2,6,10,14)]
            riff("bass",groove,.32 if factory else .37,wet=.03)
            for offset in ((2,7,10) if factory else (2,6,11,14)):
                keys("chop",offset,1.35,.083 if factory else .093)
            if section in (0,1,3,5,7) or celebration: keys("pad",0,14.2,.071)
            if i%2==0: keys("keys",0,3,.106)
        if gentle:
            # 첫 8마디와 마지막 8마디의 질문과 대답 사이에는 반주 위주로 공간을 남긴다.
            if section in (0,3) and n in (0,1,4,5):
                riff("bar", A[n], .18, -.17, .45)
            if section==1 and n in (0,2,4):
                riff("reed",B[n],.116,.18,.42)
            if n%2 or section==2:
                for j, off in enumerate([2,6,9,12]):
                    self.play("bell" if j==2 else "pluck",p+off,.076,.32,chord[(j+n)%4]+12,2,.42)
            if n==7: riff("bell",[(10,69,1),(12,71,2),(15,73,1)],.098,-.25,.53)
        elif factory:
            if section<2 and n%4 < 2:
                riff("bar",(A if section==0 else B)[n],.254,-.05)
            else:
                for j,t in enumerate([0,3,6,10,13]):
                    pitch = chord[[1,3,2,0,1][j]]+12
                    self.play("pluck",p+t,.184,.19,pitch,1.52,.31)
            if n%2:
                riff("bell",[(12,chord[-1]+12,1.2),(14,chord[-2]+12,1.6)],.133,-.32,.44)
        elif celebration:
            fanfare = [
                [(0,71,3),(4,74,2),(7,79,5),(13,78,2)],[(0,76,5),(7,73,2),(11,69,3)],
                [(0,74,6),(8,78,3),(12,81,3)],[(0,78,9)],[(0,67,3),(4,71,2),(7,74,3)],
                [(2,76,4),(8,73,5)],[(0,74,5),(6,71,5)],[(0,75,4),(8,78,3),(11,75,3)]]
            phrase = fanfare[n] if section==0 else B[n]
            riff("lead" if not section else "bar",phrase,.217,-.08)
            riff("reed",phrase,.102,.16,.32,-12)
            if n%2: riff("bell",[(10,chord[2]+12,1.2),(12,chord[3]+12,3)],.107,.37)
        else:
            phrase = [A,B,A,C,B,B,C,A][section][n]
            if breakbeat:
                for j,t in enumerate((0,3,6,7,11,14)):
                    self.play("bar",p+t,.165,-.14,chord[j%4]+12,1.52,.38)
            elif section==5:
                riff("reed",phrase,.22,.04)
                riff("pluck",phrase,.136,-.1,.24,-12)
            else:
                lead = ("bar","reed","lead","pluck","bar","reed","lead","bar")[section]
                riff(lead,phrase,.274 if lead in ("pluck","bar") else .214,-.06)
                if section in (2,6,7): riff("pluck",phrase,.134,.24,.24,-12)
                if n%2 and n!=7:
                    riff("bell",[(10,chord[2]+12,1.4),(13,chord[1]+12,2)],.095,.4,.4)
            if section in (3,6) or (n>=6 and section!=4):
                for j,t in enumerate((2,5,9,13)):
                    self.play("keys",p+t,.097,-.37,chord[j]+12,1.8,.3)

    def mix(self):
        for i in range(len(self.chords)):
            self.band(i)
        # 짧은 방 잔향과 반대편으로 튀는 점8분 딜레이. 루프 양끝도 같은 임펄스에 포함한다.
        wet = filter_at(self.room, 245, "highpass")
        wet = filter_at(wet, 6900, "lowpass")
        for tap,amount in ((.019,.35),(.033,.29),(.049,.27),(.081,.19),(.112,.17),(.171,.1)):
            self.dry[:,0] += np.roll(wet[:,1],int(RATE*tap))*amount
            self.dry[:,1] += np.roll(wet[:,0],int(RATE*tap*1.17))*amount
        self.dry += np.roll(wet[:,::-1],self.step*3,axis=0)*.47
        self.dry += np.roll(wet,self.step*6,axis=0)*.22
        # 반복 경계의 저역 필터를 프리롤한 다음 포화시켜 어택을 보존한다.
        premix = np.vstack([self.dry[-RATE:],self.dry])
        bus = filter_at(premix,31,"highpass")[RATE:]
        return np.tanh(bus*1.27).astype("<f")


def render(title):
    signal = Session(title).mix()
    # 통합 LUFS에 맞춰 양쪽 채널에 동일한 고정 게인을 준다.
    ff = ["ffmpeg","-nostdin","-hide_banner","-nostats","-f","f32le","-ar",str(RATE),"-ac","2","-i","pipe:0"]
    report = subprocess.run(ff+["-af","loudnorm=print_format=json","-f","null","-"],
                            input=signal.tobytes(),stderr=subprocess.PIPE,check=True).stderr
    meter = json.loads(report[report.rindex(b"{"):report.rindex(b"}")+1])
    target = {"Loft":-19.8,"Assembly":-19.5,"Run":-18.5,"Overtime":-22,"Podium":-19}[title]
    gain = min(target-float(meter["input_i"]), -3.7-float(meter["input_tp"]))
    signal *= 10 ** (gain/20)
    subprocess.run(ff+["-loglevel","error","-c:a","libvorbis","-q:a","6","-y",str(OUTPUT/(title+".ogg"))],
                   check=True,input=signal.tobytes())
    print(title, len(signal)/RATE, "s", round(float(meter["input_i"])+gain,1), "LUFS before Vorbis",flush=True)


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for key in sys.argv[1:] or FORM:
        render(key)
