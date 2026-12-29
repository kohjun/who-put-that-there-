"""FFmpeg로 게임용 Ogg를 디코딩해 길이와 이음새, 스테레오, 음량을 검사한다."""
import json
import subprocess

import numpy as np
from Clockwork import RATE, FORM, OUTPUT


def decode(title):
    cmd = ["ffmpeg", "-nostdin", "-v", "error", "-xerror", "-i", str(OUTPUT / (title + ".ogg")),
           "-f", "f32le", "-"]
    return np.frombuffer(subprocess.check_output(cmd), dtype="<f").reshape(-1,2)


def meter(samples):
    cmd = ["ffmpeg", "-nostdin", "-hide_banner", "-nostats", "-f", "f32le", "-ar", str(RATE),
           "-ac", "2", "-i", "pipe:0", "-af", "loudnorm=print_format=json", "-f", "null", "-"]
    report = subprocess.run(cmd, input=samples.astype("<f").tobytes(),
                            stderr=subprocess.PIPE, check=True).stderr
    return json.loads(report[report.rindex(b"{"):report.rindex(b"}")+1])


def inspect(key, samples):
    assert np.isfinite(samples).all()
    bpm, bars = FORM.get(key, FORM["Run"])
    assert len(samples)*bpm == RATE*240*bars, (key, len(samples))
    rms = np.sqrt(np.mean(samples**2,axis=0))
    width = np.sqrt(np.mean((samples[:,1] - samples[:,0])**2))
    stats = meter(samples)
    step = np.max(abs(samples[0] - samples[-1]))
    # 비교 기준은 루프 양끝 50ms의 일반적인 인접 샘플 변화량이다.
    local = np.diff(np.vstack([samples[-2400:], samples[:2400]]), axis=0)
    tolerance = max(.007, np.percentile(np.abs(local), 99.9))
    print(f"{key:12}  {len(samples):8}   {stats['input_i']:>7} LUFS  {stats['input_tp']:>6} dBTP"
          f"   RMS {rms.round(4)}   L-R {width:.4f}   seam {step:.5f}/{tolerance:.5f}", flush=True)
    assert rms.min() > .013 and rms.min()/rms.max() > .78
    assert width > .004
    assert -25 < float(stats["input_i"]) < -16
    assert float(stats["input_tp"]) <= -1.25
    assert step < tolerance


if __name__ == "__main__":
    for name in FORM:
        inspect(name, decode(name))
    inspect("Boost", decode("Run") * .9 + decode("Overtime"))
