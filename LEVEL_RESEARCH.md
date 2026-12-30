# 누가 여기다 놨어? 코스 조사와 설계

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
