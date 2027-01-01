namespace WhoPutThatThere
{
    // 한 행에 같은 행동의 키보드와 XInput 조작을 나란히 둔다. 패드 입력이 없는 탭은 두 열만 쓴다.
    internal static class ControlHelp
    {
        internal enum Topic { Race, Party, Build, Workshop, Terrain, Menu }

        internal readonly struct Binding
        {
            private readonly string actionKo, actionEn, keyKo, keyEn, padKo, padEn;
            internal string Action => UiLanguage.T(actionKo, actionEn);
            internal string Key => UiLanguage.T(keyKo, keyEn);
            internal string Pad => UiLanguage.T(padKo, padEn);

            internal Binding(string ko, string en, string key, string pad = "", string keyEnglish = null, string padEnglish = null)
            {
                actionKo = ko;
                actionEn = en;
                keyKo = key;
                keyEn = keyEnglish ?? key;
                padKo = pad;
                padEn = padEnglish ?? pad;
            }
        }

        internal readonly struct Guide
        {
            private readonly string ko, en;
            internal string Title => UiLanguage.T(ko, en);
            internal readonly bool Gamepad;
            internal readonly Binding[] Rows;
            internal Guide(string korean, string english, bool gamepad, params Binding[] rows)
            {
                ko = korean;
                en = english;
                Gamepad = gamepad;
                Rows = rows;
            }
        }

        // 토픽 순서는 메뉴의 포커스 순서와 같다. 번역은 언어가 바뀌는 즉시 읽는다.
        internal static readonly Guide[] Guides =
        {
            new Guide("레이스", "Race", true,
                new Binding("이동", "Move", "WASD", "왼쪽 스틱", padEnglish: "Left stick"),
                new Binding("시점 회전", "Look around", "마우스", "오른쪽 스틱", "Mouse", "Right stick"),
                new Binding("점프 또는 매달린 턱 오르기", "Jump or climb a ledge", "Space", "A"),
                new Binding("달리기 또는 날개로 활공", "Sprint or glide with wings", "왼쪽 Shift", "RB", "Left Shift"),
                new Binding("다이빙 또는 매달린 턱 놓기", "Dive or drop from a ledge", "왼쪽 Ctrl", "X", "Left Ctrl"),
                new Binding("함정에 걸린 친구 돕기", "Help a trapped racer", "E", "Y"),
                new Binding("함정에 걸린 친구 방해하기", "Hinder a trapped racer", "F", "B"),
                new Binding("혼자 연습 또는 시험 주행 재시작", "Restart practice or a test run", "T"),
                new Binding("완주 다시 보기 건너뛰기 또는 바로 관전", "Skip replay or spectate now", "Space"),
                new Binding("게임 메뉴", "Game menu", "Esc", "Menu")),
            new Guide("멀티플레이", "Multiplayer", true,
                new Binding("대기실에서 준비 또는 취소", "Toggle ready as a guest", "E"),
                new Binding("경기 순위표 보기", "Hold for standings", "Tab", "View"),
                new Binding("관전 대상 바꾸기", "Switch spectator target", "좌우 방향키", keyEnglish: "Left / Right"),
                new Binding("연습 레이스 출발점 복귀", "Reset in practice races", "T"),
                new Binding("방 나가기", "Leave room", "F2"),
                new Binding("방장이 대기실로 복귀", "Return to lobby as host", "F3"),
                new Binding("손 흔들기", "Wave", "F6"),
                new Binding("응원하기", "Cheer", "F7"),
                new Binding("인사하기", "Bow", "F8")),
            new Guide("장치 설치", "Build", false,
                new Binding("상점에서 선택 또는 페이지 이동", "Pick from shop or turn page", "1–9     [  ]"),
                new Binding("상점 열기 또는 무작위 카드 선택", "Open shop or pick a draft card", "Tab     1–3"),
                new Binding("설치 또는 포털 입구와 출구 지정", "Place device or pick portal entry and exit", "왼쪽 클릭", keyEnglish: "Left click"),
                new Binding("회전", "Rotate", "R"),
                new Binding("설치 한 단계 취소", "Cancel last placement step", "오른쪽 클릭", keyEnglish: "Right click"),
                new Binding("자유 비행 전환", "Toggle free flight", "F"),
                new Binding("이동과 가속", "Move and speed up", "WASD     왼쪽 Shift", keyEnglish: "WASD     Left Shift"),
                new Binding("상승과 하강", "Ascend / descend", "Space     Z"),
                new Binding("시점 회전", "Turn camera", "Q / E 또는 휠 드래그", keyEnglish: "Q / E or middle drag"),
                new Binding("줌 또는 비행 중 전후 이동", "Zoom or fly forward / back", "마우스 휠", keyEnglish: "Scroll wheel"),
                new Binding("출발점 또는 전체 보기", "View start or full course", "Home     End")),
            new Guide("실험실", "Device lab", false,
                new Binding("도구 선택 또는 다음 페이지", "Pick tool or turn page", "1–6     Tab"),
                new Binding("선택 도구로 클릭 또는 영역 드래그", "Select, then click or drag an area", "V"),
                new Binding("선택 추가 또는 지형만 선택", "Add to selection or select terrain only", "Shift     Alt"),
                new Binding("선택한 항목 이동 또는 복제", "Move or copy selection", "M     C / Ctrl+D"),
                new Binding("연속 복제와 개수 조절", "Repeat copies and adjust count", "N     − / +"),
                new Binding("선택 삭제 또는 지우개", "Delete selection or use eraser", "Delete     X"),
                new Binding("실행 취소와 다시 실행", "Undo / redo", "Ctrl+Z     Ctrl+Y"),
                new Binding("저장", "Save", "Ctrl+S"),
                new Binding("시험 주행과 편집 전환", "Switch between test run and edit", "F5"),
                new Binding("실험실 나가기 또는 주행 중 편집 복귀", "Exit lab or return to editing during test", "F2")),
            new Guide("맵 만들기", "Terrain", false,
                new Binding("연결 스냅 켜기와 끄기", "Toggle connection snapping", "G"),
                new Binding("색상 변경", "Change color", "B"),
                new Binding("회전 또는 붕괴 시점 변경", "Rotate or change collapse timing", "R"),
                new Binding("너비와 길이 조절", "Adjust width and length", "방향키", keyEnglish: "Arrow keys"),
                new Binding("곡률, 섬 모양 또는 나선 반지름 조절", "Change bend, island shape or spiral radius", "K / L"),
                new Binding("곡선 도로나 나선 경사로 상승량 조절", "Adjust rise of curved roads or spiral ramps", "U / I"),
                new Binding("곡면 초기화", "Reset shape", "Backspace"),
                new Binding("높이 조절", "Change height", "Page Up / Page Down"),
                new Binding("높이 10칸씩 조절", "Change height by 10 steps", "Shift + Page Up / Page Down"),
                new Binding("이전 층 또는 다음 층으로 이동", "Go to previous / next layer", "[  ]"),
                new Binding("현재 층까지 또는 현재 층만 보기", "Show up to this layer or this layer only", "H     J")),
            new Guide("메뉴", "Menus", true,
                new Binding("항목 이동", "Navigate", "방향키", "왼쪽 스틱", "Arrow keys", "Left stick"),
                new Binding("선택", "Select", "Enter 또는 클릭", "A", "Enter or click"),
                new Binding("뒤로", "Back", "Esc", "B"),
                new Binding("혼자 연습에서 타이틀로", "Title from solo practice", "Home"),
                new Binding("혼자 연습에서 멀티플레이로", "Multiplayer from solo practice", "F2"),
                new Binding("성능 표시 전환", "Toggle performance display", "F9"),
                new Binding("성능 표시 중 측정값 복사", "Copy visible performance data", "F10"))
        };
    }
}
