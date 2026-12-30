# Who Put That There? 플레이 촬영

Unity Editor의 PlayMode 전용 촬영 도구다. 플레이어 빌드나 계정 로그인이 필요 없다. 원본은 게임 카메라의 실제 URP 렌더링이고, 한글 상태와 순위 표식은 별도 파일로 합성한다. 영상에 나오는 로봇 세 명은 사람이 직접 플레이한 온라인 매치가 아니다. 실제 로컬 호스트와 클라이언트 두 명이 장치를 설치하고, 이후 미리 정한 이동 입력을 호스트 시뮬레이션에 넣는다. 컷 사이에 시작 위치와 카메라가 바뀐다.

## 촬영 절차

1. 저장소 루트의 SETUP.md에 따라 Sky Factory 씬과 프리팹을 생성하고 Validate Project를 통과한다.
2. 이 폴더의 FactoryReel.cs를 Assets/_Project/Tests/PlayMode/에 임시 복사한다. Unity의 Window > General > Test Runner > PlayMode에서 `FactoryReel`의 세 검사를 실행한다. `CaptureProgrammedPlay`가 영상과 51장을, `CaptureCourseTraps`가 함정 영상과 12장을, `MeasureCameraCosts`가 성능 비교 사진 6장과 계측 로그를 남긴다. 각각 따로 실행할 수도 있다. Linux 무인 실행 시 Xvfb와 OpenGL Core를 지원하는 그래픽 드라이버가 필요하다. Unity 실행 옵션으로 `-force-glcore -screen-width 1280 -screen-height 720`을 사용한다. `-nographics`에서는 촬영할 수 없다.
3. 완료 후 임시로 복사한 스크립트를 Unity Project 창에서 제거한다. 촬영 원본과 투영 좌표, 실제 순위 등은 저장소 루트 TestResults/Capture/raw와 frames.txt에 남는다. 재촬영하면 같은 이름의 파일은 덮어쓴다.
4. Python 3.10 이상, Pillow 10 이상과 ffmpeg가 있는 환경에서 아래 명령을 저장소 루트 기준으로 실행한다. 첫 명령은 게임의 한글 폰트로 촬영용 표식을 입히며 원본을 유지한다. 두 번째 명령은 30Hz 주행을 초당 24프레임으로 재생하는 무음 영상이다. 세 번째 명령은 코스 함정만 30fps로 연결한다.

```sh
python3 Tools/Capture/Caption.py TestResults/Capture
ffmpeg -framerate 24 -start_number 0 -i TestResults/Capture/film/%04d.jpg -frames:v 883 -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart TestResults/Capture/FactoryReel.mp4
ffmpeg -framerate 30 -i TestResults/Capture/raw/traps/%04d.jpg -frames:v 720 -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart TestResults/Capture/CourseTraps032.mp4
```

`CaptureCourseTraps`는 실험실에서 [코스별 첫 함정](../../LEVEL_RESEARCH.md#코스-함정-위치) 위로 한 명을 옮기고 2초씩 촬영한다. 원본 17~28번은 호스트가 해당 함정의 피격 효과를 기록한 순간이다. 하강 기류는 18틱에 뛰고, 방울 감옥은 39·43·47틱에 점프한다. HUD는 숨기며 게임 오디오를 녹음하지 않는다. 편집본과 별도로 위 명령으로 만든 무음 영상을 남긴다.


| 프레임 | 컷 | 대표 사진 |
| --- | --- | --- |
| 0–47 | 설치 미리보기와 호스트의 설치 확정 | 01_Build, 01_Placed |
| 48–103 | 주자가 자신의 회전 망치에 맞는 순간과 직후 | 02_Contact, 02_Impact, 02_Knockback |
| 104–162 | 결승 지점 주행과 세 명의 순위, 승리 동작 | 03_Gate, 03_Sprint, 03_Leaders, 03_Cheer |
| 163–282 | 추가 공식 코스 여섯 곳을 각 20프레임씩 촬영 | 04_Candy ~ 09_Scrap, 각 Run 버전 |
| 283–342 | 도전 코스 3개, 전경과 근경 | 10_Spire ~ 12_Crossfire, 각 Run 버전 |
| 343–522 | 태엽 대회전 승선과 첫 광장 | 13_Rotor |
| 523–702 | 하늘 환승역 첫 열차 | 14_Train |
| 703–882 | 와르르 빌딩숲 경고와 추락 | 15_Tower |

마지막 세 컷은 실험실의 단독 주자다. 회전교와 열차는 완주 테스트와 같은 `KineticPilot`의 도입부를 찍는다. 빌딩에서는 첫 옥상에 머물러 붕괴를 기다린다. 각각 Board, 기본, Ride, Action의 네 장을 남긴다. 전체 영상은 약 36.79초다. 기존 구도 39장과 분기 지점 12장(이름이 `Route`로 끝남)을 각각 원본과 자막판으로 남긴다. `raw/16_*` 6장은 성능 비교 전용 원본이다. 모두 합해 JPG 108장을 기록한다.

### 같은 시점의 렌더링 비용 비교

`CompareRendering`은 회전교·열차·빌딩 순서로 지형과 카메라를 고정한다. 기구를 같은 152틱 위치에 놓고 기본(Full)과 성능 우선(Eco)을 번갈아 먼저 측정한다. 셰이더의 시간 기반 구름과 물결은 흐를 수 있다. 1280×720 단일 샘플 RenderTexture에 5회 예열 후 20회씩 따로 렌더링하고 한 픽셀을 CPU로 읽어 완료를 기다린다. `WPTT Render` 로그에서 P50과 P95를 ms로 읽는다. HUD·녹화·사진 저장을 제외한 단일 카메라의 동기 렌더링 시간이다. 느린 소프트웨어 렌더러(SW)나 특정 GPU의 한 번 측정한 값으로 실제 PC의 FPS를 추산하지 않는다.

사진은 1600×900, 영상 프레임은 960×540이며 JPEG 품질은 97이다. 비어 있는 사진, 망치 미피격, 완주자 수 불일치, 접속 시간 초과는 테스트 실패로 기록한다. 촬영용 오버레이는 게임 HUD 검증을 대신하지 않는다.

`CaptureProgrammedPlay`에서 CPU로 읽은 픽셀을 직접 JPEG로 변환한다. 텍스처를 다시 업로드하지 않는다. CI에서는 기존 영상 883프레임, 함정 720프레임과 원본 69장을 확인하고 구간별 파일 저장 간격을 남긴 후에만 편집을 진행한다. 이 간격에는 주행·렌더링·인코딩·저장이 모두 들어간다. 이전에 저장 시간이 길었던 `0709.jpg`와 3초 넘게 걸린 영상 프레임은 `WPTT JPG`로 카메라 렌더 호출, 픽셀 읽기와 동기화, JPEG 인코딩과 파일 쓰기를 각각 ms로 기록한다.

### 소리 넣기

저장소 루트에서 `python3 Tools/Capture/Mix.py TestResults/Capture`를 실행한다. 이때 무음 MP4의 파일명은 `FactoryReel.mp4`로 맞춘다. frames.txt에서 설치 확정, 첫 피격과 첫 완주 프레임을 읽고 같은 프로젝트의 구름 특급 음악과 효과음을 입힌다. 소리 있는 사본은 WhoPutThatThere032.mp4에 기록한다. 영상·사진은 연출된 PlayMode 기록이며, UI 표식과 음향은 검토용 후처리다. 수동 Actions로 공개 촬영할 때는 [실행 안내](../../GITHUB_ACTIONS.md#playmode-영상과-스크린샷)를 따른다.
