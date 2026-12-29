using UnityEngine;

namespace WhoPutThatThere
{
    // 로컬 카메라와 미리보기만 담당한다. 장치의 생성 여부는 호스트가 결정한다.
    [DisallowMultipleComponent]
    public sealed class BuildController : MonoBehaviour
    {
        private static readonly Plane BuildPlane = new Plane(Vector3.up, Vector3.zero);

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

        public void Configure(RoomSession room, Camera lens, Font font)
        {
            Room = room;
            Lens = lens;
            hud = new BuildHud(this, font);
            oldPosition = lens.transform.position;
            oldRotation = lens.transform.rotation;
            oldSize = lens.orthographicSize;
            oldOrthographic = lens.orthographic;
            lens.orthographic = true;
            ApplyView();
        }

        internal void AttachWorkshop(LocalMultiplayer game, CourseTerrain terrain, CourseWorkshop edits)
        {
            Lab = new WorkshopControls(this, game, terrain, edits, hud);
            if (Room.RaceId == 1) Focus(28);
        }

        internal void Focus(float z, bool overview = false)
        {
            pivot = new Vector3(-3, 0, z);
            yaw = 0;
            zoom = overview ? 76 : 27;
            ApplyView();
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
                if (Input.GetKeyDown(KeyCode.Alpha0)) key = 9;
                if (Input.GetKeyDown(KeyCode.Minus)) key = 10;
                if (Input.GetKeyDown(KeyCode.Equals)) key = 11;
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

        private void MoveView(Vector3 mouse, bool inWorld)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            yaw = Mathf.Repeat(yaw + Axis(KeyCode.E, KeyCode.Q) * turnSpeed * dt, 360);
            var move = new Vector3(Axis(KeyCode.D, KeyCode.A), 0, Axis(KeyCode.W, KeyCode.S));
            pivot += Quaternion.Euler(0, yaw, 0) * move.normalized * (panSpeed * zoom * dt);
            ApplyView();

            float wheel = inWorld ? Input.mouseScrollDelta.y : 0;
            if (wheel == 0) return;
            // 커서가 가리키던 맵 지점을 고정하고 확대한다.
            Vector3 before = GroundPoint(Lens.ScreenPointToRay(mouse));
            zoom = Mathf.Clamp(zoom * Mathf.Pow(.85f, wheel), 7f, 78f);
            ApplyView();
            pivot += before - GroundPoint(Lens.ScreenPointToRay(mouse));
            ApplyView();
        }

        private static int Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

        private void ApplyView()
        {
            pivot.x = Mathf.Clamp(pivot.x, BuildField.Left, BuildField.Right);
            pivot.z = Mathf.Clamp(pivot.z, BuildField.NearZ, BuildField.FarZ);
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            Lens.orthographicSize = zoom;
            Lens.transform.SetPositionAndRotation(pivot + rotation * Vector3.back * (35 + zoom), rotation);
        }

        private static Vector3 GroundPoint(Ray ray)
        {
            BuildPlane.Raycast(ray, out float distance);
            return ray.GetPoint(distance);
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
            Rotation = 0;
            ghost = SpawnPreview(false);
        }

        public void Rotate()
        {
            if (!CanEdit || Choosing) return;
            Rotation = (Rotation + 1) % 4;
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
            if (!CanEdit || Choosing || ray.direction.y >= 0) return false;
            Vector3 point = GroundPoint(ray);
            if (Kind == DeviceKind.MovingPlatform || Kind == DeviceKind.FakeFloor)
                point = BridgePoint(ray, point);
            else if (Physics.Raycast(ray, out RaycastHit hit, Lens.farClipPlane, 1, QueryTriggerInteraction.Ignore))
                point = hit.point;
            return AimAt(point, confirm);
        }

        private Vector3 BridgePoint(Ray ray, Vector3 ground)
        {
            // 높은 피스톤 사이에서는 y=0 평면만 쓰면 클릭한 점과 한 칸 이상 어긋난다.
            // 근처 후보의 실제 높이에서 광선과 만나는 칸을 찾는다.
            if (Room.Layout?.IsCustom == true)
            {
                // 단차가 큰 사용자 코스에서 실제 지지면 높이의 0.5 m 단위 교점부터 검사한다.
                for (float y = CourseLayout.MaxHeight; y >= CourseLayout.MinHeight; y -= .5f)
                {
                    var cell = Snap(ray.GetPoint((y - ray.origin.y) / ray.direction.y));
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
                out var placement, out reason);
            target = ok ? PlayerMotor.ToUnity(PickingExit ? placement.Exit : placement.Position) : point;
            return ok;
        }

        public bool AimAt(Vector3 point, bool confirm)
        {
            if (!CanEdit || Choosing) return false;
            // 입구만 클릭한 상태에서는 아직 예약되지 않는다. 선점된 경우 출구를 계속 고르게 하지 않는다.
            if (PickingExit && !Room.CanPlace(Kind, Entrance.x, Entrance.z, Rotation, float.NaN, float.NaN,
                out _, out _))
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
                entranceGhost = ghost;
                ghost = SpawnPreview(true);
                HasTarget = false;
                return true;
            }
            var start = PickingExit ? Entrance : Target;
            var previous = Lab != null ? Room.Layout.Clone() : null;
            Room.Place(Kind, start.x, start.z, Rotation, PickingExit ? Target.x : 0, PickingExit ? Target.z : 0);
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

        private void OnGUI()
        {
            if (Active) hud.Draw();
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
            ClearPreview();
            Lab?.HideCursor();
            Lab = null;
            if (!Lens) return;
            Lens.orthographic = oldOrthographic;
            Lens.orthographicSize = oldSize;
            Lens.transform.SetPositionAndRotation(oldPosition, oldRotation);
            Lens = null;
            Room = null;
        }
    }
}
