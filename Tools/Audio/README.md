# Who Put That There? · 구름 위의 태엽 공장

[60초 미리듣기](WhoPutThatThere024.mp3) · [게임용 음악](../../Assets/_Project/Audio/Resources/Music) · [효과음 원본과 라이선스](SFX/README.md) · [설정과 시험](../../SETUP.md#소리와-하늘-확인)

## 배경 음악

네 곡과 막판 강화용 타악기를 [Clockwork.py](Clockwork.py)에서 이 게임을 위해 작곡하고 합성했다. 외부 음원, 기존 곡의 악보, 상용 악기나 샘플을 사용하지 않았다. 반짝이는 금속 건반, 짧은 플럭, 바람 소리와 탄력 있는 베이스를 공통으로 쓴다. 4분의 4박자다. 레이스에서는 8마디 단위로 주선율을 주고받고 도중에 악기 수를 줄인 후 다시 쌓는다. 공간 잔향과 딜레이 끝을 시작 지점에 섞었다.

| 곡 | 리소스 | BPM · 마디 | 한 바퀴 | LUFS-I | 최대 dBTP |
| --- | --- | --- | ---: | ---: | ---: |
| 구름 위 출근길 · 메뉴·대기·제작 | [Loft](../../Assets/_Project/Audio/Resources/Music/Loft.ogg) | 100 · 32 | 76.80초 | −19.79 | −5.61 |
| 딸깍, 조립 시작 · 대전 설치 | [Assembly](../../Assets/_Project/Audio/Resources/Music/Assembly.ogg) | 120 · 24 | 48초 | −19.47 | −6.24 |
| 하늘 특급 배송 · 주행 | [Run](../../Assets/_Project/Audio/Resources/Music/Run.ogg) | 144 · 64 | 106.67초 | −18.50 | −6.59 |
| 마감 60초 · 추가 타악기 | [Overtime](../../Assets/_Project/Audio/Resources/Music/Overtime.ogg) | 144 · 64 | 106.67초 | −23.24 | −3.70 |
| 강화가 다 적용된 레이스 | Run × 0.9 + Overtime | 144 · 64 | 106.67초 | −17.82 | −2.27 |
| 오늘의 출하왕 · 완주와 결과 | [Podium](../../Assets/_Project/Audio/Resources/Music/Podium.ogg) | 120 · 16 | 32초 | −18.99 | −7.04 |

레벨은 저장소 Ogg를 FFmpeg로 다시 디코딩해 48kHz 스테레오 원본에서 측정했다. 설정 음량, Unity 재압축, 여러 효과음과 기기 출력을 통과한 값은 달라진다. 네 곡의 합계는 약 4분 23초다. 타악기는 레이스와 같은 5,120,000샘플로 만들어 음악의 어디에서 강화를 켜도 박자가 맞는다. 두 음원을 같은 DSP 시각에 재생하고 조건이 맞을 때만 타악기 음량을 올린다.

미리듣기는 편집한 MP3다. 0초에 대기, 14.4초에 설치, 24.4초에 주행, 약 38초에 막판 강화, 51초에 결과가 나온다. 20.5초부터 약 16초 동안 게임용 효과음을 겹쳤다. 측정치는 −19.17 LUFS-I, −2.65 dBTP다. 게임에서는 이 파일을 재생하지 않는다.

## 재현과 회귀 검사

게임에는 도구 설치가 필요 없다. [Music.tsv](Music.tsv)에 각 Ogg의 SHA-256과 음원 길이를 기록했다. `python3 -B -m unittest Tools.CI.test_music Tools.CI.test_sfx`로 네트워크 없이 파일·임포트 설정·효과음 경로와 샘플 수를 검사한다.

제작 환경은 Python 3.12, NumPy, SciPy, FFmpeg의 libvorbis와 loudnorm이다. 저장소 루트에서 `python3 -B Tools/Audio/CheckScore.py`를 실행한다. 각 파일과 강화 조합의 레벨, 좌우 차이와 루프 경계의 변화폭을 검사한다. `python3 -B Tools/Audio/Clockwork.py Run Overtime`으로 두 트랙만, 인자 없이 전체를 다시 만들 수 있다. 이 명령은 기존 Ogg를 교체하므로 별도 작업 사본에서 실행한다. Ogg 스트림 번호가 달라질 수 있어 재생성 시 디코딩한 PCM도 비교하고, 채택할 때만 Music.tsv를 갱신한다. Unity의 .meta는 그대로 둔다.

10분 검사는 `python3 -B Tools/Audio/CheckMix.py`로 실행한다. 효과음 100%에서 1.4초 간격으로 12종을 동시에 울리고, 발걸음을 사이에 넣고, 마지막 60초에 타악기를 추가한다. Unity의 거리 감쇠와 알림에 의한 음악 감쇠 없이 중앙에 합산한다. 배열과 FFmpeg 처리를 위해 여유 메모리 약 2GB 이상을 권장한다. 고정 입력에서 음악 65%는 −21.62 LUFS-I와 −5.36 dBTP, 음악 100%는 −18.20 LUFS-I와 −2.36 dBTP였다. 두 시나리오 모두 절댓값 1을 초과한 샘플이 없었다. 이 시험에서 모든 가능한 동시 발음과 실제 장치 출력을 다루지는 않는다.

Unity에서는 GameMusicTests, RaceAudioTests, LocalPairPlayTests로 음원 형식, 반복과 전환, 조절값, 동시 재생 제한, 접촉 판정과 모드 전환을 확인한다. 실제 헤드폰의 거리감과 음색, 장시간 반복 피로도는 [검증 목록](../../KNOWN_ISSUES.md)에 남긴다.

## 코스 테마 6곡

[LineTour.py](LineTour.py)는 Clockwork의 오리지널 악기를 재사용한다. 사탕 조립소는 실로폰 계열, 태엽 시계탑은 종, 비눗방울 만은 짧은 발현음, 한밤의 작업장은 신스, 구름 특급은 리드 악기, 고철 산맥은 끊어 치는 리듬으로 구분한다. 저장소 루트에서 `python3 -B Tools/Audio/LineTour.py`로 다시 합성하면 Tours 폴더의 Ogg 6개와 [측정표](Tours.tsv)를 갱신한다.

144 BPM·32마디, 48 kHz 스테레오로 채널당 2,560,000샘플이다. 저장된 Ogg를 다시 디코딩한 통합 음량은 −19.01~−18.79 LUFS다. 강화 때 주행곡 0.9배와 추가 타악기 0.73배를 합쳤을 때 가장 높은 트루피크는 −2.05 dBTP다. 실제 Unity의 효과음 합산과 최종 출력은 따로 확인한다.
