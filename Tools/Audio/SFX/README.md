# Who Put That There? · 태엽 공장 효과음

0.24.0에서 짧은 효과음 51개를 [게임 리소스](../../../Assets/_Project/Audio/Resources/SFX)에 넣었다. 게임에서는 파일을 바로 읽으므로 파이썬 도구나 네트워크가 필요 없다. 하나의 샘플이 여러 방향에서 들릴 수 있도록 모두 모노 PCM 16비트, 48kHz로 저장한다.

## 출처와 사용 범위

2026년 12월 29일 확인한 원본이다. [Sources.tsv](Sources.tsv)에 원본 링크, Git 커밋, 컨테이너·실제 음향 바이트·고지별 SHA-256을 기록했다. [Mix.tsv](Mix.tsv)에서 각 게임 파일에 사용한 소리와 길이, 피크, 50ms 구간 최대 RMS 및 결과물 SHA-256을 찾을 수 있다.

| 배포자와 고지 | 사용한 부분 | 편집·용도 |
| --- | --- | --- |
| Kenney, [Starter Kit City Builder](https://github.com/KenneyNL/Starter-Kit-City-Builder/blob/4535092b740b378b700efd9df9e27a631815b84a/README.md#license) | placement-a~d, removal-a~d, rotate, toggle의 Ogg 효과음 10개 | 설치·삭제·회전·선택과 가짜 바닥·대포·지뢰·압축기·기계식 발판에 클릭, 스프링과 저역 충격을 추가했다. |
| Kenney, [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer/blob/3fa8a04b1c01ab23db43123d4ce814a34c3fc7f0/README.md#license) | walking, jump, land, fall, break, coin의 Ogg 효과음 6개 | 보행 녹음의 서로 다른 접지점 4개를 잘라 밑창과 관절음을 더했다. 도약·착지·추락·붕괴·용암·점수에도 사용했다. |
| Soundza 배포, [SoundKit 오디오 고지](https://github.com/soundza/soundkit/blob/395f93a0cbc3a37c04efc6f5036923d4462a052f/LICENSE-AUDIO) · [고지 사본](SoundKit-CC0.txt) | fast-metal-whoosh, metal-hammer-hit-1, low-bubble-pop, party-popper-pop-with-air-rush에 내장된 MP3 효과음 4개 | 바람의 강조 지점과 충격을 분리했다. 금속 잔향을 짧게 다듬고 고무 튀는 소리, 포털과 용암의 기포, 포탄과 완주 폭죽에 합성음을 겹쳤다. |
| 프로젝트 자체 제작 | 잡음 필터, 피치가 휘는 진동, 금속 배음과 초기 반사음 | [Design.py](Design.py)에서 합성한다. 외부 샘플을 쓰지 않은 파일은 표에 `synthesis`로 표시했다. |

- 두 Kenney 프로젝트의 README 하단은 음향 효과에 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)을 명시한다. SoundKit 고지 역시 해당 디렉터리의 효과음과 편집에 CC0 1.0을 적용한다. SoundKit 원녹음의 개별 제작자 이름은 파일에 없으므로 배포자 표기를 사용했다.
- CC0에 따라 상업용 게임 포함·수정 및 공개 저장소 배포가 허용된다. 출처와 증빙은 유지한다. 이 판단은 위 효과음 20개에 한정한다. Kenney의 Godot 코드와 SoundKit의 웹 코드는 사용하지 않았다. 원본 파일과 게임용 편집본의 권리 범위를 구분한다.
- SoundKit은 외부 WAV 링크의 접근이 제한되어 커밋에 포함된 음향 바이트를 사용했다. TypeScript를 실행하지 않는다. 음악 트랙과 다른 자료는 이 도구의 다운로드 대상에 없다.

## 음향 설계

- 장치 25종은 각각 별도의 WAV를 쓴다. 조작·게임 상태 12종, 발걸음·편집·주의·점수·복귀 등 보조음 8종과 발걸음·설치 추가 변주 6종을 합쳐 51개다. 매번 같은 발로 걷는 느낌을 줄이기 위해 발걸음 4종과 설치 4종을 순환한다.
- 가까운 회전 망치의 접근음 `Whoosh`는 약 106ms, 타격음 `RotatingHammer`는 약 4ms 후 최대 피크가 온다. 고무와 금속의 첫 충격을 짧게 모아 다음 동작을 가리지 않게 했다.
- 소스별 대역 제한, 속도와 길이 조정, 비정수 배음, 초기 반사와 양 끝 페이드를 거쳤다. 소리의 가장 큰 50ms 구간을 기준으로 크기를 맞춘 다음 소프트 리미터를 적용했다. 파일당 피크는 −14.9~−7.0dBFS, 50ms 최대 RMS는 −23.8~−16.4dBFS다. 전체 WAV 용량은 1,727,460바이트다. 런타임의 디코딩 메모리 및 여러 소리가 겹친 경우의 레벨은 별도로 측정한다.

## 다시 만들기

재현에 사용한 환경은 Python 3.12, NumPy 2.3.5, SciPy 1.17.0, FFmpeg 7.1.5다. 저장소 루트에서 실행한다. 예시 출력 경로에는 검토용 파일만 둔다.

```bash
python3 Tools/Audio/SFX/Design.py /tmp/wptt-foley-cache /tmp/wptt-foley-review
diff Tools/Audio/SFX/Mix.tsv /tmp/wptt-foley-review/Mix.tsv
python3 -B -m unittest Tools.CI.test_sfx
```

첫 실행은 목록에 있는 고정 원본만 내려받아 해시를 대조한다. 이후 캐시가 있으면 오프라인에서도 실행할 수 있다. 디코더와 수학 라이브러리 버전에 따라 작은 샘플 값 차이가 날 수 있다. 새 편집본을 반영할 때는 출력 WAV만 게임 리소스에 복사해 기존 .meta를 보존하고, 결과표는 이 폴더의 Mix.tsv로 따로 옮긴다. 사용자 제작 효과음을 덮어쓰지 않도록 먼저 비교한다.

저장소 검사는 파일 목록·원본 연결·포맷·해시·중복·무음·양 끝 0·직류 오프셋·헤드룸·망치 타이밍을 확인한다. 실제 재생기의 음색, 헤드폰·스피커에서의 방향감과 동시 발음은 Unity에서 별도로 확인한다.
