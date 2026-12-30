"""런타임의 모든 효과음 이름, 편집본의 무결성 및 오디오 형식을 오프라인으로 검사한다."""
from array import array
import csv
from hashlib import sha256
from pathlib import Path
import re
import sys
import unittest
import wave

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'Assets/_Project'
BANK = ASSETS / 'Audio/Resources/SFX'


def table(filename):
    with (ROOT / 'Tools/Audio/SFX' / filename).open(encoding='utf-8') as f:
        return list(csv.DictReader(f, delimiter='\t'))


def names(path, enum):
    text = (ASSETS / 'Scripts' / path).read_text(encoding='utf-8')
    fields = re.search(r'enum\s+' + enum + r'\b[^{]*\{([^}]*)\}', text).group(1)
    return {x.strip() for x in fields.split(',') if x.strip()}


class FactorySounds(unittest.TestCase):
    def test_sources_and_routing(self):
        sources = table('Sources.tsv')
        mix = table('Mix.tsv')
        used = {name for row in mix for name in row['sources'].split(',')}
        self.assertEqual(used - {'synthesis'}, {s['name'] for s in sources})
        for s in sources:
            self.assertEqual(s['license'], 'CC0-1.0')
            for k in ('source', 'license_url'):
                self.assertRegex(s[k], r'/[a-f0-9]{40}/')
            for k in ('audio_sha256', 'container_sha256', 'license_sha256'):
                self.assertRegex(s[k], r'^[a-f0-9]{64}$')
        expected = names('Building/Rules/DeviceSpec.cs', 'DeviceKind')
        expected.update(names('Audio/EffectSamples.cs', 'SoundCue'))
        expected.update(names('Audio/SfxBank.cs', 'Accent'))
        expected.update(base + str(i) for base in ('Step', 'Lock') for i in range(2, 5))
        self.assertEqual({file.stem for file in BANK.glob('*.wav')}, expected)
        self.assertCountEqual((r['file'] for r in mix), (name+'.wav' for name in expected))
        self.assertEqual(len({row['wav_sha256'] for row in mix}), len(mix))

    def test_transit_bank_matches_game_and_reel(self):
        bank = BANK.parent / 'Transit'
        expected = names('Audio/TransitSound.cs', 'TransitCue')
        files = list(bank.glob('*.wav'))
        self.assertCountEqual((f.stem for f in files), expected)
        mix = (ROOT / 'Tools/Capture/Mix.py').read_text(encoding='utf-8')
        self.assertLessEqual(set(re.findall(r'"Transit/(\w+)"', mix)), expected)
        self.assertEqual(len({sha256(f.read_bytes()).digest() for f in files}), len(files))
        for file in files:
            with self.subTest(file=file.stem):
                self.assertTrue(file.with_suffix('.wav.meta').is_file())
                with wave.open(str(file), 'rb') as wav:
                    self.assertEqual((wav.getframerate(), wav.getsampwidth(), wav.getnchannels()), (48000, 2, 1))
                    frames = array('h', wav.readframes(wav.getnframes()))
                if sys.byteorder != 'little':
                    frames.byteswap()
                self.assertTrue(0 < len(frames) < 2 * 48000)
                self.assertEqual((frames[0], frames[-1]), (0, 0))
                self.assertTrue(3200 < max(map(abs, frames)) < 16500)

    def test_waveforms(self):
        for row in table('Mix.tsv'):
            file = BANK / row['file']
            with self.subTest(file=file.stem):
                self.assertTrue(file.with_suffix('.wav.meta').is_file())
                self.assertEqual(sha256(file.read_bytes()).hexdigest(), row['wav_sha256'])
                with wave.open(str(file), 'rb') as wav:
                    self.assertEqual((wav.getframerate(), wav.getsampwidth(), wav.getnchannels()), (48000, 2, 1))
                    frames = array('h', wav.readframes(wav.getnframes()))
                if sys.byteorder != 'little':
                    frames.byteswap()
                self.assertEqual(len(frames), int(row['ms'])*48)
                self.assertEqual((frames[0], frames[-1]), (0, 0))
                self.assertLess(abs(sum(frames) / len(frames)), 32)
                self.assertTrue(3200 < max(map(abs, frames)) < 16500)
                peak_ms = max(range(len(frames)), key=lambda i: abs(frames[i])) / 48
                if file.stem == 'RotatingHammer':
                    self.assertLess(peak_ms, 20)
                elif file.stem == 'Whoosh':
                    self.assertTrue(90 <= peak_ms <= 120)
