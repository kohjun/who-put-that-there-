# 누가 여기다 놨어? 코스 조사와 설계

## 0.46 결승 옆 복층 건물

| 코스 | 건물 | 실내 중심 X, Y, Z | 바깥 길 | 전체 조각 |
| --- | --- | --- | --- | ---: |
| 사탕 조립소 | 과자 가마 | −62, 18, 106 | 왼쪽 계단 | 96 |
| 한밤의 작업장 | 변전소 | 26, 2, 126 | 오른쪽 계단 | 80 |
| 구름 특급 | 우편물 분류역 | 29, 0, 153 | 오른쪽 경사로 | 84 |

세 입구 모두 중심보다 Z가 6m 작다. 실내와 외부를 12m 나란히 진행한 후 외부는 6m 더 직진해 8m 너비의 참에서 돌아선다. 옥상 중앙으로 돌아와 아래층의 장치 위치를 가늠해 뛰어내린다. 변전소 실내는 칸막이를 엇갈리게 놓고 출구 쪽 두 단을 각각 1m 올렸다. 달리는 시간과 실제 이용 비율은 친구 대전에서 따로 잰다.

## 0.45 결승 진입로

| 코스 | 시작점 X, Z | 경로 | 선택 기준 |
| --- | --- | --- | --- |
| 사탕 조립소 | -41, 96 | 왼쪽 오르막, 곡선, 원형 섬, 징검돌 | 높은 곳에서 착지점을 미리 보고 뛸 수 있다 |
| 한밤의 작업장 | 6, 116 | 오른쪽 계단, 오르막, 폭 2m 들보, 낮은 단 | 마지막 전기 바닥 대신 발을 디딜 폭이 좁아진다 |
| 구름 특급 | 14, 143 | 화물장 경사로, 굽은 선로, 2m 틈, 철골 | 일자 주행로가 함정으로 막힐 때 돌아간다 |

새 조각은 총 15개다. 플레이어가 직접 움직일 수 있는 지형과 원경의 장식용 절벽은 분리한다. `KineticRaceTests.SideApproachesSupportLandingsAndJumpsAfterTransmission`은 코스 직렬화와 복원 후 세 코스 각 두 지점에서 실제 캡슐이 착지하고 다시 뛰는지 검사한다. 옆길 전체의 체감 난이도와 상대적인 소요 시간은 별도 관찰한다.

## 0.44 같은 발판에서 다른 선택 만들기

- 비눗방울 만에서는 첫 도약을 길게 가져가고 떨어지기 직전에 한 번 더 뛰는 경로와, 미리 높이를 확보하는 경로를 비교한다. 한밤의 작업장에서는 먼 거리를 가는 대신 착지 후 회복할 공간이 필요하다.
- 회전교와 열차는 발동한 사람과 기계에 탄 사람이 다를 수 있다. 원래 주기를 따라잡는 구간에도 주자의 지지점과 발판이 함께 움직여야 한다. 붕괴 탑은 바닥이 사라지는 시점과 경고를 한 시각으로 계산한다.
- 연습할 코스를 선택하려면 [맵별 응원 확인하기](SETUP.md#044-맵별-응원-확인하기)를 따른다. 사람이 직접 타이밍을 맞추는 난이도와 지름길의 승률은 플레이테스트에서 확인한다.

## 0.43 출발대에서 고르는 길

공식 코스 12곳에 기존 본선 뒤로 편집 가능한 61조각을 추가했다. 사탕 조립소는 리본 아래 곡선 도로, 태엽 시계탑은 폭이 6m에서 2m로 좁아지는 지름길, 비눗방울 만은 첫 섬 옆 물결, 한밤의 작업장은 옥상 고가도로, 구름 특급은 화물칸 연결로, 고철 산맥은 세 폐드럼, 천공 도약탑은 톱니 디딤돌, 용광로 급강하는 낙차가 큰 수로, 사탕 교차전은 공중 횡단로, 태엽 대회전은 첫 회전교 외곽 우회로, 하늘 환승역은 수하물 경사로, 와르르 빌딩숲은 폭 2m의 좁은 들보를 건넌다. 기본 Sky Factory에는 높이 3m의 좌우 곡선 점프대를 런타임에 붙였다. 각 길은 실제 지지면으로 동작하도록 설계했다. Sky Factory는 원본 출발대와 분류 광장 형태를 검사해 변경된 장면의 자동 덮어쓰기를 피하고, 사용자 지형 실행 시 두 점프대도 함께 숨긴다. 옛 Sky Factory 장치 파일은 배치한 발판이나 왕복 장치와 겹친 쪽의 경사로만 숨긴다.

기존 복귀점, 장치 순서, 편집 파일 형식은 유지한다. 기존 저장 코스는 외곽 길을 강제로 추가하지 않는다. 넓은 광장과 데크의 장식은 기존 메시와 머티리얼을 재사용하고 아래 경로가 가까울 때 생략한다. 장식용 하부 구조에 추가 콜라이더를 만들지 않는다.

## 0.42 원경에서 코스 구분하기

출발선에서 기존 상징물이 보이는 쪽과 반대편에 하늘을 나는 모형을 둔다. 비눗방울 만의 지느러미와 사탕 교차전의 포장지처럼 양옆이 움직이는 모형은 회전해도 주행 구역에 들어오지 않도록 여유를 뒀다. 맵을 길게 늘리거나 방향을 바꾸면 지형의 경계를 다시 계산한다. 조형물 주변의 지붕과 비행선을 옆으로 옮겨 실루엣이 건물 뒤에 숨는 현상을 줄인다.

[코스별 모형과 기술 자료](ASSET_RESEARCH.md#지붕선과-공중-퍼레이드)에서 대응 관계를 확인한다.

## 움직이는 지형을 경로로 쓰기

0.41에서는 익숙한 본선을 유지하고 옆에서 진입할 수 있는 높은 갈림길을 추가했다. 태엽 대회전에서는 열차에 올라타는 시점, 하늘 환승역에서는 반대 방향으로 도는 두 다리가 가까워지는 순간, 와르르 빌딩숲에서는 왕복 발판에서 점멸 발판으로 넘어가는 시점이 다르다. 세 코스 모두 낙하 후 기존 체크포인트로 돌아올 수 있다.

[갈림길과 조각 수](GAME_DESIGN.md#041-새로-달릴-수-있는-길)에서 위치를, [변경 전후와 탑승 장면](DESIGN_REVIEW.md#0410-범퍼와-고가-경로)에서 시야를 확인한다.

## 코스 함정 위치

[함정별 대응법](GAME_DESIGN.md#코스-함정)과 함께 읽는다. 좌표는 Unity 기준 (X, 높이 Y, 전진 Z)이며 단위는 m다. [배치 원본](Assets/_Project/Scripts/Building/Rules/CourseAttractions.cs)은 X, Z, 높이 순으로 인수를 받는다.

| 공식 코스 | 함정 | 위치 |
| --- | --- | --- |
| 사탕 조립소 | 엿가락 | (0, 0, 28) · (-36, 16, 93) |
| 태엽 시계탑 | 시계 감옥 | (-4, 6, 25) · (29, 30, 30) |
| 비눗방울 만 | 방울 감옥 | (0, 8, 11) · (-12, 8, 42) · (6, 8, 92) |
| 한밤의 작업장 | 네온 전격 | (-21, 0, 32) · (20, 0, 46) |
| 구름 특급 | 역풍 엔진 | (-1, 0, 20) · (41, 6, 91) |
| 고철 산맥 | 자석 코일 | (-38, 20, 38) · (0, 21, 54) |
| 천공 도약탑 | 하강 기류 | (3, 8, 39) · (-14, 40, 52) |
| 용광로 급강하 | 용암 간헐천 | (10, 84, 22) · (82, 34, 89) |
| 사탕 교차전 | 팝콘 폭죽 | (0, 0, 14) · (9, 0, 108) |
| 태엽 대회전 | 소용돌이 | (24, 0, 29) · (51, 0, 52) |
| 하늘 환승역 | 선로 전환기 | (0, 0, 67) · (66, 0, 120) |
| 와르르 빌딩숲 | 철거 추 | (-3, 0, 50) · (3, 0, 112) |

비눗방울 만의 첫 섬에서는 방울이 터질 때까지 가만히 기다릴 수 있다. 나머지 두 곳에서는 다음 착지 방향을 먼저 잡아야 한다. 천공 도약탑은 점프하는 습관을 역이용하고, 용광로 급강하는 너무 빨리 내려온 주자를 다시 위로 띄운다. 철거 추와 선로 전환기는 가장자리로 밀릴 공간까지 살핀다. 기존 자동 주행 경로가 남아 있어도 숙련도에 따른 회피 성공률과 체감 난도는 실제 플레이로 따로 조정한다.

## 0.31.0 선택 경로의 설계 근거

세 라운드 동안 같은 곳에 장치가 쌓이면 처음에 가장 빨랐던 길이 막힐 수 있다. [공식 코스 12곳](GAME_DESIGN.md#0310-선택-경로)마다 기존 길을 유지하고, 다른 타이밍이나 다른 조작으로 합류할 길을 하나씩 추가했다. 입구는 노란 화살표로 표시한다.

| 직접 읽은 자료 | 적용한 판단 |
| --- | --- |
| SuperTuxKart 제작 지침의 [경로별 위험과 보상](https://github.com/supertuxkart/stk-website/blob/848e09050b354527979abc6a652ed28ed81fc0eb/wiki_untranslated/making_tracks/Making_Tracks%3A_Advanced_Gameplay_Design.md#L64-L68) | 사탕 조립소의 가속 경사로, 천공 도약탑의 승강 포털, 용광로 급강하의 연속 낙하는 성공하면 긴 구간을 줄인다. 빈틈과 착지 위험이 있고 본선의 복귀점을 지나칠 수 있다. |
| SuperTuxKart의 [점프와 시야 지침](https://github.com/supertuxkart/stk-website/blob/848e09050b354527979abc6a652ed28ed81fc0eb/wiki_untranslated/making_tracks/Making_Tracks%3A_Gameplay_Fundamentals.md#L31-L65) | 태엽 시계탑은 좁은 직선과 진자가 있는 넓은 회랑으로 나눈다. 비눗방울 만에서는 다음 발판 옆의 열기구가 착지 방향을 알려 준다. 한밤의 작업장과 고철 산맥은 첫 체크포인트에서 옆길의 위험을 볼 수 있게 했다. |
| Celeste 64의 [왕복 블록](https://github.com/ExOK/Celeste64/blob/6edfe1ebd2a21a6134d7675a28e357891025407e/Source/Actors/MovingBlock.cs#L26-L35)과 [탑승자 이동 처리](https://github.com/ExOK/Celeste64/blob/6edfe1ebd2a21a6134d7675a28e357891025407e/Source/Actors/Solid.cs#L122-L143) | 두 끝점 사이에서 방향을 바꾸는 동작과 탑승자에게 전달할 이동을 구분했다. 하늘 환승역에서는 기존 열차 옆으로 회전교를 연결한다. 공통 경기 틱으로 두 기구의 위치를 구해 열차가 오는 순간에만 갈아탈 수 있다. |

구름 특급의 세 화차에서는 타격을 피한 뒤 가속하고, 사탕 교차전의 고가에서는 측면 포격을 피한 뒤 도약한다. 태엽 대회전에는 옥상 다섯 개를 2초 간격으로 무너지게 배치했다. 와르르 빌딩숲에서는 계단으로 12m를 올라가면 붕괴를 기다리는 대신 이동 벽 세 곳을 통과한다.

**이용 조건**은 [SuperTuxKart 웹 저장소의 MIT 라이선스](https://github.com/supertuxkart/stk-website/blob/848e09050b354527979abc6a652ed28ed81fc0eb/LICENSE)와 [Celeste 64의 구분](https://github.com/ExOK/Celeste64/blob/6edfe1ebd2a21a6134d7675a28e357891025407e/ReadMe.md#L37-L42)을 확인했다. 후자의 `Source` 폴더는 별도 표시가 있는 부분을 제외하고 MIT다. `Content` 폴더에 대한 비상업용 팬 창작 허용은 이 게임의 상업 이용에 적용하지 않는다. 두 자료의 코드·지도·모델·음악을 복사하거나 패키지로 넣지 않았다.

### 기존 배치 보존과 검증

- [공식 코스 생성기](Assets/_Project/Scripts/Building/Rules/CourseAttractions.cs)는 새 코스를 만들 때만 기존 목록 뒤에 조각과 중립 장치를 추가한다. 기존 667조각과 장치 157개에 107조각과 장치 58개를 추가했다. 체크포인트와 기본 주행 경로를 유지했다.
- [이전 버전](https://github.com/kohjun/who-put-that-there-/tree/4bfe62b5d46882d3d79c72fe229a454efb11e454)의 코스 12개와 새 코스 12개를 비교했다. 이전 조각과 장치가 같은 순서로 남아 있고, 24개 배치를 각각 로컬 TCP로 보낸 뒤 수신한 코스를 다시 인코딩해 송신 바이트와 일치하는지 확인했다. 움직이는 지형을 쓰는 세 코스는 `WPTT6-`, 나머지 아홉 코스는 `WPTT5-`를 유지한다.
- [분기별 검사](Assets/_Project/Tests/Editor/CourseAttractionTests.cs)는 코스마다 실제 장치 한 곳의 높이와 효과를 확인한다. 별도로 다섯 옥상의 붕괴 순서와 세 코스의 출발대에 얼음 바닥 세 개를 놓을 공간이 있는지 검사한다.
- 분기 진입점에서 합류점까지 발판 간격을 정적으로 대조했다. 이때 움직이는 발판은 전체 작동 범위로 계산했다. 실제 탑승 타이밍, 카메라 시야, 경로별 소요 시간과 다른 사람을 동반한 경기의 체감 난도는 추가 확인이 필요하다.

## 움직이는 코스에서 플레이어가 읽어야 할 것

### 경쟁 게임의 정보 전달

- **Fall Guys**의 [Dizzy Heights](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/dizzy-heights.html#L29-L35)는 다음 원판의 방향을 보고 갈 길을 고른다. [Full Tilt](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/full-tilt.html#L29-L42)에서는 기울어진 발판 때문에 평소 느리던 경로가 유리해지며, [Tip Toe](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/tip-toe.html)에는 흔들림으로 위험을 알아보는 방법이 나온다. 커뮤니티 공략의 세 관찰을 태엽 대회전의 출발대와 우회 디딤돌, 하늘 환승역의 서로 반대쪽에서 출발하는 두 열차, 와르르 빌딩숲의 눈금과 균열로 옮겼다. 붕괴는 일정한 순서로 반복돼 한 번 보고 다음 타이밍을 짐작할 수 있다.
- **Team Fortress 2**의 수레 밀기는 [서버](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/game/server/team_train_watcher.cpp#L133-L137)와 [클라이언트](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/game/client/c_team_train_watcher.cpp#L128-L187)가 이동 진행도, 속도 단계, 후진 시각을 구분하고 [HUD](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/src/game/client/tf/tf_hud_escort.cpp#L57-L109)가 경사 구간을 강조한다. 여기서는 주기적인 운행이라 공통 틱과 방향으로 상태를 재현하고, 도구함의 이동 예시와 지도에는 선로 전체를 보인다. [Source 1 SDK의 이용 조건](https://github.com/ValveSoftware/source-sdk-2013/blob/93cc9fd08e7fcf31c91429bedf205f4d369eadea/LICENSE#L5-L18)은 상업용 Unity 프로젝트에 이식할 수 있는 자유 라이선스가 아니다. 분석에만 사용했다.

### 개발자가 공개한 구현과 제작 지침

| 자료 | 설계에 적용한 내용 |
| --- | --- |
| SuperTuxKart의 [코스 시야](https://github.com/supertuxkart/stk-website/blob/848e09050b354527979abc6a652ed28ed81fc0eb/wiki_untranslated/making_tracks/Making_Tracks%3A_Gameplay_Fundamentals.md#L31-L65), [대체 경로](https://github.com/supertuxkart/stk-website/blob/848e09050b354527979abc6a652ed28ed81fc0eb/wiki_untranslated/making_tracks/Making_Tracks%3A_Advanced_Gameplay_Design.md#L48-L73), [모델 윤곽](https://github.com/supertuxkart/stk-website/blob/848e09050b354527979abc6a652ed28ed81fc0eb/wiki_untranslated/3D_Model_Guidelines.md#L27-L35)과 [색상 대비](https://github.com/supertuxkart/stk-website/blob/848e09050b354527979abc6a652ed28ed81fc0eb/wiki_untranslated/Texture_Guidelines.md#L23-L27) | 고정 광장에서 다음 탑승점을 볼 수 있게 구간을 나눈다. 멀리서는 대형 랜드마크로 방향을 읽고 가까이서는 상판의 밝은 경계와 화살표를 따른다. |
| EXOK의 Celeste 64 [ZGuide](https://github.com/ExOK/Celeste64/blob/6edfe1ebd2a21a6134d7675a28e357891025407e/Source/Actors/Player.cs#L2197-L2205)와 [이동 물체](https://github.com/ExOK/Celeste64/blob/6edfe1ebd2a21a6134d7675a28e357891025407e/Source/Actors/Solid.cs#L122-L143) | 로봇 밑 지면까지 점선과 링으로 거리를 보인다. 이동하는 면 위의 발 위치를 기준으로 주자를 운반하고 점프 시 속도를 전달한다. |
| Unity의 [이동 플랫폼 예제](https://github.com/Unity-Technologies/CharacterControllerSamples/blob/08b0dc9289faf7456c042b39efbf2a9087295411/_Documentation/Tutorial/tutorial-movingplatforms.md#L6-L9), [네트워크 시각](https://github.com/Unity-Technologies/com.unity.netcode.gameobjects/blob/23b84337b2dfe1d0084dcb9de90ff1cad8101203/com.unity.netcode.gameobjects/Documentation~/advanced-topics/networktime-ticks.md#L143-L183), [Boss Room의 문](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.coop/blob/1299ba4fc97d83b634e7d32a86c438ba668d7f9c/Assets/Scripts/Gameplay/GameplayObjects/SwitchedDoor.cs#L46-L101)과 Mirror의 [이동 발판](https://github.com/MirrorNetworking/Mirror/blob/ff17fbdad17dd9229a9fb1e1ffd7ee58ce33e1f8/Assets/Mirror/Examples/CouchCoop/Scripts/MovingPlatform.cs#L22-L55) | 로컬 렌더링과 호스트의 충돌 판정을 분리하고 재수신한 틱에서 탑승 접점을 복원한다. 월드 좌표로 보간되는 사람이 열차보다 늦게 따라오는 문제는 같은 발판 안에서 상대 위치를 보간해 다룬다. |
| [FallGuysStats의 통계 집계](https://github.com/ShootMe/FallGuysStats/blob/fef5e9797de623afb3eb0c6879f4fa0cc027b97a/Entities/LevelStats.cs#L2514-L2535) | 플레이테스트에서 완주자의 평균 시간과 전체 참가자의 복귀 횟수, 완주율을 따로 본다. 추후 실측할 항목이다. |

Fall Guys 공략과 통계는 커뮤니티 기록이다. 공식 사이트와 강연 영상의 본문은 확인하지 못했다. Unity 샘플은 UCL, Mirror와 FallGuysStats는 MIT, Celeste 64는 일부 예외를 둔 소스 라이선스와 별도 콘텐츠 조건을 따른다. 이번 변경에 외부 코드·패키지·모델을 포함하지 않았다. 기존 모터와 TCP·Relay 계층에 맞춰 작성한 [동기화 방식](ARCHITECTURE.md#움직이는-지형과-재동기화)을 사용한다.

## 무엇이 다음 점프를 다르게 만드는가

이번에 바꾼 것은 방향, 성공했을 때 아끼는 거리에 비해 실패했을 때 잃는 높이, 착지하기 전에 볼 수 있는 정보다. 특히 다른 사람이 설치한 장치가 다음 라운드에도 남는 게임이라 한 곳에 판정이 몰렸을 때 다른 길로 빠질 수 있게 했다. 아래는 커뮤니티 공략과 공개 기록을 읽고 정리한 설계 근거다. 원작의 스테이지 배치, 모델, 이미지, 코드, 음악은 게임에 사용하지 않았다.

### Fall Guys

| 읽은 자료 | 관찰 | WPTT에 적용한 선택 |
| --- | --- | --- |
| [Lily Leapers 공략](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/lily-leapers.html#L24-L42) | 한번 빠져도 다시 가장자리를 잡을 기회가 있다. 지름길 실패 후에도 진행을 이어갈 수 있다. | **비눗방울 만**은 옆으로 엇갈린 섬 아래에 구조용 산호 길을 둔다. 산호 길을 네 구간으로 분리하고 각 포털로 해당 구간의 섬에 복귀시킨다. |
| [Full Tilt 공략](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/full-tilt.html#L29-L42) | 발판 상태에 따라 대체 경로의 가치가 달라진다. | **구름 특급**의 가운데 철골은 비어 있는 타이밍이 있다. 앞서가는 상대와 발판 상태를 보고 옆 열차로 환승하거나 발판을 기다린다. |
| [Dizzy Heights 공략](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/dizzy-heights.html#L23-L39) · [The Whirlygig 공략](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/the-whirlygig.html#L18-L38) | 회전 방향을 미리 읽고, 얻을 속도와 기다릴 시간을 비교한다. | **태엽 시계탑**에서 모퉁이의 원판을 이용한다. 회전 망치와 진자는 다음 궤적을 표시한다. 범퍼는 실제로 부딪힌 면을 기준으로 튕긴다. |
| [Tip Toe 공략](https://github.com/SanguPackage/fallguys/blob/84c81404d6cef23022061fa8c14209658d6c17f4/_levels/tip-toe.html#L20-L34) | 위험을 미리 짐작할 수 있는 변화를 보여 준다. | **사탕 교차전**에서 흔들리는 바닥과 레이저 예고를 보고 다른 레인이나 공중 다리로 옮길 수 있다. |
| [Monorail Mayhem 7045-8688-6575](https://github.com/Obed-Guys-Corp/fallguys-ugc-archive/blob/dbd82c670737e22c36b93a2ebc7b2e0b203394ef/levels/7045.json) · [Intense Slider 2546-5620-7605](https://github.com/Obed-Guys-Corp/fallguys-ugc-archive/blob/dbd82c670737e22c36b93a2ebc7b2e0b203394ef/levels/2546.json) | 사용자 맵의 소개문은 회차에 따라 달라지는 도전과 경로 선택을 각각 강조한다. | 도약탑의 1층에서 익힌 이동을 다음 바퀴에서 더 좁은 발판으로 시험한다. 교차전은 갈라져도 다음 광장에서 다시 만나게 한다. |

커뮤니티 자료는 플레이어가 기록한 공략 문구와 맵 설명에 한정했다. 위 두 사용자 제작 코스의 장면 데이터나 영상에서 동선을 추출하지 않았다.

### Only Up!과 두 종류의 Only Down

- [Only Up!의 구간 기록](https://github.com/Edgarflc/autosplitter_only_up/blob/74b56ef24297ec208a71016b8c079270b4562de9/OnlyUp%21.asl#L76-L138)에는 달리는 규칙에 따라 철로 지름길, 크레인, 풍차처럼 구간을 구분하는 지점이 달라진다. [SCKR Games 작품](https://store.steampowered.com/app/2381590/)의 소개문도 길 선택과 추락 시 높이를 잃는 위험을 강조한다. **천공 도약탑**은 회전하는 큰 태엽과 세 가지 층 색을 기준으로 자신의 높이를 읽게 했다. 바깥길은 체크포인트를 남기고 안쪽의 톱니 열 개는 두 모퉁이를 가로지른다. 한 번의 실수로 레이스에서 탈락하지 않는다.
- [Quiet River의 Only Down!](https://store.steampowered.com/app/1216870/) 소개는 긴 하강 중 공중 제어, 체크포인트와 이동 장치를 강조한다. **용광로 급강하**에서는 다음 바닥을 먼저 찾고 좁은 외팔보에서 바로 뛰어내릴지, 중간 선반에서 한 번 더 조준할지 정한다. 두 번 낙하할 때마다 진행 방향이 바뀐다.
- [Beryl Gaming의 Only Down](https://store.steampowered.com/app/2522370/) 소개의 낙하 거리 제한과 길 찾기는 위 작품과 구분했다. **고철 산맥**에서는 깊은 구덩이에 세 단계의 짧은 낙하와 산비탈을 따르는 긴 외벽 길을 함께 둔다. 낙하 피해를 추가하지 않고 착지 위치와 복구 경로로 난도를 조절한다.

상점에 직접 접속할 수 없어 [공개 보관된 Steam 소개문](https://github.com/shenje1-lam/cis600_recommender_system/blob/db430e208eca56585cf4acd1f9cc519d2fffdeaa/games_dataset.zip)의 AppID 2381590, 1216870, 2522370을 구분해 읽었다. 상점 링크는 작품 식별용이며 현재 판매 여부나 최신 패치 내용은 확인하지 않았다.

## 첫 주행에서 확인할 차이

**사탕 조립소**와 **한밤의 작업장**은 두 길이 화면에서 교차해도 물리적으로는 다른 층인 곳이다. 조립소에서는 컨베이어 위의 관성을 유지하며 0·8·16m 세 층을 돌아오거나 설탕 조각을 밟아 단축한다. 작업장에서는 건물 사이 골목으로 갈지, 8m 옥상으로 올라가 좁은 전기 바닥을 통과할지 선택한다. 두 곳 모두 광장의 화살표가 주 경로를 가리킨다.

[코스 목록과 체크포인트](GAME_DESIGN.md) · [에디터에서 바로 달리기](SETUP.md#새-무대와-공식-코스-둘러보기)

## 다음 플레이테스트

- 처음 보는 사람이 광장에서 멈춘 시간과 잘못 들어간 횟수, 착지 직전에 목표가 카메라 밖으로 나간 구간을 기록한다.
- 처음 점프에 실패했을 때 복귀까지 걸린 시간, 지름길을 두 번 연속 선택한 횟수, 이동 경로별 완주 시간을 비교한다.
- 같은 코스에서 사전 장치만 있는 경우와 사람들이 설치한 장치가 3라운드 누적된 경우를 나눠 기록한다. 자동 완주는 한 가지 경로가 성립하는지 검사한다. 체감 난도와 재미는 함께 플레이한 뒤 조정한다.
