"""10분 레이스에서 효과음 12채널과 음악을 오프라인으로 합산한다.

원본의 음량 여유를 확인하기 위한 고정 시나리오다. Unity의 재압축과 거리 감쇠,
음악 자동 감쇠와 피치 변화는 적용하지 않는다. 모든 소리를 중앙에서 재생한다.
"""
import wave

import numpy as np
from CheckScore import decode, meter, OUTPUT, RATE


def samples(path):
    with wave.open(str(path)) as wav:
        assert (wav.getframerate(), wav.getsampwidth(), wav.getnchannels()) == (RATE, 2, 1)
        return np.frombuffer(wav.readframes(wav.getnframes()), dtype='<i2').astype('f') / 32768


def test_race():
    run = decode('Run')
    extra = decode('Overtime')
    n = 600 * RATE
    music = np.tile(run, (n // len(run) + 1, 1))[:n]
    start = 540 * RATE
    alpha = np.minimum(1, np.arange(n-start) * 1.8 / RATE)[:, None]
    music[start:] = music[start:] * (1 - .1 * alpha) + extra[np.arange(start, n) % len(run)] * alpha

    clips = {p.stem: samples(p) for p in (OUTPUT.parent / 'SFX').glob('*.wav')}
    keys = sorted(clips)
    rng = np.random.default_rng(870)
    front, background, fg_sum, bg_sum = np.zeros((4, n), 'f')
    voices = np.zeros(n, 'i2')

    def event(key, index, primary, gain):
        end = min(n, index + len(clips[key]))
        signal, weights = (front, fg_sum) if primary else (background, bg_sum)
        signal[index:end] += gain * clips[key][:end-index]
        weights[index:end] += gain
        voices[index:end] += 1

    # 1.4초마다 서로 다른 소리 12종을 한꺼번에 재생하고 남는 채널에 발소리를 끼워 넣는다.
    for first in range(0, n, round(1.4 * RATE)):
        for i, key in enumerate(rng.choice(keys, size=12, replace=False)):
            event(key, first, i <= 3, .72 if i <= 3 else .32)
        for t in (1, 2, 3):
            index = first + round(t * .35 * RATE)
            if index < n and voices[index] < 12:
                event(rng.choice(['Step', 'Step2', 'Step3', 'Step4']), index, True, .39)
    assert voices.max() == 12
    # SfxVoices.Mix의 두 그룹별 합산 제한과 같은 수치를 사용한다.
    effects = front / np.maximum(1, fg_sum / 1.12) + background / np.maximum(1, bg_sum / .46)
    return music, effects


if __name__ == '__main__':
    bgm, sfx = test_race()
    for level in (.65, 1.):
        output = level * bgm + sfx[:, None]
        assert np.isfinite(output).all()
        peak = np.abs(output).max()
        stats = meter(output)
        print(f"음악 {level:.0%}, 효과음 100% · 피크 {peak:.4f} · {stats['input_tp']} dBTP · "
              f"{stats['input_i']} LUFS-I", flush=True)
        assert peak < 1 and float(stats['input_tp']) < 0
