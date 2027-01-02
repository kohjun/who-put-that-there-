# Who Put That There? 화면 검토

## 0.59.0 태엽 로봇과 코스별 건물

[0.58 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53290905733)과 [0.59 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53295019670)을 대조했다. [Unity 실행](https://github.com/kohjun/who-put-that-there-/actions/runs/53295019670)은 `dd157149`로 진행했다. [전후 영상](Tools/Art/Direction/WPTT059Review.mp4), [주행 영상](Tools/Art/Direction/WPTT059Run.mp4), [전후 사진과 건물 12쪽](Tools/Art/Direction/WPTT059Design.pdf)을 남겼다. 카메라 원본 47쌍을 묶는 방법은 [촬영 절차](Tools/Capture/README.md#059-촬영본-대조)에서 확인한다.

### 눈으로 확인한 장면

- 93번 인사에서 엄지와 손목 띠, 신발 밑창과 금속 캡이 서로 구분된다. 22번 비눗방울 만에서는 뒷태엽과 머리 뒤 통풍구가 보인다. 출발대 모형은 화면 양쪽에서 일부 잘리고 조개극장은 왼쪽 원경에 들어온다. 비행체와 겹치는 형상은 분리했지만 먼 배경의 밝은 부품은 안개 속에서 대비가 낮다.
- `Brace_008`과 `Brace_020`에는 반동과 선 자세로 돌아오는 구간이 남았다. 몸을 눕혔을 때 부츠 외곽과 귀 옆 캡이 보인다. 연쇄 타격에서는 기존 별과 파편에 단발 효과를 겹치지 않는다. 모든 자세에서 손 그림자가 바닥에 정확히 닿는지는 추가 검토가 필요하다.
- `96_Course`에서 외부 카메라와 주자 사이로 열기구가 들어온다. 같은 틱 반대편에서 촬영한 `13_Course`에서는 로봇의 발이 보인다. 이 비교를 위해 원본 촬영 경로를 유지했다. 실제 추적 카메라와 자유 시점에서 양쪽 접근 경로를 더 확인한다.
- `00_Course`부터 `12_Course`까지는 Unity에서 외벽과 가동부만 보이게 촬영한 사진이다. 실제 코스 속 크기와 위치는 일반 주행 장면에서 확인한다. 13개 모델 모두 프레임 안에 들어왔다.
- 종전 HUD 게이지와 단축키 표시 검사를 통과했다. 147장 중 로비, 설정, 상점에 해당하는 6장에서만 긴 남색 윤곽선이 잡혔다. 원본 두 세트의 4,064개 파일을 각 갤러리 브랜치의 Git 객체와 대조했다. 오프라인 비교 페이지와 압축 파일의 PNG 94장이 원본과 일치했다. 320~1920픽셀 사이의 일곱 화면 크기와 47개 장면의 전환 동작을 확인했다.

### 표시 모델 검증

- 표준 외장은 근거리 2,700정점과 5,172삼각형, 원거리 1,196정점과 2,196삼각형이다. 두 본에 걸친 정점은 각각 156개, 84개다. 별도의 작업복과 얼굴은 이 수치에서 제외했다. 두 거리 단계에서 양팔과 양 무릎의 연결부를 0도에서 82도까지 1도씩 굽힌 664가지 조건의 외부 검사에서 뒤집힌 면이 없었다.
- 대형 건물 13개는 외벽과 구동부를 합쳐 39,727정점과 53,062삼각형이다. 비행체를 0.5초 간격으로 48회, 고정 건물과 회전부를 네 시점에서 대조했다. 위치를 조정한 뒤 검사한 시점에서는 교차가 검출되지 않았다. 주행면의 외부 수치 검사는 17,090가지 치수와 형상 조합을 다뤘다. 이 검사는 Unity에서 전 코스를 사람이 완주한 기록과 구별한다.
- [대화형 모델 보기](Tools/Art/Direction/WPTT059Models.zip)는 게임용 정점을 별도 조명과 시험 자세로 그린다. 양쪽 로봇의 관절 조절, 가중치 표시, 13개 건물, 13개 왼쪽 출발 모형과 화면 너비 320~1920픽셀의 조작을 확인했다.

### 같은 틱의 두 해상도

16슬롯이 접속한 TCP 방의 정지 구간에서 5회 준비 후 20회씩 측정했다. 720p를 먼저 그리고 1080p를 그렸다. 소프트웨어 렌더링과 동기식 픽셀 읽기가 포함된다. 실제 플레이어의 GPU 시간이나 목표 프레임 달성률은 이 표에서 알 수 없다.

| 출력 | 설정 | 중앙값 (ms) | 95백분위 (ms) |
| --- | --- | ---: | ---: |
| 720p | 일반 | 219.07 | 273.00 |
| 720p | 성능 우선 | 226.06 | 257.41 |
| 1080p | 일반 | 388.99 | 439.28 |
| 1080p | 성능 우선 | 370.26 | 401.08 |

1080p의 중앙값은 성능 우선에서 18.73ms 낮았다. 720p에서는 같은 옵션에서 오히려 6.99ms 높았다. 두 조건 모두 측정 횟수가 적고 소프트웨어로 그렸다. 실제 GPU에서 두 해상도의 측정 순서를 바꾸고 반복해 보기 전에는 최적화 효과를 단정하지 않는다.

## 0.58.0 주행로와 태엽 로봇

[전후 영상](Tools/Art/Direction/WPTT058Review.mp4)의 왼쪽이 [0.57 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53287332443), 오른쪽이 [0.58 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53290905733)이다. [주행 영상](Tools/Art/Direction/WPTT058Run.mp4)은 같은 순서의 0.58 화면이다. [12쪽 비교 자료](Tools/Art/Direction/WPTT058Design.pdf)의 사진을 누르면 원본이 열린다.

- Unity PlayMode에서 자동 입력과 미리 배치한 주자, 연출 카메라를 사용했다. 일부 지형은 에디터에서 크기와 경사를 조절한 사본이다. 두 버전에서 같은 시퀀스와 프레임 번호를 맞췄다. [촬영 및 비교 방법](Tools/Capture/README.md#058-주행과-로봇-비교)을 참고한다.
- 약 2초부터 달리는 신발과 태엽, 6초부터 나선 경사로의 하부, 14초부터 비눗방울 만, 25초부터 야간의 곡선 도로, 34초부터 인사와 환호를 볼 수 있다. 경기 중에는 로봇이 화면에서 작다. 표정과 손목은 근접 촬영으로 따로 확인한다.
- [회전 가능한 3D 모델](Tools/Art/Direction/WPTT058Models.zip)은 지형 7종을 동일한 배율로 전환하고, 추가한 13개 건물을 하나씩 확대해 본다. 정지 형태를 게임의 메시 생성 코드에서 가져왔다. 조명과 지형 배색은 검토용이다. Chromium에서 320~1920px 일곱 가지 폭, 모델 전환, 삼각망, 드래그와 시점 복귀를 확인했다.

[현재 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53290905733) 2,025장과 이전 원본 2,018장의 Git 해시를 대조했다. 비교 HTML과 ZIP의 80장은 원본과 일치했다. Chromium에서 일곱 가지 화면 폭과 40개 장면의 전환 및 보기 모드를 확인했다. 1080p 추가 사진 7장 모두 중앙 구도가 같은 틱의 720p 화면과 대응했다. 147장 중 긴 남색 버튼 윤곽선은 대기실 2장, 설정 1장, 장치 상점 3장에서만 감지됐다. HUD 시계 세 장의 게이지는 98.6%, 48.6%, 14.1%였다.

용광로 급강하의 밝은 경로 표식과 겹쳐 보이던 진한 가로띠가 줄었다. `27_Drive`의 화면 아래쪽 명도 폭은 66.80에서 34.76으로 바뀌었다. 고철 산맥과 천공 도약탑에서는 출발 지점 왼편의 건물 차이를 확인할 수 있다. 반면 나선 도로의 새 옆면은 멀리서 보면 변화가 작고, 원형 섬 외부 카메라에서는 두 버전 모두 열기구가 주자 일부를 가린다. `film/Run2_020`은 연출용 카메라로 찍었다. 실제 조작 카메라에서도 같은 가림이 있는지 추가 검증이 필요하다.

| 표시 메시 하나 | 0.57 정점 | 0.58 정점 | 0.57 삼각형 | 0.58 삼각형 |
| --- | ---: | ---: | ---: | ---: |
| 기본 나선 경사로 | 5,232 | 1,946 | 2,616 | 3,888 |
| 기본 원형 섬 | 1,920 | 770 | 896 | 1,536 |
| 기본 곡선 도로 | 4,208 | 1,562 | 2,104 | 3,120 |
| 비눗방울 만의 10×8m 쿠션 | 434 | 770 | 864 | 1,536 |
| 사탕 조립소의 8×8m 발판 | 674 | 722 | 1,344 | 1,440 |
| 태엽 시계탑의 8×8m 계단 | 626 | 674 | 1,248 | 1,344 |
| 공장의 20×14m 판 | 228 | 242 | 320 | 400 |

단면 사이의 정점을 공유해도 삼각형은 늘었다. 위 표는 메시 생성 시의 좌표와 인덱스를 세었다. 기존 충돌용 메시, 텍스처, 후처리 비용은 포함하지 않았다. 건물 한 동은 684~2,176삼각형이며 일반 모드에서만 보인다.

수정 도중 나선 윗면의 대각선을 반대로 나눴을 때 중앙 주행면이 충돌면과 최대 57.09mm 어긋났다. 두 면의 삼각형을 맞춘 뒤 같은 C# 좌표 검사에서 나선 2,545종의 중앙부 오차가 0.001mm 미만이었다. 곡선 936종에서 같은 오차는 0이었다. 편집용 설정을 포함한 계산값으로, 플레이어의 발 애니메이션 전체에 대한 측정값과는 구분한다. [실제 테스트 범위](KNOWN_ISSUES.md#0580-확인-범위)에서 계측 조건을 확인할 수 있다.

## 0.57.0 주행판과 구조물

[전후 영상](Tools/Art/Direction/WPTT057Review.mp4)은 왼쪽이 [0.56 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53170923866), 오른쪽이 [0.57 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53287332443)이다. [변경 후 주행](Tools/Art/Direction/WPTT057Run.mp4)과 [전후 사진 10쪽](Tools/Art/Direction/WPTT057Design.pdf)을 함께 확인한다. PDF 사진을 누르면 해당 PNG가 열린다.

- [Unity PlayMode](https://github.com/kohjun/who-put-that-there-/actions/runs/53287332443)에서 로컬 자동 입력으로 열 구간을 기록했다. 1.6초부터 사탕 조립소 실내, 12.8초부터 비눗방울 만, 마지막 3초는 와르르 빌딩숲의 기본 추적 시점이다. 구간 시작 배치, 외부 카메라와 맵 편집 사본을 포함한다. 각각 581프레임, 15fps, 약 38.73초다. 배속, 중간 프레임 생성, 색 보정과 소리는 없다.
- [발판 12종을 따로 본 그림](Tools/Art/Direction/WPTT057Supports.png)은 게임의 지지대 메시를 Blender에 모아 색을 입힌 형태 검토용 렌더다. 왼쪽 위부터 사탕 조립소, 태엽 시계탑, 비눗방울 만, 한밤의 작업장 순서다. 실제 게임 캡처와 조명과 재질이 다르다.
- 항구의 기포 가장자리와 웨하스 무늬는 출발대와 가까운 시점에서 뚜렷해졌다. 먼 전경에서 발판 아래쪽 일부는 상판에 가려진다. 용광로 급강하는 하단 명도 폭이 31.07에서 66.80으로 커져 이동할 때 흰 표식과 무늬가 경쟁하는지 먼저 확인할 곳이다.
- [검사 방법](Tools/Capture/README.md#057-주행면과-구조물-비교)에 따라 같은 순간에 세 코스의 바닥만 네 가지 조건으로 비교했다. 사탕 조립소의 하단 명도 폭은 평균색 0.00, 인쇄 10.24, 상세 마감 23.82, 둘을 합치면 31.91이었다. 비눗방울 만은 같은 순서로 0.00, 9.44, 16.39, 24.33이었다. 한밤의 작업장은 0.00, 6.43, 5.64, 9.29였다. 측정 영역에는 바닥 표식과 그림자도 들어간다.
- 비교 페이지 32쌍과 ZIP의 PNG 64장을 캡처 원본과 바이트 단위로 대조했다. 가로 320~1,920px의 일곱 해상도에서 페이지 폭과 버튼을 확인했다. 윤곽선 검사 147장 중 대기실 2장, 설정 1장, 장치 상점 3장에만 긴 윤곽선이 유지됐다. 타이머 게이지는 98.6%, 48.6%, 14.1%였다.
- 촬영 뒤 바뀐 선착장 받침 간격과 실제 GPU에서 확인할 항목은 [검증 범위](KNOWN_ISSUES.md#0570-확인-범위)를 참고한다.

| 대상 | 일반 모드 | 성능 우선과 대체 경로 |
| --- | --- | --- |
| 코스 주행판 | 지원되는 화면 장치의 `BuoyVinyl`에서 인쇄, 법선, 차폐, 볼록부 잉크와 광택을 표시한다. | 성능 우선은 인쇄와 기본 광택을 남기고 상세 지도의 읽기를 생략한다. 셰이더를 쓸 수 없으면 원래 도료 경로를 따른다. |
| 항구 렌즈와 선체 | BAY2에서 거칠기 0.23과 0.34를 구분한다. 원본의 금속도는 모두 0이다. | 원본이 URP Lit이고 그래픽 장치가 `StageEnamel`을 지원할 때 정점별 마감을 읽는다. 성능 우선 토글과 독립적이다. BAY1의 광택은 0.46이다. 사용자 셰이더는 유지한다. |
| 맵 전용 함정 | 설치된 가동부의 그림자와 받침 아래의 접촉 음영을 따로 처리한다. | 투영 그림자는 실제 광원과 그림자 설정에 따른다. 설치 전 미리보기와 숨긴 층에는 접촉 음영을 만들지 않는다. |

## 0.56.0 전체 코스와 장치

[전후 비교 영상](Tools/Art/Direction/WPTT056Review.mp4)과 [주행 영상](Tools/Art/Direction/WPTT056Run.mp4)은 같은 입력 구간으로 만든 32초 무음 영상이다. [21쪽 비교 자료](Tools/Art/Direction/WPTT056Design.pdf)에서 이미지를 누르면 [Unity 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53170923866)이 열린다. 1080p 사진은 게임 카메라로 별도 촬영했다. 720p 게임 화면과 영상은 화면 구성을 바꾸거나 색을 보정하지 않았다.

- 화면 147개의 윤곽선 검사에서 대기실 2장, 설정 1장, 장치 상점 3장에만 긴 남색 테두리가 나왔다. 시간 게이지는 출발 시 98.6%, 중간 시점 48.6%, 결승 부근 14.1%로 줄었다. 수치는 검사기에만 표시했다.
- 비교 페이지의 32쌍과 UI 모음 16장의 파일을 원본과 바이트 단위로 대조했다. 가로 320~1,920px의 일곱 화면에서 비교 페이지의 조작부와 넘침을 점검했다. 두 영상은 각각 960프레임을 디코딩해 확인했다.
- 13개 코스에서 하늘과 노면의 색이 구분된다. 사탕 조립소의 상층과 하층이 겹쳐 보이는 곳, 720p에서 멀리 떨어진 곡선과 공중 보행로의 가장자리는 실제 GPU에서 이동 중에도 확인해야 한다.

[영상과 사진 조사](ASSET_RESEARCH.md#056-폴가이즈의-코스와-영상-조사)를 바탕으로 배경보다 다음 발판과 움직이는 타격부가 먼저 읽히도록 조정했다. 로봇의 태엽, 얼굴창과 배색은 이 게임의 기준으로 삼았다.

| 비교할 장면 | 확인할 부분 |
| --- | --- |
| `81_Drive`, `82_Course` | 출발대에서 다음 섬의 윗면이 보이는지, 전경에서 지름길과 복귀로가 구분되는지 본다. |
| `05_Race`, `20_Drive`부터 `31_Drive` | 13개 코스의 전경과 원경, 점프 거리, 착지선과 실제 끝의 차이를 확인한다. |
| `03_Shop`, `11_Shop`, `12_Shop`, `19_Combo` | 진열대와 주행 화면에서 같은 장치를 식별하고 표식이 작동 상태를 가리지 않는지 본다. |
| `01_Menu`, `02_Lobby`, `74_Outfit`, `17_Awards` | 출발 고리와 로봇의 겹침, 모자와 얼굴창의 광택, 트로피와 회전대를 확인한다. |

[0.55 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53160011760), [0.56 첫 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/53165301895), [착지선과 카메라 수정 후 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/53168265230) 순으로 검토했다. 마지막 두 촬영은 전 코스 확장 전 자료다. 전 코스 적용본은 [Unity 검사](https://github.com/kohjun/who-put-that-there-/actions/workflows/unity-windows.yml)의 커밋과 같은 실행 번호의 `gallery/실행번호` 브랜치에서 확인한다. [비교 자료 생성 순서](Tools/Capture/README.md#056-비눗방울-만-전후-비교)를 따르면 같은 버전의 원본 사진을 비교할 수 있다.

## 0.55.0 비눗방울 만과 태엽 로봇

[8쪽 비교 자료](Tools/Art/Direction/WPTT055Design.pdf)와 [32초 전후 영상](Tools/Art/Direction/WPTT055Review.mp4)을 함께 본다. [0.55 단독 영상](Tools/Art/Direction/WPTT055Run.mp4)은 1280×720 주행과 근접 동작 촬영이다. 두 영상은 자동 입력에 따라 움직이는 Unity PlayMode 원본을 편집한 무음 영상이다. 왼쪽은 [0.48 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53142986044), 오른쪽은 [0.55 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/53160011760)이다. 아래 링크는 새 버전의 Unity 촬영본이다.

| 장면 | 관찰한 점 |
| --- | --- |
| [출발](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/81_Drive.png)과 [전경](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/82_Course.png) | 지평선과 출발 갑판의 색이 분리되고 부표 사이로 포털이 보인다. 공기펌프는 발판 아래에 있다. 멀리 있는 흰 모서리와 길이 겹치는 구간의 가독성은 추가 검토가 필요하다. |
| [산호길](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/film/Reef_033.png)과 [복어 발판](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/film/Bell_016.png) | 수심이 짙어져 녹색 경사로의 곡선과 외곽 튜브가 보인다. 측면 카메라에서는 출발 부표와 복어가 겹쳐 보이는 순간이 있다. |
| [환호](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/film/Act_031.png)와 [충격](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/film/Brace_008.png) | 손목의 조립부와 고무 밑창이 추가됐다. 몸이 옆으로 기울어질 때 밑창이 먼저 드러난다. |
| [장치 상점](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/03_Shop.png)과 [시상식](https://github.com/kohjun/who-put-that-there-/blob/gallery/53160011760/17_Awards.png) | 상점의 기존 카드 폭과 윤곽선을 유지했다. 시상대의 승강축과 컵 손잡이가 보인다. 작은 카드에서 각 장치의 방향을 알아보는 데 걸리는 시간은 별도 플레이테스트로 확인한다. |

[촬영과 측정 범위](KNOWN_ISSUES.md#0550-확인-범위)와 [실행 방법](SETUP.md#055-비눗방울-만-열기)을 참고한다.

## 0.48.0 홈과 게임 화면

아래 사진은 [Unity 촬영 #90](https://github.com/kohjun/who-put-that-there-/actions/runs/53142986044)의 1280×720 원본이다. [오프라인 화면 모음 만들기](Tools/Capture/README.md#048-홈과-메뉴-모음)

| 화면 | 확인한 내용 |
| --- | --- |
| [홈](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/01_Menu.png), [방 만들기와 참가](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/79_Room.png) | 홈의 멀티플레이 버튼으로 들어가 닉네임과 색을 고른다. 사진은 로컬 탭이다. |
| [대기실](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/02_Lobby.png), [16인 대기실](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/08_LobbyFull.png) | 주자 아래와 참가자 목록에는 이름을 유지했다. 긴 영문과 한글 이름도 목록 안에 들어간다. |
| [로봇 꾸미기](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/74_Outfit.png), [설정](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/07_Settings.png), [도움말](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/75_Help.png), [종료 확인](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/10_Confirm.png) | 에디터의 해상도 변경과 종료는 비활성 상태로 표시된다. |
| [상점](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/03_Shop.png), [맵 만들기](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/04_Editor.png) | 상점은 카드에 윤곽선을 두고 편집 화면은 기존 버튼 형태를 유지했다. |
| [첫 출발](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/76_Entry.png), [4명 주행](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/05_Race.png), [16명 단체 점프](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/film/Pack_012.png) | [이전 화면](https://github.com/kohjun/who-put-that-there-/blob/gallery/53139395669/05_Race.png)과 비교하면 왼쪽 순위에 있던 점수와 색상 점, 캐릭터 위 닉네임이 사라졌다. 본인이 16등일 때도 이름이 한 번만 나온다. |
| [Tab 순위표](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/80_Board.png), [시상식](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/17_Awards.png), [최종 결과](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/06_Result.png), [16인 결과](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/09_ResultFull.png) | 순위는 `1st`부터 `16th`까지다. 시상대에는 순위와 이름만 두고 점수는 표에 표시한다. |

16명 장면에서 W와 V를 연속으로 쓴 닉네임은 글자 폭을 검사하는 시험 데이터다. [관전 장면](https://github.com/kohjun/who-put-that-there-/blob/gallery/53142986044/78_Finish.png)의 오른쪽은 직전 완주 알림이고, 아래쪽은 관전 대상이다.

## 0.47.0 주행 화면과 도움말

- 레이스에서 자주 변하는 순위와 인원은 화면 양쪽 위의 고정된 칸에 둔다. 내 순위 옆은 라운드 이전까지의 누적 점수다. 타격 보상은 발생할 때 짧게 알린다. 전체 점수와 재도전 횟수는 순위표를 펼쳐 확인한다.
- 중앙에는 꼭지가 있는 스톱워치를 둔다. 시곗바늘과 남은 호의 길이로 비율을 읽는다. 출발 카운트다운이 끝나면 맵 이름은 사라진다. 추격이 시작돼도 원래 제한 시간의 비율을 유지한다.
- 달리는 로봇은 게임 캐릭터의 쌍고리와 눈, 발을 단순화한 그림이다. 결승은 코스 바닥의 체크무늬를 깃발로 바꿨다. 상단 오른쪽의 두 숫자는 각각 따로 가운데 정렬한다. 두 자릿수가 되어도 아이콘은 움직이지 않는다.
- 도움말은 기존 메뉴 자리에 표시한다. 화면 아래의 키 안내와 반복 문구를 제거하고 응원은 주행로를 가리지 않도록 왼쪽에 붙였다. 단축키를 몰라도 편집 복귀, 배치 취소와 연습 레이스의 대기실 복귀를 메뉴에서 선택할 수 있다.
[0.46 출발 화면](https://github.com/kohjun/who-put-that-there-/blob/gallery/53133845611/film/Pack_012.png)과 [0.47 출발 화면](https://github.com/kohjun/who-put-that-there-/blob/gallery/53139395669/film/Pack_012.png)은 같은 주행 시점이다. [도움말](https://github.com/kohjun/who-put-that-there-/blob/gallery/53139395669/75_Help.png)과 [카운트다운](https://github.com/kohjun/who-put-that-there-/blob/gallery/53139395669/76_Entry.png)은 별도 촬영했다.

[시계 절반](https://github.com/kohjun/who-put-that-there-/blob/gallery/53139395669/77_Half.png)과 [4명 완주](https://github.com/kohjun/who-put-that-there-/blob/gallery/53139395669/78_Finish.png)에서 오른쪽 숫자는 16과 0에서 12와 4로 바뀐다. 아이콘 영역은 픽셀 단위로 같았다. [비교 화면 만드는 법과 검사 방법](Tools/Capture/README.md#047-주행-화면과-도움말)

## 0.46.0 단체 출발과 복층 주행

[8쪽 비교 PDF](Tools/Art/Direction/WPTT046Design.pdf)와 [원본 및 비교 화면 조립 방법](Tools/Capture/README.md#046-단체-점프와-실내-주행)

- **단체 출발** [이전 13번째 프레임](https://github.com/kohjun/who-put-that-there-/blob/gallery/53002478837/film/Pack_012.png)과 [이번 프레임](https://github.com/kohjun/who-put-that-there-/blob/gallery/53133845611/film/Pack_012.png)을 같은 시점에서 비교했다. 머리를 가로지르던 긴 이름이 사라졌고, 보이는 이름표는 10개에서 2개로 줄었다. 캐릭터를 가리는 면적은 줄었지만 화면 상단의 고정 응원 안내가 일부 헬멧을 덮고 있다. 구조 대상의 이름과 응원 안내를 동시에 읽기 쉬운지는 실제 대전에서 확인한다.
- **기상** `Brace_020`에서 화면에 보이는 장갑의 높이와 착지 후 몸의 기울기가 달라진다. 손이 바닥으로 향하고 중심을 옮기는 구간을 0.5배속으로 짚어 본다. 한 번의 범퍼 촬영으로 모든 방향의 손 접촉이나 경사면의 안정성을 검증할 수는 없다.
- **건물** 과자 가마, 변전소, 우편물 분류역에서 같은 시점으로 외관과 통로를 촬영했다. 세 길 모두 12m 구간을 통과했다. 지붕 위 주행과 외부 계단은 물리 테스트에서 따로 확인했다. 영상에 나오는 변전소는 촬영 예제의 높이 변경이 적용돼 있다.
- **화면 검사** [촬영 #87](https://github.com/kohjun/who-put-that-there-/actions/runs/53133845611)에서 한·영 84화면의 글자 2,020개에 경고가 없었다. 긴 윤곽선은 로비, 설정, 장치 상점에서만 검출됐다. 주요 장면 모음 18개와 전체 141개를 각각 320~1,440px 여섯 폭에서 열고 사진 크기, 비교 경계, 버튼과 문서 폭을 확인했다. 새 건물은 0.46만 보여 준다.

## 0.45.0 접지와 공방 거리

[8쪽 비교 PDF](Tools/Art/Direction/WPTT045Design.pdf)와 [원본 영상 및 사진 조립 방법](Tools/Capture/README.md#045-접지와-공방-거리-비교)

- [이전 환승역](https://github.com/kohjun/who-put-that-there-/blob/gallery/52934037761/film/Works11_000.png)과 [새 환승역](https://github.com/kohjun/who-put-that-there-/blob/gallery/53002478837/film/Works11_000.png)을 비교한다. 양쪽을 아치교로 잇고 중앙 기계 아래에 떠 있는 섬을 붙였다. 도감은 외곽 전체가 보이도록 카메라 거리를 바꾸므로 모형의 절대 크기를 비교할 수 없다.
- 범퍼 피격은 [회전](https://github.com/kohjun/who-put-that-there-/blob/gallery/53002478837/film/Brace_008.png), [착지](https://github.com/kohjun/who-put-that-there-/blob/gallery/53002478837/film/Brace_013.png), [복귀](https://github.com/kohjun/who-put-that-there-/blob/gallery/53002478837/film/Brace_020.png)로 살폈다. [태엽 시계탑의 측면](https://github.com/kohjun/who-put-that-there-/blob/gallery/53002478837/film/Boot_027.png)에서 경사와 발목을 확인했다. 지면이 손의 도달 범위를 벗어나면 억지로 팔을 늘리지 않는다.
- [단체 출발](https://github.com/kohjun/who-put-that-there-/blob/gallery/53002478837/film/Pack_012.png)에서는 일부 이름표와 다른 주자가 겹쳐 보인다. 본인과 근접 상호작용 대상의 이름표를 우선 표시하는 방식을 다음 실사용 검사에서 검토한다.
- 원본 255장으로 만든 비교 페이지의 132개 장면과 비교 슬라이더, 이전·이후 이미지 내려받기를 Chromium에서 검사했다. 가로 320, 390, 768, 891, 1,024, 1,440px에서 페이지 가로 넘침과 버튼 글자 잘림이 없었다. 게임 창 해상도와 별도 검사다.
- 로비와 설정, 장치 상점에서 긴 윤곽선 수가 이전과 같았다. 그 밖의 비교 대상에는 새 윤곽선이 검출되지 않았다. 한영 84개 화면의 자동 측정은 문구 2,025개와 경고 0건이다.

## 0.44.0 능력과 작업장

[8쪽 비교 PDF](Tools/Art/Direction/WPTT044Design.pdf)와 [원본 영상 및 사진 조립 방법](Tools/Capture/README.md#044-능력과-작업장-비교)을 함께 본다. Unity 6000.0.75f1 에디터에서 실제 지형과 캐릭터를 1280×720으로 촬영했다. 게임의 시험 주행과 로컬 세션에서 제어한 입력을 썼다. 카메라 위치와 시각을 정한 장면이며 친구의 인터넷 플레이 녹화와 구분한다.

- 비눗방울 만의 [이전 첫 점프 이후](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Bell_029.png)와 [공중 재도약](https://github.com/kohjun/who-put-that-there-/blob/gallery/52934037761/film/Bell_029.png)을 비교한다. 처음에는 같은 입력으로 뛰고 새 버전에서만 공중에 있을 때 Space를 다시 누른다.
- [피격](https://github.com/kohjun/who-put-that-there-/blob/gallery/52934037761/film/Bounce_004.png), [반동](https://github.com/kohjun/who-put-that-there-/blob/gallery/52934037761/film/Bounce_007.png), [착지](https://github.com/kohjun/who-put-that-there-/blob/gallery/52934037761/film/Bounce_016.png)에서 로봇 몸통과 손, 발을 비교한다. 지형과 장치의 충돌 판정은 유지했다.
- 첫 촬영에서 [하늘 환승역의 계단](https://github.com/kohjun/who-put-that-there-/blob/gallery/52930778840/film/Works11_000.png) 등이 일부 작업장을 가렸다. [작업장 근접 장면](https://github.com/kohjun/who-put-that-there-/blob/gallery/52934037761/film/Works11_000.png)에는 같은 장면의 본체와 가동부만 보이게 했다. [주행 화면](https://github.com/kohjun/who-put-that-there-/blob/gallery/52934037761/30_Drive.png)에는 주변의 교량과 계단, HUD가 모두 나온다.

[최종 촬영 #78](https://github.com/kohjun/who-put-that-there-/actions/runs/52934037761)의 [원본 모음](https://github.com/kohjun/who-put-that-there-/tree/gallery/52934037761)은 일반 화면 52장과 영상용 프레임 1,696장이다. [0.43 촬영](https://github.com/kohjun/who-put-that-there-/tree/gallery/52911354628)과 비교한 104쌍에 신규 화면 19장을 더해 PNG 원본 227장을 골랐다. 비교 영상의 범퍼 반응은 두 버전을 같은 속도로 재생한다. 요약 영상에서만 두 버전의 범퍼 구간을 절반 속도로 보여 준다.

오프라인 비교 화면은 Chromium에서 320~1,440px의 여섯 가지 폭으로 확인했다. 123개 장면을 모두 열고 분할선, 프리텐다드 적용, 버전별 저장 파일 이름과 이미지 크기를 확인했다. 윤곽선 검사에서 로비와 설정, 장치 상점의 기존 구분을 유지했다. 한영 화면 84개에서 측정한 문구 2,025개 중 배치 경고는 0건이다.

## 0.43.0 도료와 갈림길

[8쪽 비교 PDF](Tools/Art/Direction/WPTT043Design.pdf)와 [전후 사진과 영상 생성법](Tools/Capture/README.md#043-도료와-갈림길-비교)을 함께 확인한다. Unity 에디터에서 1280×720으로 촬영했다. 색 보정이나 그림 합성은 하지 않았다. 조명과 공중 모형은 촬영 시점에 따라 달라질 수 있다.

| 장면 | 0.42 | 0.43 |
|---|---|---|
| 바이저와 태엽 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Act_007.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Act_007.png) |
| 점프 전 자세 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Act_031.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Act_031.png) |
| 출발선의 네 명 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Start_006.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Start_006.png) |
| Sky Factory | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/05_Race.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/05_Race.png) |
| 비눗방울 만 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/22_Drive.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/22_Drive.png) |
| 태엽 대회전 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/29_Drive.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/29_Drive.png) |
| 결승선 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Finish_026.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Finish_026.png) |

- 머리 위쪽에는 흰 반사광이 생기고 바이저 중앙의 민트색 눈은 더 뚜렷하다. 화면 가장자리에 있는 원거리 로봇과 태엽의 금색도 유지된다.
- Sky Factory에서는 출발선에 선 네 명의 머리 너머로 좌우 점프대가 보인다. [한밤의 작업장](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/43_Course.png)의 왼쪽 고가도로와 [태엽 대회전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/49_Course.png)의 왼쪽 우회로는 기본 경로와 떨어져 있다.
- [응원 점프](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Bell_022.png)에서 원의 색이 바뀌고 색종이가 날린다. 한글 화면 하단에서 강화 안내와 조작키가 두 줄로 나뉘어 겹치지 않는 것을 확인했다. 측정 집계 범위는 [검증 기록](KNOWN_ISSUES.md)을 따른다.

새 장면은 [꾸미기](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/74_Outfit.png), [복어의 응원](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Bell_016.png), [산호길](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Reef_033.png), [태엽길](https://github.com/kohjun/who-put-that-there-/blob/gallery/52911354628/film/Dial_033.png)에서 각각 볼 수 있다.

## 0.42.0 친구와 결승선

[8쪽 비교 PDF](Tools/Art/Direction/WPTT042Design.pdf)에는 출발부터 결승까지 바뀐 장면과 코스별 모형 13종을 실었다. Unity PlayMode에서 0.41과 0.42에 같은 촬영 순서를 적용했다. 표에서 각 버전의 1280×720 PNG 원본을 열 수 있다.

| 장면 | 0.41 | 0.42 | 확인한 차이 |
|---|---|---|---|
| 손 흔들기 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/film/Act_007.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Act_007.png) | 한쪽 눈이 둥글게 접히고 손은 얼굴 옆에서 바깥으로 움직인다. |
| 환호 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/film/Act_031.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Act_031.png) | 양쪽 눈이 활처럼 휘고 한 발을 들면서 머리와 몸이 기운다. |
| 승리 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/film/Act_080.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Act_080.png) | 별 모양 눈을 크게 뜨고 두 팔을 올린다. |
| 출발 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/film/Start_006.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Start_006.png) | 출발대 앞에서 참가자의 얼굴이 보인다. 숫자를 위로 옮겨 주자와 분리했다. |
| 결승 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/film/Finish_026.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Finish_026.png) | 관전으로 바로 넘어가던 화면에서 내 로봇의 결승선 진입을 옆에서 다시 본다. |
| 범퍼 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/film/Bounce_007.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Bounce_007.png) | 로봇이 뒤집힐 때 완충재 옆으로 스프링과 조각이 튄다. |
| 비눗방울 만 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/22_Drive.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/22_Drive.png) | 왼쪽 공중의 비행선 자리에 복어가 나타난다. 오른쪽의 큰 문어는 남아 있다. |
| 태엽 대회전 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52896092489/29_Drive.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/29_Drive.png) | 왼쪽의 큰 시계 맞은편에 작은 회전목마가 보인다. |

[뻐꾸기 집](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Parade02_000.png), [복어](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Parade03_000.png), [회전목마](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Parade10_000.png), [철거 박쥐](https://github.com/kohjun/who-put-that-there-/blob/gallery/52900205398/film/Parade12_000.png)는 같은 맵에서 촬영 카메라로 가까이 다가간 모습이다. 주행 시점에서는 멀리 배치한 작은 모형으로 보인다. 시계탑과 회전목마처럼 기존 상징물이 큰 코스에서는 움직이는 부품이 실제로 눈에 들어오는지 확인이 필요하다.

표정은 실험실 로봇에 게임의 동작을 재생해 고정 시점에서 확인했다. 출발과 결승은 로컬 TCP 방의 주행 카메라다. 촬영 시에만 앞 구간을 생략하고 결승 광장에서 실제 이동 입력과 호스트 판정으로 1위를 확인했다. 화면의 클릭 안내는 에디터가 입력 포커스를 받지 않은 상태에서 표시된다. [촬영 절차와 비교 도구](Tools/Capture/README.md#042-출발과-완주-비교)

오프라인 비교 페이지에서 75쌍과 신규 근접 사진 13장을 모두 열고 분할선과 원본 다운로드 이름을 확인했다. 320, 390, 768, 891, 1024, 1440px 너비에서 가로 넘침이 없었다. 게임 화면의 긴 남색 윤곽선은 대기실 두 장, 장치 상점 세 장과 설정 한 장에서만 감지됐다.

## 0.41.0 범퍼와 고가 경로

[6쪽 비교 PDF](Tools/Art/Direction/WPTT041Design.pdf)에서 같은 장면을 나란히 볼 수 있다. Unity PlayMode에서 두 버전에 같은 입력과 촬영 시각을 적용했다. 충돌은 고정 카메라, 질주와 점프는 실제 추적 카메라로 촬영했다.

| 장면 | 0.40 | 0.41 | 확인한 차이 |
|---|---|---|---|
| 접촉 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52774426047/film/Bounce_004.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Bounce_004.png) | 과녁을 밀 때 파란 완충재가 짧아진다. |
| 반동 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52774426047/film/Bounce_007.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Bounce_007.png) | 기울어진 채 밀려나던 몸통이 거꾸로 돌고 팔다리가 뒤따른다. |
| 착지 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52774426047/film/Bounce_016.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Bounce_016.png) | 발이 다시 지면에 닿으며 몸을 일으킨다. |
| 질주와 점프 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52774426047/film/Chase_016.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Chase_016.png) | 마우스 방향을 유지한 채 카메라 양옆으로 더 넓은 구간이 보인다. |
| 태엽 대회전 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52774426047/film/Machine0_015.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Machine0_015.png) | 왼쪽 나선 위로 고가 열차가 보인다. |
| 하늘 환승역 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52774426047/film/Machine1_015.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Machine1_015.png) | 높은 곳에 회전교 두 대가 추가됐다. |
| 와르르 빌딩숲 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52774426047/film/Machine2_015.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Machine2_015.png) | 건물 옆 옥상 길이 본선과 이어진다. |

새 경로는 [태엽 대회전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/67_Transit.png)의 [열차](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Ride0_013.png), [하늘 환승역](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/68_Transit.png)의 [회전교](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Ride1_013.png), [와르르 빌딩숲](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/69_Transit.png)의 [옥상 발판](https://github.com/kohjun/who-put-that-there-/blob/gallery/52775551110/film/Ride2_013.png) 순으로 확인할 수 있다. 각 지지면에서 출발해 96틱 동안 추가 입력을 주지 않았다. 직접 조작한 전체 코스 완주와 인터넷 플레이는 따로 확인해야 한다. 일부 장면의 ‘게임 화면을 클릭하세요’ 문구는 자동 촬영 중 Game 탭에 포커스가 없을 때 나타난다.

[동영상과 사진 모음 생성 방법](Tools/Capture/README.md#041-위치와-시간을-맞춘-비교)에 따라 57쌍과 신규 6장을 확인했다. 비교 화면은 320, 390, 891, 1024, 1440px 너비에서 가로 넘침 없이 열렸다. 게임의 한영 화면 70개 상태에서 문구 1,873개의 배치 경고는 0건이었다. 윤곽선은 로비와 설정, 장치 상점에만 남아 있다.

## 0.40.0 주행 화면

[6쪽 주행 비교 PDF](Tools/Art/Direction/WPTT040Design.pdf)에서 발판, 범퍼 피격과 회복, 장치 재질, 야간 조명과 UI를 먼저 볼 수 있다.

[0.39 촬영본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52713942335)과 [0.40 촬영본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52766437432)을 비교한다. 각 링크는 Unity Game 뷰에서 얻은 원본이다. [화면 비교 도구](Tools/Capture/README.md#040-연쇄-타격과-주행-비교)로 48쌍을 겹쳐 볼 수 있다.

| 장면 | 0.39 | 0.40 | 확인할 부분 |
|---|---|---|---|
| 시작 화면 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/01_Menu.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/01_Menu.png) | 선택한 로봇과 노란색 멀티플레이 버튼, 화면 아래의 공장과 구름 |
| 레이스 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/05_Race.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/05_Race.png) | 시계와 내 순위, 출발선 주자 사이의 여백 |
| 범퍼 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/19_Combo.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/19_Combo.png) | 빨간 과녁과 파란색 완충재, 몸을 접는 순간 |
| 태엽 시계탑 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/61_Route.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/61_Route.png) | 나선의 안쪽과 바깥쪽, 윗면의 길 방향 |
| 비눗방울 만 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/62_Route.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/62_Route.png) | 밝은 물과 원형 섬의 테두리 |
| 한밤의 작업장 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/63_Route.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/63_Route.png) | 어두운 건물 앞의 굽은 도로와 달릴 수 있는 면 |
| 대기실 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/08_LobbyFull.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/08_LobbyFull.png) | 긴 이름과 16좌석, 준비 버튼 |
| 상점 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/03_Shop.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/03_Shop.png) | 장치 비용, 분류, 카드와 윤곽선 |
| 결과 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/06_Result.png) | [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/06_Result.png) | 시상식 직후 순위표와 다시하기 버튼 |

[가속](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/film/Bounce_000.png), [범퍼 피격](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/film/Bounce_004.png), [공중 반동](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/film/Bounce_008.png), [착지](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/film/Bounce_016.png), [회복](https://github.com/kohjun/who-put-that-there-/blob/gallery/52766437432/film/Bounce_026.png)을 차례로 본다. 첫 충돌 직후부터 카메라가 주자를 따라 회전한다. 두 번째 장치까지는 실험실의 힘과 마찰이 주자를 이동시킨다.

- [Unity #61](https://github.com/kohjun/who-put-that-there-/actions/runs/52766437432)에서 67가지 상태의 한영 문구 1,853개를 검사했다. 영역 초과와 겹침 경고가 없었다. 촬영본의 ‘게임 화면을 클릭하세요’는 에디터의 포커스 안내다.
- `CheckOutlines.py`로 비교한 48쌍 중 대기실 두 장, 설정 한 장, 장치 상점 세 장에서만 긴 남색 윤곽선을 확인했다. 장치의 물리적인 가장자리나 바닥의 경고 표시는 별도다.
- 비교 페이지를 Chromium에 불러와 48쌍의 전환, 경계 조정, 저장 대상과 320, 390, 1024, 1440px 화면 너비에서 가로 넘침 여부를 확인했다. 생성한 영상 5개를 모두 디코딩하고 원본 ZIP의 무결성을 검사했다.
- [주행 화면 기준](ART_DIRECTION.md#040-주행-화면의-우선순위)과 [공개 자료 및 이용 조건](ASSET_RESEARCH.md#0400-코스를-달릴-때-보이는-것)을 유지한다. 수치 측정과 별도로 긴 닉네임, 시작 지점의 주자 겹침과 중앙 시야를 실기에서 확인한다.

## 0.39.0 로봇과 시점

[구름 위 장난감 공장](ART_DIRECTION.md#039-구름-위-장난감-공장)에서 먼저 읽혀야 할 대상은 내 로봇, 다음 착지점, 위험한 부품이다. [화면 가이드](Tools/Art/Direction/WPTT039Design.pdf) 2쪽에서 이전 외장과 새 외장을 비교한다. 두 버전에서 Unity 메인 메뉴의 같은 영역을 잘라 나란히 놓았다.

| 확인할 장면 | 0.38 | 0.39 | 관찰할 부분 |
|---|---|---|---|
| 메인 | [이전 로봇](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/01_Menu.png) | [기본 로봇](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/01_Menu.png) | 안전모의 띠와 챙, 볼과 가슴 장식을 덜고 눈과 몸 색을 크게 남겼다. |
| 대기실 | [이전 조합](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/02_Lobby.png) | [네 가지 조합](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/02_Lobby.png) | 날개, 별, 리본과 작업복은 고른 주자에게만 붙는다. |
| 비눗방울 만 | [이전 뒷모습](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/22_Drive.png) | [새 뒷모습](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/22_Drive.png) | 뒤통수에서 주자 색을 확인하고 노란 쌍고리의 움직임을 읽는다. |

[출발선](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/film/Look_003.png)에서 [오른쪽](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/film/Look_020.png)과 [왼쪽](https://github.com/kohjun/who-put-that-there-/blob/gallery/52713942335/film/Look_046.png)을 둘러보는 90프레임은 [주행 카메라](Tools/Capture/README.md#039-실제-주행-카메라)로 촬영한다. 로봇이 정지한 상태에서 에디터가 마우스 이동량을 입력한다. 지형을 보여 주는 `Run` 영상은 별도 연출 카메라를 사용한다.

[0.39 촬영 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52713942335)은 `cc067fd`의 화면 48장과 영상용 PNG 466장이다. 한·영 67개 화면 상태에서 문구 1,853건을 실측해 영역 초과와 겹침 경고가 0건이었다. 1280×720 원본 48장에 `CheckOutlines.py`를 적용해 긴 남색 선이 대기실 두 장, 설정 한 장, 장치 상점 세 장에서만 검출됨을 확인했다. 이 실행의 구형 에셋 교체 오류와 이후 수정을 [검증 기록](KNOWN_ISSUES.md#0390-로봇과-시점)에 남겼다. 이후 코드 변경은 기존 에셋을 갱신하는 에디터 도구에만 적용했다.

## 0.38.0 지형 편집과 UI 윤곽선

버튼 설정과 별도로 창, HUD, 입력란과 아이콘이 진한 선을 그렸다. 0.38에서는 대기실, 설정, 장치 상점만 윤곽선을 요청한다. 다른 화면에서는 누름과 포커스를 면의 색과 밝기로 나타낸다. 로봇 실루엣과 맵 선택 범위는 유지한다.

| 화면 | 변경 전 | 변경 후 |
|---|---|---|
| 메인 메뉴 | [창과 미리보기](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/01_Menu.png) | [테두리 없는 패널과 아이콘](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/01_Menu.png) |
| 주행 HUD | [점수와 타이머](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/05_Race.png) | [단색 점수판과 타이머](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/05_Race.png) |
| 최종 순위 | [결과 창](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/06_Result.png) | [결과 창](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/06_Result.png) |

[0.38 원본 48장](https://github.com/kohjun/who-put-that-there-/tree/gallery/52707958948)에서 `CheckOutlines.py`가 [대기실](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/02_Lobby.png) 2장, [설정](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/07_Settings.png) 1장, [장치 상점](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/03_Shop.png) 3장에서만 긴 남색 테두리를 검출했다. 1280×720에서 한영 67개 상태, 문구 1,853개의 영역 초과와 겹침 경고는 0건이다. 다른 해상도와 글자 입력 중의 조합은 별도 점검이 필요하다.

| 코스 | 0.37 기본형 | 0.38 촬영용 사본 | 조절 화면 |
|---|---|---|---|
| 태엽 시계탑 | [반지름 5m, 상승 6m](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/61_Route.png) | [반지름 7m, 상승 8m](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/61_Route.png) | [나선 경사로](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/64_Panel.png) |
| 비눗방울 만 | [지름 8m](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/62_Route.png) | [가로 12m와 10m 교차 배치](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/62_Route.png) | [원형 섬](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/65_Panel.png) |
| 한밤의 작업장 | [곡률 6, 평지](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/63_Route.png) | [곡률 −7, 상승 3m](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/63_Route.png) | [곡선 도로](https://github.com/kohjun/who-put-that-there-/blob/gallery/52707958948/66_Panel.png) |

[비교 도구](Tools/Capture/README.md#038-지형-편집과-주행-비교)로 같은 지점을 비교한다. 영상은 F5 주행 중 30Hz 입력을 보내고 촬영용 카메라로 15fps를 기록했다. 배치 시연은 각 조각의 설정이 보이는 정지 화면이다. 실제 마우스 조작이나 인터넷 대전 녹화는 포함하지 않는다.

## 0.37.0 주행 비교

1280×720에서 같은 구성으로 두 버전을 측정했다. 한영 61개 상태에서 문구가 1,479개에서 1,503개로 늘었고 두 버전 모두 영역 경고가 없었다. 특별상 표시가 추가된 4인과 16인 연출도 포함한다. 다른 화면 비율의 실제 게임 UI는 이 측정 범위 밖이다.

비교 페이지와 원본 ZIP에서 PNG 90장을 꺼내 촬영 파일과 바이트 단위로 대조했다. 비교 페이지는 Chromium에서 375×812, 768×1024, 1280×720, 1920×1080으로 45개 화면 선택, 가로 넘침과 버튼 폭을 확인했다. 드래그와 키보드 이동, 원본 저장, 주소로 다시 열기도 확인했다.

두 주행 영상은 태엽 시계탑, 비눗방울 만, 한밤의 작업장 순서로 9.07초와 15.60초다. 카메라는 시험 주행을 따라 움직인다. 에디터의 마우스 잠금이 풀려서 HUD에 주행 재개 안내가 보이지만 입력은 30Hz로 주입했다. 주행은 무음이며 시상식의 변경 후 영상에는 게임의 전용 효과음 다섯 가지를 별도 합성했다.

[0.36 촬영 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52703288200)과 [0.37 촬영 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52704545450)을 [비교 도구](Tools/Capture/README.md#037-주행-전후-비교)로 확인한다. 같은 지점에서 본 사진과 입력을 보낸 시험 주행 영상은 촬영 방식이 다르다. 영상은 변경된 경로 길이에 맞춰 촬영을 마쳤다.

| 장면 | 변경 전 | 변경 후 |
|---|---|---|
| 태엽 시계탑 | [직선 계단](https://github.com/kohjun/who-put-that-there-/blob/gallery/52703288200/61_Route.png) | [나선 경사로](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/61_Route.png) |
| 비눗방울 만 | [사각 발판](https://github.com/kohjun/who-put-that-there-/blob/gallery/52703288200/62_Route.png) | [원형 섬](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/62_Route.png) |
| 한밤의 작업장 | [직선 도로](https://github.com/kohjun/who-put-that-there-/blob/gallery/52703288200/63_Route.png) | [곡선 도로](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/63_Route.png) |
| 장치 상점 | [기존 카드](https://github.com/kohjun/who-put-that-there-/blob/gallery/52703288200/03_Shop.png) | [카드와 버튼](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/03_Shop.png) |
| 수상 장면 | [트로피](https://github.com/kohjun/who-put-that-there-/blob/gallery/52703288200/17_Awards.png) | [특별상](https://github.com/kohjun/who-put-that-there-/blob/gallery/52704545450/17_Awards.png) |

## 0.36.0 코스와 시상식

[0.35 원본 36장](https://github.com/kohjun/who-put-that-there-/tree/gallery/52694101471)과 [0.36 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52700734807)을 [비교 도구](Tools/Capture/README.md#036-시상식과-연쇄-타격)로 겹쳐 볼 수 있다. 같은 위치에서 찍은 Unity 화면이다. Sky Factory는 로컬 TCP 레이스이고 다른 코스는 맵 편집기의 F5 시험 주행이다. 움직이는 지형의 위상과 로봇 동작은 조금씩 다를 수 있다.

| 코스 | 기준물 | 주행 시점 | 지형 측면 |
|---|---|---|---|
| Sky Factory | 공장장 로봇 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/05_Race.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/05_Race.png) | 주행 화면 참조 |
| 사탕 조립소 | 딸기 쇼트케이크 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/20_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/20_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/40_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/40_Course.png) |
| 태엽 시계탑 | 쌍종 자명종 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/21_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/21_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/41_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/41_Course.png) |
| 비눗방울 만 | 잠수 문어 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/22_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/22_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/42_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/42_Course.png) |
| 한밤의 작업장 | 전광 부엉이 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/23_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/23_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/43_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/43_Course.png) |
| 구름 특급 | 우편 복엽기 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/24_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/24_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/44_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/44_Course.png) |
| 고철 산맥 | 말굽자석 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/25_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/25_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/45_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/45_Course.png) |
| 천공 도약탑 | 날개 달린 모래시계 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/26_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/26_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/46_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/46_Course.png) |
| 용광로 급강하 | 화산 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/27_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/27_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/47_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/47_Course.png) |
| 사탕 교차전 | 팝콘 컵 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/28_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/28_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/48_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/48_Course.png) |
| 태엽 대회전 | 관람차 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/29_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/29_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/49_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/49_Course.png) |
| 하늘 환승역 | 증기 기관차 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/30_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/30_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/50_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/50_Course.png) |
| 와르르 빌딩숲 | 철거용 쇠공 | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/31_Drive.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/31_Drive.png) | [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/51_Course.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/51_Course.png) |

- 초기 촬영에서 시험 주행의 왼쪽 정보창이 하늘 환승역의 기관차와 천공 도약탑의 모래시계를 일부 가렸다. 주행 안내와 복귀 정보를 하단으로 옮겼다. 사탕 조립소의 케이크는 왼쪽 다리 아래로 보이게 옮겼다. 높은 선로와 복엽기 날개가 일부 겹치는 구름 특급 등은 주행 중 각도에 따라 보이는 범위가 달라진다.
- 장치 상점의 [이전](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/03_Shop.png) [현재](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/03_Shop.png) 화면에서 카드 한 장에 모형, 짧은 작동 설명, 설치 조건, 가격이 보이는지 확인한다. [2쪽](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/11_Shop.png)과 [3쪽](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/12_Shop.png)도 각각 다른 장치를 사용한다.
- [시상대 등장](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/16_Lift.png), [트로피 수여](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/17_Awards.png), [최종 순위](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/06_Result.png) 순서로 열린다. [16인 시상식](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/18_AwardsFull.png)과 [16인 순위표](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/09_ResultFull.png)에서 상위 세 자리와 전체 명단을 확인한다.
- [연쇄 타격](https://github.com/kohjun/who-put-that-there-/blob/gallery/52700734807/19_Combo.png)은 시험 주행에서 가속 발판과 범퍼를 이어서 밟은 장면이다. 로봇이 파편 사이로 보이도록 촬영 카메라만 옆으로 옮겼다.

## 0.35.0 조작 상태와 윤곽선

플레이어가 누를 수 있는 카드와 버튼은 짙은 바깥선, 밝은 윗면과 짧은 색상 띠로 두께를 표현한다. 토글을 누르거나 키보드로 고를 때 초점과 선택이 구분되어야 한다. 긴 명단과 순위표는 누를 수 있는 행 전체가 반응하고 선택한 행에서만 선을 강조한다. 창과 HUD는 같은 남색 테두리를 쓴다. 실제 3D 세계 안의 지형과 캐릭터에는 이 UI 테두리를 적용하지 않는다.

- [SuperTuxKart의 버튼 표시](https://github.com/supertuxkart/stk-code/blob/edc2278e2a02d5de7706a350239f95182783fce0/src/guiengine/skin.cpp#L1075-L1166)가 활성 여부와 포커스에 따라 다른 외형을 고르는 방식을 확인했다. 여기서는 커서를 올리면 면 색이 바뀌고 패드·키보드 포커스에는 고대비 바깥선을 그린다.
- [Mindustry의 버튼 스타일](https://github.com/Anuken/Mindustry/blob/40da0047a1b78bd11d384ca5ea82e5722b84e0b5/core/src/mindustry/ui/Styles.java#L118-L175)처럼 목록 행과 버튼, 선택 도구의 역할을 분리했다. 눌림과 복귀에는 태엽 장난감의 느낌을 살렸다. 놓은 뒤 0.24초 안에 내부 면의 탄성이 멈추며 클릭 사각형과 글자는 움직이지 않는다.
- 네 가지 모드에 로봇 한 쌍, 초시계, 스프링, 깃발 달린 발판을 그렸다. 장치 카드에는 종류와 코인 가격을 가까이 배치했다. 시상식에서는 트로피와 선택 행, 1위의 도약을 연결하고 색종이는 무대 양쪽에만 2.4초 이내로 표시한다. 직접 제작한 그림과 기존 프로젝트 자산을 쓴다.

### 같은 위치에서 비교하기

[변경 전 34장](https://github.com/kohjun/who-put-that-there-/tree/gallery/52691557928)과 [변경 후 36장](https://github.com/kohjun/who-put-that-there-/tree/gallery/52694101471)을 Unity 에디터의 PlayMode에서 1280×720으로 기록했다. 주행 사진은 같은 출발 위치에서 찍었다. 옆면을 보려면 [기록 방법](Tools/Capture/README.md#035-코스와-표정-비교)의 `40_Course`부터 `51_Course`까지 순서대로 확인한다. 열차와 구름, 캐릭터의 자세 등은 시간에 따라 조금 달라진다.

| 화면 | 변경 전 | 변경 후 |
| --- | --- | --- |
| Sky Factory | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/05_Race.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/05_Race.png) |
| 사탕 조립소 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/20_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/20_Drive.png) |
| 태엽 시계탑 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/21_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/21_Drive.png) |
| 비눗방울 만 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/22_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/22_Drive.png) |
| 한밤의 작업장 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/23_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/23_Drive.png) |
| 구름 특급 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/24_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/24_Drive.png) |
| 고철 산맥 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/25_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/25_Drive.png) |
| 천공 도약탑 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/26_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/26_Drive.png) |
| 용광로 급강하 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/27_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/27_Drive.png) |
| 사탕 교차전 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/28_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/28_Drive.png) |
| 태엽 대회전 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/29_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/29_Drive.png) |
| 하늘 환승역 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/30_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/30_Drive.png) |
| 와르르 빌딩숲 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/31_Drive.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/31_Drive.png) |
| 메인 메뉴 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/01_Menu.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/01_Menu.png) |
| 대기실 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/02_Lobby.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/02_Lobby.png) |
| 장치 상점 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/03_Shop.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/03_Shop.png) |
| 맵 에디터 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/04_Editor.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/04_Editor.png) |
| 최종 결과 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/06_Result.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/06_Result.png) |
| 설정 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/07_Settings.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/07_Settings.png) |
| 16인 대기실 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/08_LobbyFull.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/08_LobbyFull.png) |
| 16인 결과 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/09_ResultFull.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/09_ResultFull.png) |
| 종료 확인 | [0.34](https://github.com/kohjun/who-put-that-there-/blob/gallery/52691557928/10_Confirm.png) | [0.35](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/10_Confirm.png) |

[손 흔들기와 윙크](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/14_Wave.png)　[환호](https://github.com/kohjun/who-put-that-there-/blob/gallery/52694101471/15_Cheer.png)

## 0.34.0 게임 UI

[구름 위 공장의 팔레트](ART_DIRECTION.md#0340-구름-위의-공장)를 사용한다. 화면의 중심은 태엽 로봇이다. 게임을 시작하기 전에는 큰 로봇 한 대를, 대기실에서는 같이 달릴 로봇들을, 정산 때는 가장 높은 점수를 받은 세 명을 보여 준다. 레이스와 맵 편집에서는 시야를 비워 실제 코스와 주자가 중심에 남도록 했다.

| 화면 | 기준 |
| --- | --- |
| 메인 메뉴 | 실제 로봇과 첫 인사를 왼쪽에 배치한다. 오른쪽의 첫 동작은 멀티플레이다. 모드 설명까지 한 행으로 누른다. 설정·종료 확인이 열리면 기존 화면은 그리지 않는다. |
| 대기실 | 8명까지는 이름을 넓게, 9명부터는 두 열로 배치한다. 다섯 명부터는 이름 행으로 무대에 보여 줄 조를 선택한다. |
| 장치 상점 | 3열 3행에 장치 그림, 이름, 설치 비용과 설치할 곳을 고정한다. 커서를 올리면 지갑에 설치 후 잔액 또는 부족분을 보여 준다. 비용은 호스트가 승인할 때만 차감된다. |
| 맵 에디터 | 지형과 장치 도구에 그림과 이름을 표시한다. 맵 이름은 저장과 목록에서 확인한다. 금색은 시험 주행에 쓴다. |
| 레이스 | 왼쪽은 서수와 닉네임, 가운데 위는 시계, 오른쪽은 주행과 완주 인원이다. 머리 위에 이름표를 두지 않는다. 구조와 방해 대상은 상호작용 카드에서 확인한다. |
| 결과 | 16명까지 시상대와 점수표를 함께 표시한다. 순위 행을 누르면 아래 한 줄에서 완주·타격 등 점수 근거를 확인한다. 분석 화면이 정산표를 교체한다. |

### Unity에서 촬영한 화면

[밝은 배색 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52689265055)과 [앞서 시험한 남색 원본](https://github.com/kohjun/who-put-that-there-/tree/gallery/52687799350)은 같은 0.34.0 배치와 프리텐다드 Bold를 쓴다. 촬영을 다시 하면서 씬 초기화를 바로잡아 조명도 달라졌다. 두 실행의 포트, 남은 시간과 로봇 자세는 서로 다를 수 있다.

| 화면 | 확인한 내용 |
| --- | --- |
| [메인 메뉴](https://github.com/kohjun/who-put-that-there-/blob/gallery/52689265055/01_Menu.png) | 제목과 태엽 위 여백, 모드 네 줄, 하단 세 버튼 |
| [대기실](https://github.com/kohjun/who-put-that-there-/blob/gallery/52689265055/02_Lobby.png) | 로봇과 표시 이름, 두 줄의 방 설정, 인원수와 준비 상태 |
| [장치 상점](https://github.com/kohjun/who-put-that-there-/blob/gallery/52689265055/03_Shop.png) | 두 줄 설명, 비용과 설치 위치, 잔액과 종료 시간 |
| [맵 만들기](https://github.com/kohjun/who-put-that-there-/blob/gallery/52689265055/04_Editor.png) | 사탕 조립소의 복숭아색 하늘 위에 놓인 도구·층·조작 안내 |
| [레이스](https://github.com/kohjun/who-put-that-there-/blob/gallery/52689265055/05_Race.png) | 순위 행의 가독성, 시계 아래의 재개 안내, 바닥의 진행 방향 |
| [결과](https://github.com/kohjun/who-put-that-there-/blob/gallery/52689265055/06_Result.png) | 상위 세 명의 무대, 선택 행과 점수 내역, 재경기 버튼 |

설정과 종료 확인, 긴 이름이 들어간 16명 대기실과 16명 결과도 같은 폴더에서 볼 수 있다. [측정 결과와 수동 확인 범위](KNOWN_ISSUES.md#0340-개발본--밝은-ui와-촬영)는 별도로 기록했다.

### 공개 게임의 구현에서 참고한 방식

- [Mindustry 배치 도구](https://github.com/Anuken/Mindustry/blob/40da0047a1b78bd11d384ca5ea82e5722b84e0b5/core/src/mindustry/ui/fragments/PlacementFragment.java#L360-L421)에서 가리킨 건물에 필요한 수량과 보유량을 비교하는 방식을 살폈다. 장치 비용과 별개로 구매 후 달라지는 개인 잔액을 보여 준다.
- [shapez 도구 모음](https://github.com/tobspr-games/shapez.io/blob/8a79de5255fb6756f3a1d26579b1e9bc36e0c811/src/css/ingame_hud/buildings_toolbar.scss#L85-L165)과 [대화창](https://github.com/tobspr-games/shapez.io/blob/8a79de5255fb6756f3a1d26579b1e9bc36e0c811/src/css/ingame_hud/dialogs.scss#L199-L275)의 선택·단축키·행동 영역을 검토했다. 도구를 바꿀 때 사용 가능한 조작과 현재 선택 상태가 가까이 붙어 있게 했다.
- [SuperTuxKart 순위 표시](https://github.com/supertuxkart/stk-code/blob/edc2278e2a02d5de7706a350239f95182783fce0/src/states_screens/race_gui.cpp#L1011-L1050)와 [결과 행 간격](https://github.com/supertuxkart/stk-code/blob/edc2278e2a02d5de7706a350239f95182783fce0/src/states_screens/race_result_gui.cpp#L1022-L1065)을 확인했다. 주행 중 필요한 정보와 전체 순위표를 분리했다. 16명일 때는 상세 정보를 선택한 주자에게 집중한다.

[공개 디자인 자료 10종](#참고한-공개-자료)의 기준을 다시 적용했다. Impeccable과 UI UX Pro Max로 대비·포커스·표시 영역을 검토하고 Emil Kowalski와 AffectUI의 고정 영역 원칙으로 가격과 연결 대기 중 자리를 확보했다. no-slop-ui, design-anti-slop, Hallmark로 설명·장식·작은 클릭 영역을 줄였다. Taste, frontend-design, no-slop-design의 시각적 우선순위는 게임 속 태엽, 실제 모델과 무대, 행동 색에 적용했다. 웹 컴포넌트나 타사 게임의 코드, 글꼴, 로고와 이미지는 가져오지 않았다.

### 글자와 배치 검사

- `UiLabel`은 화면에 사용하는 프리텐다드의 `GUIStyle.CalcSize`로 가로·세로를 함께 확인한다. 문구가 들어가면 원래 크기를 유지한다. 긴 문구는 픽셀 반올림을 고려해 다시 재며 다음 행에 영향을 주지 않도록 원래 스타일로 복원한다.
- `UiLabelTests`, `BuildLayoutTests`, `RoomLayoutTests`, `MatchBoardTests`, `OutfitPlayTests`에서 최대 폭 이름, 두 줄 설명, 카메라 프레임, 1~16인 결과표와 버튼 충돌을 검사한다. 대표 해상도는 1280×720, 1920×1080, 1024×768, 2560×1080이다. 배치 계산과 실제 렌더링 검사는 구분한다.
- [게임 UI 촬영](Tools/Capture/README.md#게임-ui-촬영)은 카메라에 자막을 얹는 기존 영상과 별도로 실행한다. 표시 영역과 문자 크기를 수치로 대조하고 3D 오브젝트, 배경 대비와 촬영 순간의 이름표 위치를 원본에서 확인한다.

## 0.33.0 당시 화면 검토

[태엽 로봇과 공장](ART_DIRECTION.md)의 동작과 표식을 가리지 않는다. 메뉴에서는 다음에 할 일, 대기실에서는 누가 준비했는지, 레이스에서는 누구에게 어떤 행동을 할 수 있는지가 먼저 읽혀야 한다.

| 화면 | 이전에 불편했던 점 | 변경 후 확인할 일 |
| --- | --- | --- |
| 타이틀·설정 | 버튼 아래에 같은 의미의 안내가 반복됐다. | 네 모드에 한 줄씩 설명한다. 켜짐·꺼짐은 글자와 스위치 위치로 확인한다. |
| 멀티플레이 | 로컬과 인터넷 탭에서 닉네임 폭이 달랐다. | 탭을 바꿔도 입력칸이 움직이지 않는다. 연결 중 취소와 혼자 연습을 사용할 수 있다. |
| 대기실 | 맵 이름과 변경 버튼이 떨어져 있었다. | 방장은 코스와 대전 설정의 행 전체를 누른다. 다섯 명부터 명단에서 무대에 올릴 네 명을 찾는다. |
| 코스·저장 | 코스 이름만으로는 어떤 함정이 있는지 알기 어려웠다. | 공식 코스 열두 개에 전용 함정을 표시한다. 빈 슬롯은 불러오기를 막고 저장에는 열어 둔다. |
| 설치·꾸미기 | 커서를 올리면 카드, 가격, 글자가 움직였다. | 색과 초점만 바뀐다. 구매 전과 후의 설치 코인을 비교한다. |
| 변경 확인 | 취소 시 어느 화면으로 돌아갈지 모호했다. | 한 번에 한 화면만 그린다. 덮어쓰기를 취소하면 방금 입력한 이름과 페이지가 남는다. |
| 레이스 | 키마다 배경색을 넣으면 이름·행동과 시선이 분산된다. | 단축키와 동사를 같은 열에 유지한다. 한 번 밀린 방울에는 구조만 안내한다. |

## 0.33.0에서 적용했던 기준

- 기준 해상도 1280×720에서 메뉴와 대기실, 결과·분석표, 저장 창의 바깥 폭은 1056, 둥근 모서리 반경은 22다. 주행 HUD는 가운데 시야를 확보한다. 일반 문구는 16, 조작 행은 18, 주요 동작은 20, 제목은 32를 중심으로 쓴다. 긴 설명은 먼저 줄이거나 줄을 바꾼다. 사용자 이름과 개별 안내는 남은 너비에 맞게 조정한다.
- 타이틀은 현재 언어의 공식 게임명을 한 번 표시한다. 로봇은 실제 게임 모델을 사용하며 미리보기를 쓸 수 없는 경우 태엽 로고를 쓴다. 장면 가이드에서는 같은 로고 옆에 화면 제목만 둔다. 본문과 버튼에는 이모지, 반짝이 장식, 작은 영문 전제목, 꾸밈용 구분 기호를 두지 않는다.
- 한 화면에서 우선할 버튼 하나에 금색을 쓴다. 선택, 준비 여부, 구조와 방해는 상태와 동작으로도 구분한다. 연결 상태는 응답을 기준으로 하고 기록은 호스트 측정값만 쓴다. 스크롤이 필요 없는 게임 메뉴는 고정 목록과 페이지 전환을 사용한다.
- 0.33.0에서는 배경이 짙은 남색 단색이었다. 0.34.0부터 밝은 구름색으로 바꿨다. 광택, 그라데이션, 반복 격자, 화면 전환용 페이드 효과를 추가하지 않는다. 3D 월드의 설치 범위, 이동 경로, 경보, 발광과 장치 효과는 플레이를 위한 표시로 유지한다.
- 접속 실패는 포트, 프로젝트 연결, 코드, 입력 중 어느 항목을 확인해야 하는지 표시한다. 붙여넣은 코드는 입력란에서 바로 확인한다. 종료·덮어쓰기처럼 결과가 사라질 수 있는 동작은 별도 화면에서 확인한다.
- 결과 행을 누르면 해당 주자의 정산 내역이 보인다. 통계의 완주 수와 출발 수, 사용량과 지급량은 각자 오른쪽에 정렬한 열을 사용한다. 소수점이 있는 시간은 같은 단위와 자릿수로 표시한다. 내보내기에는 개인 식별 정보를 넣지 않는다.
- [오프라인 장면 가이드](Tools/Capture/README.md#오프라인-장면-가이드)는 선택한 필터, 장면과 재생 방식을 URL 조각에 저장한다. 같은 영역에서 Unity 촬영 영상과 정지 사진을 바꿔 본다. 스크롤바 공간은 고정하고 마우스와 키보드 모두 행을 선택할 수 있게 했다.

## 글꼴과 배포

| 항목 | 적용 내용 |
| --- | --- |
| 글꼴 | 프리텐다드 1.3.9, 정적 TrueType Bold 700 |
| 출처 | [공식 릴리스](https://github.com/orioncactus/pretendard/releases/tag/v1.3.9), [해당 버전의 TTF](https://github.com/orioncactus/pretendard/blob/5c41199ea0024a9e0b2cb31735265056e5472d76/packages/pretendard/dist/public/static/alternative/Pretendard-Bold.ttf) |
| 파일 | [Pretendard-Bold.ttf](Assets/_Project/Art/Fonts/Pretendard-Bold.ttf), SHA-256 `c16b88c670d23e83fa1170c954cbc4822d3b8dad3c3cde15d798a94b43d97985` |
| 저작권과 이용 조건 | Kil Hyung-jin, [SIL OFL 1.1](Assets/_Project/Art/Fonts/OFL.txt). 예약 이름 Pretendard를 유지하며 원본과 고지를 함께 배포한다. |
| 적용 범위 | 게임 HUD와 입력란, 설정 및 꾸미기, 편집기, F9 성능 표시, 새 촬영 자막, 오프라인 장면 가이드 |
| 참조 유지 | `37ae72bbcffd4ac88a0daad69b42f328` GUID를 유지했다. 번들 생성 시 `ThirdPartyNotices/Pretendard-OFL.txt`로 고지한다. 이전에 생성한 배포본과 촬영본은 바뀌지 않는다. |

프리텐다드로 한영 문구 표본 352개를 측정했다. 고정 문구는 표시 영역 안에 들어갔다. 글자 폭을 픽셀 단위로 반올림하면 `WWWWVVVVVVVV`처럼 폭이 큰 이름은 한 번 축소한 뒤에도 넘칠 수 있다. 표시 직전에 다시 측정하고, 12px에서도 넘으면 명단과 무대에 줄여 표시한다. 명단에서 해당 행에 마우스를 올리면 원래 이름을 볼 수 있다.

FreeType으로 한글 완성형 11,172자를 각각 12번 반복한 이름과 한글·영문·라틴 확장·숫자를 조합한 1,365가지 표시 조건을 확인했다. `WWWWVVVVVVVV`는 146px 명단에서 15px로 줄여도 148px였고, 다시 줄인 14px에서 136px였다. `Ǳ` 12자는 말줄임 대상이었다. 이전 표본은 FreeType 결과다. 0.34.0 촬영은 Unity가 임포트한 글꼴을 사용한다.

## 참고한 공개 자료

가이드와 공개 구현에서 동작과 구성 방식을 살펴보고 Unity IMGUI로 작성했다. 디자인 가이드에서는 실행 코드나 상용 컴포넌트, 그림을 가져오지 않았다. 게임에 포함한 글꼴은 별도 라이선스를 따른다. 라이선스는 아래 링크의 조사 시점에 해당한다. 향후 코드를 직접 가져올 때는 해당 파일의 조건을 다시 확인한다.

| 자료 | 라이선스 | 적용한 판단 |
| --- | --- | --- |
| [flohoeller/affectui](https://github.com/flohoeller/affectui/blob/a4e167e722a339204e4df293816d6df5c47effdc/components/skeleton.tsx) | MIT | 연결이 0.18초 이상 걸리면 코스·대전·무대·참가자 자리에 무늬 없는 틀 한 종류만 표시한다. |
| [prathameshagrawal/design-anti-slop](https://github.com/prathameshagrawal/design-anti-slop/blob/5937afd3cd2fd271d0655bf166c1e115dc817f4c/skills/design-anti-slop/SKILL.md) | 명시 확인 안 됨 | 반복되는 키·가격 배지, 왼쪽 색띠, 버튼 아래 그림자를 걷었다. |
| [pbakaus/impeccable](https://github.com/pbakaus/impeccable/blob/98b3a9d307d5e2477bac5fba66b557c8728bf3ad/.agents/skills/impeccable/reference/audit.md) | Apache-2.0 | 감사 → 비평 → 마감 순서로 문구, 버튼 위치, 비활성 상태와 대비를 재검토했다. |
| [nextlevelbuilder/ui-ux-pro-max-skill](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill/blob/c5bf3c9af7498dd38ffc0cf74b3c244208d42ea6/src/ui-ux-pro-max/data/ux-guidelines.csv) | MIT | 키보드·패드 포커스에 윤곽선을 쓰고 조작 영역과 표시 영역을 일치시켰다. |
| [Leonxlnx/taste-skill](https://github.com/Leonxlnx/taste-skill/blob/033b4aa63209158a6a8dd90c8a20bc2e782efbca/skills/taste-skill/SKILL.md) | MIT | 메뉴에서 로봇을 첫 화면의 중심에 두고 실제로 할 일을 네 줄로 구분했다. |
| [LeoStehlik/no-slop-ui](https://github.com/LeoStehlik/no-slop-ui/blob/50a6a729f009597b3d1b992af475c455bec777ba/SKILL.md) | MIT | 저장한 코스의 번호·미니맵·이름을 한 행으로 묶었다. 행 끝의 작은 버튼을 따로 겨냥할 필요가 없다. |
| [anthropics/skills](https://github.com/anthropics/skills/blob/719bc4d770751e89b8937629f83a2f87bcdef070/skills/frontend-design/SKILL.md) | Apache-2.0 (해당 폴더) | 공식 코스의 특징을 전용 함정 이름으로 보여 준다. 방울 구조와 밀치기는 키와 동사로 구분한다. |
| [agshinrajabov/no-slop-design](https://github.com/agshinrajabov/no-slop-design/blob/ae2ecc20970ff982a7f2cc7b145d859e1df9ef21/SKILL.md) | MIT | 태엽 로봇의 황금색과 공장 표지의 남색을 화면 기준으로 삼았다. 민트는 구조, 산호색은 방해에 쓴다. |
| [Nutlope/hallmark](https://github.com/Nutlope/hallmark/blob/04977e15f3dfd6ee4b74c887dac3eb52665d6c92/skills/hallmark/SKILL.md) | MIT | 미리보기 번호 앞의 영문 장식, 제목을 되풀이하는 부제, 여러 줄짜리 접속 설명을 줄였다. |
| [emilkowalski/skills](https://github.com/emilkowalski/skills/blob/3ee2f065beba5b627beba0217d79d17b9c2a8423/skills/fix-layout-shift/SKILL.md) | MIT | 상점과 장치 카드가 눌릴 때 움직이지 않게 했다. 잔액 미리보기와 안내 문구의 자리도 분리했다. |

## 실제 제품의 조작 방식

| 출처 | 확인한 동작 |
| --- | --- |
| [Godot 프로젝트 목록](https://github.com/godotengine/godot/blob/b729a56c899680fdc5093270d727c5c8f31479a9/editor/project_manager/project_list.cpp#L1259-L1307) | 클릭하면 선택 신호를 내고 더블클릭이나 Enter로 열기를 요청한다. 열기 중에 다시 열 수 없다. |
| [Godot 선택에 따른 명령 상태](https://github.com/godotengine/godot/blob/b729a56c899680fdc5093270d727c5c8f31479a9/editor/project_manager/project_manager.cpp#L954-L977) | 항목 수와 파일 존재 여부에 따라 실행 가능한 동작이 다르다. |
| [SuperTuxKart 트랙 선택](https://github.com/supertuxkart/stk-code/blob/edc2278e2a02d5de7706a350239f95182783fce0/src/states_screens/tracks_and_gp_screen.cpp#L67-L114) | 마지막 선택을 ID로 기억하고 잠긴 항목과 빈 선택을 거절한다. 즐겨찾기를 바꾸는 동작과 코스 상세 열기를 분리한다. |
| [SuperTuxKart 트랙 상세](https://github.com/supertuxkart/stk-code/blob/edc2278e2a02d5de7706a350239f95182783fce0/src/states_screens/track_info_screen.cpp#L134-L170) | 이름, 제작자, 모드와 관련 있는 정보, 실제 코스 사진을 보여준다. 사진이 없으면 준비한 기본 그림을 사용한다. |

Godot에서 선택 가능한 항목과 불가능한 항목을 구분하는 방법, SuperTuxKart에서 코스와 관련 정보를 연결하는 방법을 살폈다. 이 게임에서는 저장 슬롯의 선택과 실행을 한 번의 클릭으로 합치고, 덮어쓰기만 다음 화면에서 확인한다.

## 검증 기준

- `RoomLayoutTests`는 16석, 12개 코스 영역의 경계와 겹침, 두 언어의 코스 이름과 실제 첫 함정, 기본·호버·누름 상태의 글자색 대비를 검사한다. `CourseShelfTests`는 슬롯 이름과 번호, 빈 슬롯과 읽기 오류, 페이지 순환을 확인한다.
- 0.34.0에서 기본·호버·누름 상태별로 표에 지정한 글자색과 배경색의 sRGB 상대 휘도를 비교했다. 밝은 바탕에서 가장 낮은 값은 하늘색 버튼을 누를 때 보조 문구의 4.71대 1이다. 실제 배경 합성, 글꼴 가장자리와 모니터에 따른 차이는 별도 확인한다.
- [Unity 확인 순서](SETUP.md#메뉴와-저장-목록-확인하기)에 따라 1280×720과 1920×1080에서 마우스와 키보드, 패드로 확인한다. [UI 촬영](Tools/Capture/README.md#게임-ui-촬영)에는 실제 게임 메뉴와 HUD가 들어간다. 기존 [플레이 영상 촬영](Tools/Capture/README.md#플레이-영상-촬영)은 카메라 영상과 별도 자막을 사용한다.
