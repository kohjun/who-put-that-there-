using UnityEngine;

namespace WhoPutThatThere
{
    // 설치 전용 로컬 시점. 게임 캐릭터나 전송되는 이동 입력에는 관여하지 않는다.
    public sealed partial class BuildController
    {
        [SerializeField, Min(1)] private float flightSpeed = 18f;
        [SerializeField, Range(.2f, 6f)] private float lookSpeed = 2f;
        private CourseTerrain buildTerrain;
        private float previousFar, previousNear, tilt;
        private Vector3 velocity;
        private enum LayerMode { All, UpTo, Single }
        private LayerMode layerMode;
        private int slice;
        private LayerFilter appliedLayers = new LayerFilter(float.PositiveInfinity);
        internal bool Flying => Lens && !Lens.orthographic;
        internal float Ceiling => layerMode != LayerMode.All && Custom ? LayerHeight : float.PositiveInfinity;
        internal bool SingleLayer => layerMode == LayerMode.Single && Custom;
        internal LayerFilter Layers => new LayerFilter(Ceiling, SingleLayer);
        internal int LayerHeight => Lab?.Height ?? slice;
        private bool Custom => Room.Layout?.IsCustom == true;

        private void BeginView(CourseTerrain terrain)
        {
            buildTerrain = terrain;
            previousFar = Lens.farClipPlane;
            previousNear = Lens.nearClipPlane;
            Lens.farClipPlane = Mathf.Max(1600, previousFar);
            Lens.nearClipPlane = .08f;
            Lens.orthographic = true;
            tilt = pitch;
            layerMode = LayerMode.All;
            slice = 0;
            Focus(55, !Custom);
            if (Room.CreditBuild) ToggleFlight();
        }

        private void ResetView()
        {
            Lens.farClipPlane = previousFar;
            Lens.nearClipPlane = previousNear;
            buildTerrain?.SetCeiling(float.PositiveInfinity);
            buildTerrain = null;
            appliedLayers = new LayerFilter(float.PositiveInfinity);
            velocity = Vector3.zero;
        }

        internal void RefreshLayers(bool force = false)
        {
            var current = Layers;
            if (!current.SameAs(appliedLayers))
            {
                appliedLayers = current;
                HasTarget = false;
                if (ghost) ghost.gameObject.SetActive(false);
                if (entranceGhost) entranceGhost.gameObject.SetActive(current.Contains(Entrance.y));
                Lab?.FilterSelection(current);
            }
            else if (!force) return;
            buildTerrain?.SetCeiling(current.Ceiling, current.Single);
        }

        internal void ToggleLayers(bool single = false)
        {
            if (!Custom) return;
            var mode = single ? LayerMode.Single : LayerMode.UpTo;
            layerMode = layerMode == mode ? LayerMode.All : mode;
            RefreshLayers();
        }

        internal Vector3 ViewCenter => GroundPoint(Lens.ViewportPointToRay(new Vector3(.5f, .5f, 0)));

        internal void FocusLayer(int height, CourseLayers.Level level)
        {
            float x = (level.Left + level.Right) * .5f;
            float z = (level.Near + level.Far) * .5f;
            float size = Mathf.Max((level.Right - level.Left) / Lens.aspect, level.Far - level.Near) * .75f;
            CenterView(new Vector3(x, height, z), Mathf.Clamp(size + 4, 12, 450));
        }

        internal void Focus(float z, bool overview = false)
        {
            var center = new Vector3(-3, 0, z);
            float extent = overview ? 76 : 27;
            float heading = 0;
            if (Custom)
            {
                Bounds box = default;
                bool first = true;
                foreach (var t in Room.Layout.Tiles)
                {
                    var at = new Vector3(t.X, t.Height, t.Z);
                    if (t.Kind == TileKind.Start)
                    {
                        slice = t.Height;
                        if (!overview && Lab != null) Lab.AdjustHeight(slice - Lab.Height);
                        heading = t.Rotation * 90;
                        center = at + Quaternion.Euler(0, heading, 0) * Vector3.forward * 12;
                    }
                    if (first) box = new Bounds(at, Vector3.zero);
                    first = false;
                    box.Encapsulate(at);
                }
                if (overview && !first)
                {
                    center = box.center;
                    heading = 0;
                    extent = Mathf.Max(box.extents.x, box.extents.z + box.extents.y * .55f) + 16;
                    layerMode = LayerMode.All;
                    RefreshLayers();
                }
            }
            CenterView(center, extent, heading);
        }

        internal void CenterView(Vector3 point, float size, float heading = 0)
        {
            Lens.orthographic = true;
            velocity = Vector3.zero;
            pivot = point;
            yaw = heading;
            zoom = size;
            tilt = pitch;
            ApplyView();
        }

        internal void ToggleFlight()
        {
            velocity = Vector3.zero;
            if (Lens.orthographic)
            {
                Lens.orthographic = false;
                tilt = Mathf.Clamp(tilt, 25, 60);
                var rot = Quaternion.Euler(tilt, yaw, 0);
                Lens.transform.SetPositionAndRotation(pivot - rot * Vector3.forward * Mathf.Clamp(zoom * .75f, 10, 52), rot);
            }
            else
            {
                var ray = Lens.ViewportPointToRay(new Vector3(.5f, .5f, 0));
                var at = Physics.Raycast(ray, out var hit, 90, 1, QueryTriggerInteraction.Ignore) ?
                    hit.point : ray.GetPoint(20);
                CenterView(at, 18, yaw);
            }
        }

        private void MoveView(Vector3 mouse, bool inWorld)
        {
            if (Input.GetKeyDown(KeyCode.F)) { ToggleFlight(); return; }
            if (Input.GetKeyDown(KeyCode.Home)) { Focus(20); return; }
            if (Input.GetKeyDown(KeyCode.End)) { Focus(55, true); return; }
            if (Custom && Input.GetKeyDown(KeyCode.H)) ToggleLayers();
            if (Custom && Input.GetKeyDown(KeyCode.J)) ToggleLayers(true);
            if (Custom && Lab == null)
            {
                int step = Input.GetKey(KeyCode.LeftShift) ? 10 : 1;
                if (Input.GetKeyDown(KeyCode.PageUp)) slice = Mathf.Min(CourseLayout.MaxHeight, slice + step);
                if (Input.GetKeyDown(KeyCode.PageDown)) slice = Mathf.Max(CourseLayout.MinHeight, slice - step);
                RefreshLayers();
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, .06f);
            yaw = Mathf.Repeat(yaw + Axis(KeyCode.E, KeyCode.Q) * turnSpeed * dt, 360);
            if (Input.GetMouseButton(2))
            {
                yaw += Input.GetAxisRaw("Mouse X") * lookSpeed;
                tilt = Mathf.Clamp(tilt - Input.GetAxisRaw("Mouse Y") * lookSpeed, Flying ? -80 : 15, 89);
            }
            var move = new Vector3(Axis(KeyCode.D, KeyCode.A), Axis(KeyCode.Space, KeyCode.Z), Axis(KeyCode.W, KeyCode.S));
            float wheel = inWorld && !(Choosing && Lab == null && CanEdit) ? Input.mouseScrollDelta.y : 0;
            Fly(move, wheel, Input.GetKey(KeyCode.LeftShift), dt, mouse);
        }

        internal void Fly(Vector3 input, float wheel, bool fast, float dt, Vector3 cursor)
        {
            var rot = Quaternion.Euler(tilt, yaw, 0);
            float speed = (fast ? 3f : 1f) * (Flying ? flightSpeed : panSpeed * zoom);
            var forward = Flying ? rot : Quaternion.Euler(0, yaw, 0);
            Vector3 delta = forward * new Vector3(input.x, 0, input.z) + Vector3.up * input.y;
            velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude(delta, 1) * speed, 1 - Mathf.Exp(-16 * dt));
            if (Flying)
            {
                var at = Lens.transform.position + velocity * dt + rot * Vector3.forward * (wheel * 3);
                at.x = Mathf.Clamp(at.x, Custom ? CourseLayout.MinX - 40 : -75, Custom ? CourseLayout.MaxX + 40 : 75);
                at.z = Mathf.Clamp(at.z, Custom ? CourseLayout.MinZ - 40 : -70, Custom ? CourseLayout.MaxZ + 40 : 185);
                at.y = Mathf.Clamp(at.y, CourseLayout.MinHeight - 2, CourseLayout.MaxHeight + 110);
                Lens.transform.SetPositionAndRotation(at, rot);
                return;
            }
            pivot += velocity * dt;
            ApplyView();
            if (wheel == 0) return;
            Vector3 before = GroundPoint(Lens.ScreenPointToRay(cursor));
            zoom = Mathf.Clamp(zoom * Mathf.Pow(.85f, wheel), 4f, Custom ? 450 : 95);
            ApplyView();
            pivot += before - GroundPoint(Lens.ScreenPointToRay(cursor));
            ApplyView();
        }

        private static int Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

        private void ApplyView()
        {
            pivot.x = Mathf.Clamp(pivot.x, Custom ? CourseLayout.MinX : BuildField.Left, Custom ? CourseLayout.MaxX : BuildField.Right);
            pivot.z = Mathf.Clamp(pivot.z, Custom ? CourseLayout.MinZ : BuildField.NearZ, Custom ? CourseLayout.MaxZ : BuildField.FarZ);
            pivot.y = Mathf.Clamp(pivot.y, CourseLayout.MinHeight, CourseLayout.MaxHeight);
            var rotation = Quaternion.Euler(tilt, yaw, 0);
            Lens.orthographicSize = zoom;
            Lens.transform.SetPositionAndRotation(pivot - rotation * Vector3.forward * ((Custom ? 275 : 35) + zoom), rotation);
        }

        private Vector3 GroundPoint(Ray ray)
        {
            if (ray.direction.y >= -.001f) return pivot;
            float distance = ((Custom ? LayerHeight : 0) - ray.origin.y) / ray.direction.y;
            return ray.GetPoint(Mathf.Clamp(distance, 0, Lens.farClipPlane));
        }
    }
}
