# Who Put That There? 화면 검토

## 0.33.0 화면에서 먼저 보여 줄 것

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

## 화면을 정리할 때 지킨 기준

- 기준 해상도 1280×720에서 메뉴와 대기실, 결과·분석표, 저장 창의 바깥 폭은 1056, 둥근 모서리 반경은 22다. 주행 HUD는 가운데 시야를 확보한다. 일반 문구는 16, 조작 행은 18, 주요 동작은 20, 제목은 32를 중심으로 쓴다. 긴 설명은 먼저 줄이거나 줄을 바꾼다. 사용자 이름과 개별 안내는 남은 너비에 맞게 조정한다.
- 타이틀은 현재 언어의 공식 게임명을 한 번 표시한다. 로봇은 실제 게임 모델을 사용하며 미리보기를 쓸 수 없는 경우 태엽 로고를 쓴다. 장면 가이드에서는 같은 로고 옆에 화면 제목만 둔다. 본문과 버튼에는 이모지, 반짝이 장식, 작은 영문 전제목, 꾸밈용 구분 기호를 두지 않는다.
- 한 화면에서 우선할 버튼 하나에 금색을 쓴다. 선택, 준비 여부, 구조와 방해는 상태와 동작으로도 구분한다. 연결 상태는 응답을 기준으로 하고 기록은 호스트 측정값만 쓴다. 스크롤이 필요 없는 게임 메뉴는 고정 목록과 페이지 전환을 사용한다.
- 배경은 짙은 남색 단색이며 광택, 그라데이션, 반복 격자, 화면 전환용 페이드 효과를 추가하지 않는다. 3D 월드의 설치 범위, 이동 경로, 경보, 발광과 장치 효과는 플레이를 위한 표시로 유지한다.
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

FreeType으로 한글 완성형 11,172자를 각각 12번 반복한 이름과 한글·영문·라틴 확장·숫자를 조합한 1,365가지 표시 조건을 확인했다. `WWWWVVVVVVVV`는 146px 명단에서 15px로 줄여도 148px였고, 다시 줄인 14px에서 136px였다. `Ǳ` 12자는 말줄임 대상이었다. Unity 글꼴 임포터의 실제 렌더 결과는 별도 확인한다.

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
- 글자색과 바탕색의 sRGB 상대 휘도를 비교했다. 남색 위의 본문은 14.80대 1, 목록의 보조 문구는 기본 6.24대 1과 호버 5.18대 1이다. 실제 배경 합성, 폰트 가장자리, 모니터에 따른 차이는 별도 확인한다.
- [Unity 확인 순서](SETUP.md#메뉴와-저장-목록-확인하기)에 따라 1280×720과 1920×1080에서 마우스와 키보드, 패드로 확인한다. [촬영](Tools/Capture/README.md)은 카메라 렌더링이며 IMGUI를 포함하지 않는다.
