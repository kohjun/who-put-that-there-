using UnityEngine;

namespace WhoPutThatThere
{
    // 로컬 카메라와 미리보기만 담당한다. 장치의 생성 여부는 호스트가 결정한다.
    [DisallowMultipleComponent]
    public sealed partial class BuildController : MonoBehaviour
    {
        internal const int ShopSize = DeviceShelf.PageSize;
        private readonly DeviceShelf shelf = new DeviceShelf();
        internal DeviceShelf Shelf
        {
            get
            {
                shelf.Refresh(Local.Cards, Local.Credits, shelf.Group, shelf.AffordableOnly);
                ShopPage = Mathf.Min(ShopPage, shelf.PageCount - 1);
                return shelf;
            }
        }

        internal void FilterShop(ShopGroup group, bool affordableOnly)
        {
            if (!CanEdit || !Choosing || !Room.CreditBuild) return;
            shelf.Refresh(Local.Cards, Local.Credits, group, affordableOnly);
            GetComponent<RaceAudio>()?.Select();
            ShopPage = 0;
            hud.ClearNotice();
        }

        internal int ShopPage { get; private set; }
        internal void TurnPage(int direction)
        {
            int pages = Room.CreditBuild ? Shelf.PageCount : (DeviceSpec.Count + ShopSize - 1) / ShopSize;
            ShopPage = (ShopPage + direction + pages) % pages;
            GetComponent<RaceAudio>()?.Select();
        }

        [SerializeField, Range(45, 85)] private float pitch = 64f;
        [SerializeField, Min(1)] private float turnSpeed = 95f;
        [SerializeField, Min(.1f)] private float panSpeed = 1.5f;

        internal RoomSession Room { get; private set; }
        internal Camera Lens { get; private set; }
        internal RoomPlayer Local => Room.Players[Room.LocalSlot];
        internal bool Choosing => selection < 0;
        internal WorkshopControls Lab { get; private set; }
        internal int Selection => selection;
        internal DeviceKind Kind => Local.Cards[selection];
        public bool PickingExit { get; private set; }
        internal Vector3 Entrance { get; private set; }
        internal Vector3 Target { get; private set; }
        internal bool HasTarget { get; private set; }
        internal bool Valid { get; private set; }
        internal string Reason { get; private set; }
        internal int Rotation { get; private set; }
        internal bool CanEdit => Active && Local.Cards?.Length == (Room.IsLab || Room.CreditBuild ? DeviceSpec.Count : 3) && !Local.Built &&
            !Room.BuildPending && Room.BuildRemaining > 0;

        private BuildHud hud;
        private PauseMenu menu;
        private bool MenuOwnsInput => menu && menu.BlocksBuildInput;
        private DeviceView ghost, entranceGhost;
        private int selection = -1;
        private int focusFrame = -1;
        private Vector3 pivot = new Vector3((BuildField.Left + BuildField.Right) / 2, 0,
            (BuildField.NearZ + BuildField.FarZ) / 2);
        private float yaw = 12, zoom = 32;
        private Vector3 oldPosition;
        private Quaternion oldRotation;
        private float oldSize;
        private bool oldOrthographic;

        public void Configure(RoomSession room, Camera lens, Font font, CourseTerrain terrain = null)
        {
            hud?.ReleaseDisplay();
            Room = room;
            Lens = lens;
            menu = GetComponent<PauseMenu>();
            hud = new BuildHud(this, font);
            oldPosition = lens.transform.position;
            oldRotation = lens.transform.rotation;
            oldSize = lens.orthographicSize;
            oldOrthographic = lens.orthographic;
            ShopPage = 0;
            shelf.Refresh(System.Array.Empty<DeviceKind>(), 0, ShopGroup.All, false);
            BeginView(terrain);
        }

        internal void AttachWorkshop(LocalMultiplayer game, CourseTerrain terrain, CourseWorkshop edits)
        {
            Lab = new WorkshopControls(this, game, terrain, edits, hud);
            if (Room.RaceId == 1) Focus(28);
        }

        private bool Active => Lens && Room != null && Room.State == RoomState.Building &&
            (uint)Room.LocalSlot < Room.Players.Length && Local != null;

        // 다른 창에서 돌아오는 클릭이 장치 확정까지 겸하지 않게 한다.
        private void OnApplicationFocus(bool focused)
        {
            if (focused) focusFrame = Time.frameCount;
            else Lab?.HideCursor();
        }

        private void Update()
        {
            if (!Active) return;
            HasTarget = false;
            // 메뉴 닫기에 쓴 클릭이나 Esc로 배치가 확정·취소되지 않도록 한 프레임 더 막는다.
            if (MenuOwnsInput)
            {
                Lab?.HideCursor();
                if (ghost) ghost.gameObject.SetActive(false);
                return;
            }
            if (Local.Built && !Choosing) ClearPreview();
            if (Lab != null && Lab.HandleShortcuts()) return;
            if (!Application.isFocused)
            {
                Lab?.HideCursor();
                if (ghost) ghost.gameObject.SetActive(false);
                return;
            }

            Vector3 mouse = Input.mousePosition;
            bool inWorld = Lens.pixelRect.Contains(mouse) && !hud.OverControls(mouse);
            if (Lab?.SelectionHeld != true) MoveView(mouse, inWorld);
            if (Input.GetMouseButton(2) || Input.GetKeyDown(KeyCode.F))
            {
                Lab?.HideCursor();
                if (ghost) ghost.gameObject.SetActive(false);
                return;
            }
            if (!CanEdit) return;
            if (Lab != null && Lab.UseTool(inWorld, mouse, Time.frameCount != focusFrame)) return;
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                Cancel();
                return;
            }
            if (Room.CreditBuild && Input.GetKeyDown(KeyCode.Tab))
            {
                ClearPreview();
                return;
            }
            int key = Input.GetKeyDown(KeyCode.Alpha1) ? 0 : Input.GetKeyDown(KeyCode.Alpha2) ? 1 :
                Input.GetKeyDown(KeyCode.Alpha3) ? 2 : -1;
            if (Lab != null) key = -1;
            else if (Room.CreditBuild)
            {
                for (int i = 3; i < 9; ++i)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i)) key = i;
                if (Choosing && Input.GetKeyDown(KeyCode.LeftBracket)) TurnPage(-1);
                if (Choosing && Input.GetKeyDown(KeyCode.RightBracket)) TurnPage(1);
                // 필터를 바꾼 후에도 마우스와 숫자 키는 같은 목록을 사용한다.
                if (key >= 0) key = Shelf.Index(ShopPage, key);
            }
            if (key >= 0) Select(key);
            if (Choosing) return;
            bool rotating = Input.GetKeyDown(KeyCode.R);
            if (rotating) Rotate();
            // 변경한 카드나 방향은 먼저 한 프레임 보여 준 뒤에만 확정한다.
            if (inWorld) AimAt(Lens.ScreenPointToRay(mouse), key < 0 && !rotating &&
                Time.frameCount != focusFrame && Input.GetMouseButtonDown(0));
            else if (ghost) ghost.gameObject.SetActive(false);
        }

        public void Select(int index)
        {
            if (!CanEdit || selection == index || (uint)index >= Local.Cards.Length) return;
            if (Room.CreditBuild && RoomSession.DeviceCost(Local.Cards[index]) > Local.Credits)
            {
                hud.ShowNotice(BuildText.TooExpensive);
                return;
            }
            ClearPreview();
            hud.ClearNotice();
            selection = index;
            GetComponent<RaceAudio>()?.Select();
            Rotation = 0;
            ghost = SpawnPreview(false);
        }

        public void Rotate()
        {
            if (!CanEdit || Choosing) return;
            Rotation = (Rotation + 1) % 4;
            GetComponent<RaceAudio>()?.Rotate();
        }

        public void Cancel()
        {
            if (!CanEdit || Choosing) return;
            hud.ClearNotice();
            if (!PickingExit)
            {
                ClearPreview();
                return;
            }

            // 포털은 출구 선택에서 입구 선택으로 한 단계씩 되돌린다.
            Remove(ghost);
            ghost = entranceGhost;
            if (ghost) ghost.gameObject.SetActive(false);
            entranceGhost = null;
            PickingExit = false;
            HasTarget = false;
        }

        private DeviceView SpawnPreview(bool exit)
        {
            var preview = DeviceView.Spawn(Kind, Room.Spec(Kind), Room.LocalSlot, exit, true);
            if (preview) preview.gameObject.SetActive(false);
            return preview;
        }

        public bool AimAt(Ray ray, bool confirm)
        {
            if (!CanEdit || Choosing || ray.direction.y >= -.001f) { if (ghost) ghost.gameObject.SetActive(false); return false; }
            Vector3 point = GroundPoint(ray);
            if (DeviceShelf.NeedsGap(Kind))
                point = BridgePoint(ray, point);
            else if (Physics.Raycast(ray, out RaycastHit hit, Lens.farClipPlane, 1, QueryTriggerInteraction.Ignore))
                point = hit.point;
            return AimAt(point, confirm);
        }

        private CourseLayout bridgeSource;
        private readonly System.Collections.Generic.List<float> bridgeHeights = new System.Collections.Generic.List<float>();

        private Vector3 BridgePoint(Ray ray, Vector3 ground)
        {
            // 높은 피스톤 사이에서는 y=0 평면만 쓰면 클릭한 점과 한 칸 이상 어긋난다.
            // 근처 후보의 실제 높이에서 광선과 만나는 칸을 찾는다.
            if (Room.Layout?.IsCustom == true)
            {
                // 유효한 높이는 실제 상판과 인접한 두 상판의 중간값으로 제한된다.
                // 200m 전체를 매번 훑지 않고 코스가 바뀌었을 때만 내림차순으로 만든다.
                if (bridgeSource != Room.Layout)
                {
                    bridgeSource = Room.Layout;
                    BuildField.CollectBridgeHeights(bridgeSource, bridgeHeights);
                }
                foreach (float y in bridgeHeights)
                {
                    if (!Layers.Contains(y) || y >= ray.origin.y) continue;
                    float distance = (y - ray.origin.y) / ray.direction.y;
                    if (distance > Lens.farClipPlane) break;
                    var cell = Snap(ray.GetPoint(distance));
                    if (CheckPoint(cell, out var target, out _) && Mathf.Approximately(target.y, y)) return target;
                }
            }
            Vector3 center = Snap(ground);
            float half = BuildField.Grid * .5f;
            float nearest = float.PositiveInfinity;
            Vector3 result = ground;
            for (int x = -1; x <= 1; ++x)
            for (int z = -1; z <= 1; ++z)
            {
                Vector3 cell = center + new Vector3(x, 0, z) * BuildField.Grid;
                if (!CheckPoint(cell, out var candidate, out _)) continue;
                Vector3 delta = ray.GetPoint((candidate.y - ray.origin.y) / ray.direction.y) - candidate;
                if (Mathf.Abs(delta.x) > half || Mathf.Abs(delta.z) > half || delta.sqrMagnitude >= nearest)
                    continue;
                nearest = delta.sqrMagnitude;
                result = candidate;
            }
            return result;
        }

        private static Vector3 Snap(Vector3 point)
        {
            point.x = Mathf.Round(point.x / BuildField.Grid) * BuildField.Grid;
            point.z = Mathf.Round(point.z / BuildField.Grid) * BuildField.Grid;
            return point;
        }

        // 커서와 주변 격자 안내가 같은 방향, 왕복 거리, 포털 입구를 기준으로 검사한다.
        internal bool CheckPoint(Vector3 point, out Vector3 target, out string reason)
        {
            var start = PickingExit ? Entrance : point;
            float empty = Kind == DeviceKind.TeleportPortal ? float.NaN : 0;
            bool ok = Room.CanPlace(Kind, start.x, start.z, Rotation,
                PickingExit ? point.x : empty, PickingExit ? point.z : empty,
                out var placement, out reason, start.y, PickingExit ? point.y : 0);
            if (ok && !Layers.Contains(PickingExit ? placement.Exit.Y : placement.Position.Y))
            {
                ok = false;
                reason = "숨긴 층에는 설치할 수 없어요.";
            }
            target = ok ? PlayerMotor.ToUnity(PickingExit ? placement.Exit : placement.Position) : point;
            return ok;
        }

        public bool AimAt(Vector3 point, bool confirm)
        {
            if (!CanEdit || Choosing) return false;
            // 입구만 클릭한 상태에서는 아직 예약되지 않는다. 선점된 경우 출구를 계속 고르게 하지 않는다.
            if (PickingExit && !Room.CanPlace(Kind, Entrance.x, Entrance.z, Rotation, float.NaN, float.NaN,
                out _, out _, Entrance.y))
            {
                Cancel();
                hud.ShowNotice(BuildText.LostEntry);
                return false;
            }

            point = Snap(point);
            Valid = CheckPoint(point, out var target, out string reason);
            Reason = reason;
            HasTarget = true;
            Target = target;
            if (ghost)
            {
                if (!ghost.gameObject.activeSelf) ghost.gameObject.SetActive(true);
                ghost.Show(Target, Rotation * 90f, true, false, Valid);
            }
            if (entranceGhost) entranceGhost.Show(Entrance, Rotation * 90f, true, false, true);
            if (!Valid || !confirm) return Valid;
            hud.ClearNotice();
            if (Kind == DeviceKind.TeleportPortal && !PickingExit)
            {
                PickingExit = true;
                Entrance = Target;
                GetComponent<RaceAudio>()?.Select();
                entranceGhost = ghost;
                ghost = SpawnPreview(true);
                HasTarget = false;
                return true;
            }
            var start = PickingExit ? Entrance : Target;
            var previous = Lab != null ? Room.Layout.Clone() : null;
            Room.Place(Kind, start.x, start.z, Rotation, PickingExit ? Target.x : 0, PickingExit ? Target.z : 0, start.y, PickingExit ? Target.y : 0);
            if (previous != null && previous.Devices.Count < Room.Devices.Count)
            {
                Lab.Edits.Remember(previous);
                int repeat = selection;
                int rotation = Rotation;
                if (PickingExit)
                {
                    ClearPreview();
                    Select(repeat);
                    Rotation = rotation;
                }
                HasTarget = false;
            }
            // 승인 대기 중에는 이전 포털 입구와 잔상이 다음 구매에 이어지지 않게 한다.
            if (!Active || Local.Built || Room.CreditBuild) ClearPreview();
            return true;
        }

        private void LateUpdate()
        {
            if (CanEdit && Choosing && Lab == null) hud?.PrepareDisplay();
            else hud?.ReleaseDisplay();
        }

        private void OnGUI()
        {
            if (Active && !MenuOwnsInput) hud.Draw();
        }

        private static void Remove(DeviceView view)
        {
            if (!view) return;
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
        }

        internal void ClearPreview()
        {
            Remove(ghost);
            Remove(entranceGhost);
            ghost = entranceGhost = null;
            selection = -1;
            PickingExit = false;
            HasTarget = false;
        }

        private void OnDisable()
        {
            hud?.ReleaseDisplay();
            ClearPreview();
            Lab?.HideCursor();
            Lab = null;
            if (!Lens) return;
            ResetView();
            Lens.orthographic = oldOrthographic;
            Lens.orthographicSize = oldSize;
            Lens.transform.SetPositionAndRotation(oldPosition, oldRotation);
            Lens = null;
            Room = null;
        }
    }
}
