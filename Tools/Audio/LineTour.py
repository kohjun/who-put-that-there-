"""공식 코스용 32마디 배경 음악. 자체 악기와 합성 환경음으로 구성한다."""
import hashlib
import subprocess
from pathlib import Path
import numpy as np
from Clockwork import Session, CHORDS, RATE, OUTPUT, filter_at
from CheckScore import meter, decode

# 각 라인의 8마디 화성, 주선율 악기, 발음 시점, 화음 안에서의 음정 순서와 큰북 위치.
LINES = {
    'Candy': ('D6 Bm G A F#m Bm Em As', 'bar', [0, 3, 6, 7, 10, 14], [0, 2, 4, 3, 2, 1], [0, 7, 10]),
    'Clockwork': ('Em A D6 G Em F#7 Bm B7', 'bell', [0, 2, 4, 8, 11], [0, 1, 3, 4, 2], [0, 6, 12]),
    'Bubble': ('G6 D6 Em A G D/F C As', 'pluck', [2, 5, 8, 9, 13], [2, 4, 1, 2, 0], [0, 5, 8, 13]),
    'Midnight': ('Bm G D/F F#m Em G6 As F#7', 'lead', [0, 5, 7, 10, 12], [4, 3, 2, 1, 3], [0, 4, 8, 12]),
    'Express': ('A D6 G A Bm F#m Em E7', 'reed', [0, 2, 6, 10, 11, 14], [1, 2, 3, 5, 4, 2], [0, 4, 7, 10, 14]),
    'Scrap': ('Gm Bb Am D6 Gm C Em A', 'chop', [0, 3, 4, 6, 12, 13], [4, 1, 3, 0, 2, 1], [0, 3, 8, 9, 13])
}
DEST = OUTPUT.parent / 'Tours'


class Tour(Session):
    def __init__(self, place):
        super().__init__('Run')
        self.place = place
        progression, self.lead, self.rhythm, self.notes, self.kick = LINES[place]
        base = progression.split()
        self.chords = base * 2 + base[4:] + base[:4] + base
        self.length //= 2
        self.dry = self.dry[:self.length]
        self.room = self.room[:self.length]

    def band(self, i):
        s, bar = divmod(i, 8)
        p = 16*i
        root, keys = CHORDS[self.chords[i]]
        play = self.play
        if s != 2 or bar >= 4:
            for k in self.kick:
                play('kick', p+k, .41 if k == 0 else .31, wet=.035)
            for k in [4, 12]:
                play('clap' if self.place in ('Candy', 'Midnight') else 'snare', p+k, .24, -.08)
        for k in range(2,16,4 if s != 3 else 2):
            play('brush' if self.place == 'Bubble' else 'hat', p+k, .12, .32)
        if bar == 7:
            for k, tom in enumerate(['high', 'mid', 'mid', 'low']):
                play(tom, p+12+k, .22, .34 - .22*k)
        for k, pitch in enumerate(keys):
            play('pad' if s == 2 else 'keys', p+k*.04, .089, (k-1.5)*.32, pitch, 12 if s==2 else 6)
            if s != 2:
                play('chop', p+10, .11, .4, pitch+12, 2)
        for j,k in enumerate([0,6,11] if bar%2==0 else [0,3,7,10,14]):
            play('bass', p+k, .29, 0, root+(12 if j==1 else 7 if j==3 else 0), 3 if j else 4, .04)
        seq = self.notes if bar%2==0 else self.notes[::-1]
        for j,(k,degree) in enumerate(zip(self.rhythm, seq)):
            if s == 2 and j%2: continue
            degree = (degree + (1 if bar in (2, 5) else 0)) % 6
            pitch = keys[degree%4] + 12 + 12*(degree//4)
            length = min(3, self.rhythm[j+1]-k-.13) if j+1 < len(seq) else 15.8-k
            play(self.lead if s!=2 else 'keys', p+k, .25, -.1, pitch, length, .39)
            if s in (1,3) and j%2==0:
                play('bar' if self.lead != 'bar' else 'reed', p+k+1, .123, .38, pitch-12, 1.9)
        # 마디에 고정한 환경 악센트. 태엽, 물방울, 철로, 쇳조각의 질감을 좌우로 나눈다.
        sound, steps = {
            'Candy': ('rim', (3, 7, 15)), 'Clockwork': ('tick', (0, 4, 8, 12)),
            'Bubble': ('high', (1, 3, 14)), 'Midnight': ('sweep', (9,) if bar%4==3 else ()),
            'Express': ('tick', (1, 2, 5, 6, 9, 10, 13, 14)), 'Scrap': ('rim', (2, 4, 9, 13))
        }[self.place]
        for j,k in enumerate(steps):
            play(sound, p+k, .085, .56 if j%2 else -.5, wet=.54)


if __name__ == '__main__':
    DEST.mkdir(exist_ok=True)
    extra = decode('Overtime')
    rows = []
    for place in LINES:
        x = Tour(place).mix()
        stats = meter(x)
        x *= 10**(min(-18.8-float(stats['input_i']), -6.3-float(stats['input_tp']))/20)
        path = DEST / (place+'.ogg')
        subprocess.run(['ffmpeg','-v','error','-f','f32le','-ar','48000','-ac','2','-i','pipe:0',
                        '-c:a','libvorbis','-q:a','5','-y',str(path)], input=x.tobytes(), check=True)
        y = np.frombuffer(subprocess.check_output(['ffmpeg','-v','error','-i',str(path),'-f','f32le','-']),
                          dtype='<f').reshape(-1,2)
        assert len(y)*2 == len(extra)
        stats = meter(y)
        combined = meter(np.tile(y,(2,1))*.9 + extra*.73)
        assert float(combined['input_tp']) < -1
        row = [place, stats['input_i'], stats['input_tp'], combined['input_tp'], hashlib.sha256(path.read_bytes()).hexdigest()]
        rows.append('\t'.join(row))
        print(*row, flush=True)
    Path(__file__).with_name('Tours.tsv').write_text('theme\tLUFS-I\tdBTP\tboost_dBTP\togg_sha256\n'+'\n'.join(rows)+'\n')
