"""외부 라이브러리 없이 루프의 마지막 샘플과 Unity 임포트 규칙을 확인한다."""
import csv
from hashlib import sha256
from pathlib import Path
import re
import struct
import unittest

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'Assets/_Project'
MUSIC = ASSETS / 'Audio/Resources/Music'


class ClockworkScore(unittest.TestCase):
    def test_score_and_identical_stem_timing(self):
        code = (ASSETS / 'Scripts/Audio/GameMusic.cs').read_text(encoding='utf-8')
        fields = re.search(r'enum MusicPart\s*\{([^}]+)\}', code).group(1)
        expected = {p.strip()+'.ogg' for p in fields.split(',')}
        with (ROOT / 'Tools/Audio/Music.tsv').open(encoding='utf-8') as f:
            rows = list(csv.DictReader(f, delimiter='\t'))
        self.assertCountEqual(expected, (r['file'] for r in rows))
        self.assertCountEqual(expected, (p.name for p in MUSIC.glob('*.ogg')))
        timing = {}
        for row in rows:
            path = MUSIC / row['file']
            with self.subTest(track=path.stem):
                raw = path.read_bytes()
                self.assertEqual(sha256(raw).hexdigest(), row['ogg_sha256'])
                self.assertEqual(raw[:5], b'OggS\x00')
                header = 27 + raw[26]
                self.assertEqual(raw[header:header+7], b'\x01vorbis')
                self.assertEqual(struct.unpack_from('<BI', raw, header+11), (2, 48000))
                # 단일 Vorbis 스트림의 마지막 페이지에 기록된 끝 위치는 채널당 샘플 수다.
                end = raw.rindex(b'OggS\x00')
                self.assertEqual(raw[end+5] & 4, 4)
                frames = struct.unpack_from('<Q', raw, end+6)[0]
                self.assertEqual(frames, int(row['samples']))
                self.assertEqual(int(row['bpm'])*frames, 48000*240*int(row['bars']))
                timing[path.stem] = (row['bpm'], row['bars'], frames)
                meta = path.with_suffix('.ogg.meta').read_text()
                for setting in ('loadType: 1', 'forceToMono: 0', 'preloadAudioData: 1'):
                    self.assertIn(setting, meta)
        self.assertEqual(timing['Run'], timing['Overtime'])
