using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 사용자 편집은 플레이 중에만 적용한다. 기존 씬과 프리팹의 활성 상태 및 판정 참조를 복구한다.
    public sealed class CourseTerrain : IDisposable
    {
        private sealed class Piece
        {
            public readonly Transform Root;
            public readonly MeshFilter Filter;
            public readonly MeshRenderer Renderer;
            public readonly BoxCollider Floor;
            private MeshRenderer rotor;
            private Bounds pickBounds;
            private bool isBarrier;
            public CourseTile Tile { get; private set; }
            private Material[] shown;

            public KineticDeck Mechanism { get; private set; }
            public MapTrapModel Trap { get; private set; }

            public void ClearMechanism()
            {
                Mechanism?.Dispose();
                Mechanism = null;
            }

            public Piece(Transform parent, bool solid)
            {
                var obj = new GameObject(solid ? "Tile" : "Preview");
                Root = obj.transform;
                Root.SetParent(parent, false);
                Filter = obj.AddComponent<MeshFilter>();
                Renderer = obj.AddComponent<MeshRenderer>();
                if (solid)
                {
                    var deck = new GameObject("Surface");
                    deck.transform.SetParent(Root, false);
                    Floor = deck.AddComponent<BoxCollider>();
                }
                else
                {
                    Renderer.shadowCastingMode = ShadowCastingMode.Off;
                    Renderer.receiveShadows = false;
                }
            }

            public void Show(CourseTile tile, Mesh mesh, Mesh blades, Material[] palette, MapTrapModel.Kit kit)
            {
                if (Mechanism != null && (Tile.Kind != tile.Kind || Tile.Rotation != tile.Rotation))
                    ClearMechanism();
                if (Floor && tile.IsKinetic && Mechanism == null) Mechanism = new KineticDeck(Root, tile);
                Renderer.enabled = !Floor || !tile.IsKinetic || tile.Kind == TileKind.Train;
                if (Filter.sharedMesh != mesh)
                {
                    Filter.sharedMesh = mesh;
                    pickBounds = mesh.bounds;
                    if (Floor)
                    {
                        Floor.enabled = !tile.IsDecoration && !tile.IsKinetic;
                        if (tile.IsKinetic)
                            pickBounds = new Bounds(Vector3.down * .4f, new Vector3(tile.Breadth, .8f, tile.Length));
                        // 윗면 중심과 두 끝을 메시와 일치시킨다. 계단도 발끝이 걸리지 않는 연속 경사를 쓴다.
                        isBarrier = tile.IsBarrier;
                        float run = tile.Length;
                        float angle = -Mathf.Atan2(tile.Rise, run) * Mathf.Rad2Deg;
                        Floor.transform.SetLocalPositionAndRotation(Vector3.up * (tile.Rise * .5f), Quaternion.Euler(angle, 0, 0));
                        float thickness = isBarrier ? tile.BarrierHeight : .68f;
                        Floor.size = new Vector3(tile.LocalWidth, thickness, Mathf.Sqrt(run * run + tile.Rise * tile.Rise));
                        Floor.center = Vector3.up * (thickness * (isBarrier ? .5f : -.5f));
                    }
                    if (blades)
                    {
                        if (!rotor)
                        {
                            var wheel = new GameObject("Rotor");
                            wheel.transform.SetParent(Root, false);
                            wheel.transform.localPosition = CourseTileMesh.Hub;
                            wheel.AddComponent<MeshFilter>().sharedMesh = blades;
                            rotor = wheel.AddComponent<MeshRenderer>();
                            rotor.shadowCastingMode = Renderer.shadowCastingMode;
                            rotor.receiveShadows = Renderer.receiveShadows;
                        }
                        pickBounds.Encapsulate(new Bounds(CourseTileMesh.Hub, new Vector3(1.85f, 1.85f, .5f)));
                    }
                    if (rotor) rotor.gameObject.SetActive(blades != null);
                }
                // 함정의 표시와 설치 미리보기가 같은 모형을 공유한다. 장식용 반경은 지형 선택 범위를 넓히지 않는다.
                if (tile.IsTrap)
                {
                    Trap ??= new MapTrapModel(Root);
                    Trap.Show(kit, tile.Kind, Floor ? null : palette[0]);
                    pickBounds = new Bounds(Vector3.up * .65f, new Vector3(2, 1.3f, 2));
                }
                else Trap?.Hide();
                if (shown != palette)
                {
                    Renderer.sharedMaterials = palette;
                    shown = palette;
                }
                if (blades) rotor.sharedMaterials = palette;
                Tile = tile;
                Root.SetLocalPositionAndRotation(new Vector3(tile.X, tile.Height + (Floor ? 0 : .05f), tile.Z),
                    Quaternion.Euler(0, tile.Rotation * 90, 0));
                if (!Root.gameObject.activeSelf) Root.gameObject.SetActive(true);
            }

            public void Spin(Quaternion angle) => rotor.transform.localRotation = angle;

            // 장식은 물리 레이어를 점유하지 않는다. 선택할 때만 로컬 메시의 범위를 검사한다.
            public bool Hit(Ray ray, bool groundOnly, ref float distance)
            {
                if (Floor.enabled)
                {
                    if (groundOnly && isBarrier || !Floor.Raycast(ray, out var hit, distance)) return false;
                    distance = hit.distance;
                    return true;
                }
                if (groundOnly) return false;
                var local = new Ray(Root.InverseTransformPoint(ray.origin), Root.InverseTransformDirection(ray.direction));
                if (!pickBounds.IntersectRay(local, out float at) || at >= distance) return false;
                distance = at;
                return true;
            }
        }

        private readonly RaceCourse course;
        private readonly List<GameObject> hidden = new List<GameObject>();
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<KineticDeck> machines = new List<KineticDeck>();
        private readonly List<MapTrapModel> traps = new List<MapTrapModel>();
        private MapTrapModel.Kit trapKit;
        private readonly List<Piece> spinners = new List<Piece>();
        private Mesh blades;
        private CourseTheme theme;
        private readonly Dictionary<(CourseTheme, TileKind, byte), Mesh> meshes = new();
        private readonly Dictionary<(CourseTheme, int), Material[]> themedPaint = new();
        private readonly Dictionary<TileKind, Material[]> colors = new Dictionary<TileKind, Material[]>();
        private readonly List<Material> paints = new List<Material>();
        private readonly DeckCoating coating = new DeckCoating();
        private Transform root, originalSpawn, spawn;
        private BoxCollider originalGoal, goal;
        private Piece preview;
        private Material[] allowed, blocked;
        private readonly Material[][] tint = new Material[8][];
        private LayerFilter layers = new LayerFilter(float.PositiveInfinity);
        private bool? previewValid;
        private CourseTile previewTile;
        private int activeCount;

        public CourseTerrain(RaceCourse course) => this.course = course;

        public void Apply(CourseLayout layout)
        {
            HidePreview();
            if (layout == null || !layout.IsCustom)
            {
                Restore();
                return;
            }

            if (!root) Initialize();
            if (!root.gameObject.activeSelf)
            {
                originalSpawn = course.Spawn;
                originalGoal = course.Goal;
                foreach (Transform child in course.transform)
                {
                    // 원경은 빌드 카메라 진입/복귀에 맞춰 SkyFactoryMotion에서 별도로 관리한다.
                    if (!child.gameObject.activeSelf || child.name == "07_Horizon" || child.name == "CourseSkyline") continue;
                    hidden.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
                root.gameObject.SetActive(true);
                course.Configure(spawn, goal);
            }

            // 같은 프레임의 놓기와 되돌리기 사이에도 이전 콜라이더가 남지 않도록 풀을 재사용한다.
            course.Terrain = this;
            spinners.Clear();
            machines.Clear();
            traps.Clear();
            bool reskin = theme != layout.Theme;
            theme = layout.Theme;
            if (reskin) previewValid = null;
            bool changed = activeCount != layout.Tiles.Count;
            for (int i = 0; i < layout.Tiles.Count; i++)
            {
                var tile = layout.Tiles[i];
                if (i == pieces.Count) pieces.Add(new Piece(root, true));
                var piece = pieces[i];
                if (tile.Kind == TileKind.Pinwheel) spinners.Add(piece);
                // 장치만 편집하거나 일부 조각만 바뀌었으면 나머지 메시와 물리 변환을 건드리지 않는다.
                if (!reskin && i < activeCount && piece.Tile.Equals(tile))
                {
                    if (piece.Mechanism != null) machines.Add(piece.Mechanism);
                    if (tile.IsTrap) traps.Add(piece.Trap);
                    continue;
                }
                changed = true;
                piece.Show(tile, MeshFor(tile), RotorFor(tile.Kind), PaletteFor(tile), KitFor(tile));
                if (tile.IsTrap) traps.Add(piece.Trap);
                if (piece.Mechanism != null) machines.Add(piece.Mechanism);
                if (!layers.Contains(tile.Height)) piece.Root.gameObject.SetActive(false);
                if (tile.Kind == TileKind.Start)
                    spawn.SetLocalPositionAndRotation(new Vector3(tile.X, tile.Height + .12f, tile.Z),
                        Quaternion.Euler(0, 90 * tile.Rotation, 0));
                if (tile.Kind == TileKind.Finish)
                    goal.transform.SetLocalPositionAndRotation(new Vector3(tile.X, tile.Height, tile.Z),
                        Quaternion.Euler(0, 90 * tile.Rotation, 0));
            }
            for (int i = layout.Tiles.Count; i < activeCount; i++)
            {
                pieces[i].ClearMechanism();
                pieces[i].Root.gameObject.SetActive(false);
            }
            activeCount = layout.Tiles.Count;
            if (changed) Physics.SyncTransforms();
        }

        private Mesh RotorFor(TileKind kind)
        {
            if (kind != TileKind.Pinwheel) return null;
            if (!blades) blades = new CourseTileMesh().MakeRotor();
            return blades;
        }

        internal Transform RiderFrame(Vector3 point, out Vector3 foot)
        {
            foreach (var machine in machines)
            {
                var display = machine.RiderFrame(point, out foot);
                if (display) return display;
            }
            foot = default;
            return null;
        }

        internal bool MoveSurfaces(int tick)
        {
            foreach (var machine in machines) machine.SetTick(tick);
            return machines.Count != 0;
        }

        internal void PresentSurfaces(int tick, float fraction)
        {
            foreach (var machine in machines) machine.Present(tick, fraction);
            foreach (var trap in traps) trap.Present(tick, fraction);
        }

        internal void Animate(float time)
        {
            if (spinners.Count == 0) return;
            var spin = Quaternion.Euler(0, 0, time * -104f);
            foreach (var piece in spinners) piece.Spin(spin);
        }

        // 위층을 가리면 조준용 광선도 같은 층만 맞아야 한다. 주행 시작 시 전체를 복구한다.
        public void SetCeiling(float maxHeight, bool currentOnly = false)
        {
            var next = new LayerFilter(maxHeight, currentOnly);
            if (layers.SameAs(next)) return;
            layers = next;
            bool changed = false;
            for (int i = 0; i < activeCount; ++i)
            {
                var piece = pieces[i];
                bool visible = layers.Contains(piece.Tile.Height);
                if (visible == piece.Root.gameObject.activeSelf) continue;
                piece.Root.gameObject.SetActive(visible);
                changed = true;
            }
            if (changed) Physics.SyncTransforms();
        }

        public int Pick(Ray ray, bool groundOnly = false, float maxHeight = float.PositiveInfinity)
        {
            int index = -1;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < activeCount; ++i)
            {
                var piece = pieces[i];
                if (piece.Tile.Height <= maxHeight && layers.Contains(piece.Tile.Height) && piece.Root.gameObject.activeSelf &&
                    piece.Hit(ray, groundOnly, ref distance)) index = i;
            }
            return index;
        }

        public void Preview(CourseTile tile, bool valid)
        {
            if (!root || !root.gameObject.activeSelf) return;
            preview ??= new Piece(root, false);
            if (valid == previewValid && tile.Equals(previewTile) && preview.Root.gameObject.activeSelf) return;
            previewValid = valid;
            previewTile = tile;
            preview.Show(tile, MeshFor(tile), RotorFor(tile.Kind), valid ? allowed : blocked, KitFor(tile));
        }

        private MapTrapModel.Kit KitFor(CourseTile tile) =>
            tile.IsTrap ? (trapKit ??= new MapTrapModel.Kit()) : null;

        public void HidePreview()
        {
            if (preview != null && preview.Root) preview.Root.gameObject.SetActive(false);
        }

        public void Restore()
        {
            if (course && course.Terrain == this) course.Terrain = null;
            machines.Clear();
            traps.Clear();
            for (int i = 0; i < activeCount; i++) pieces[i].ClearMechanism();
            layers = new LayerFilter(float.PositiveInfinity);
            if (!root || !root.gameObject.activeSelf) return;
            HidePreview();
            root.gameObject.SetActive(false);
            course.Configure(originalSpawn, originalGoal);
            foreach (var obj in hidden) if (obj) obj.SetActive(true);
            hidden.Clear();
            spinners.Clear();
            for (int i = 0; i < activeCount; ++i) pieces[i].Root.gameObject.SetActive(false);
            activeCount = 0;
            Physics.SyncTransforms();
        }

        private void Initialize()
        {
            root = new GameObject("CourseWorkshop").transform;
            root.gameObject.SetActive(false);
            root.SetParent(course.transform, false);
            spawn = new GameObject("Spawn").transform;
            spawn.SetParent(root, false);
            goal = new GameObject("Finish").AddComponent<BoxCollider>();
            goal.transform.SetParent(root, false);
            goal.size = new Vector3(CourseLayout.GateSize, 5, 2);
            goal.center = Vector3.up * (goal.size.y * .5f);
            goal.isTrigger = true;

            var ink = Paint(35, 52, 90);
            var white = Paint(255, 253, 243);
            var cream = Paint(255, 243, 214);
            var gold = Paint(255, 202, 54);
            var mint = Paint(128, 235, 203);
            var teal = Paint(12, 171, 167);
            var sky = Paint(137, 217, 255);
            var blue = Paint(49, 136, 217);
            var orange = Paint(255, 132, 62);
            var red = Paint(246, 85, 88);
            colors[TileKind.Plaza] = new[] { cream, teal, ink, gold };
            colors[TileKind.Deck] = new[] { mint, teal, ink, white };
            colors[TileKind.Bridge] = new[] { sky, blue, ink, red };
            colors[TileKind.Step] = new[] { gold, orange, ink, white };
            colors[TileKind.Start] = new[] { white, orange, ink, teal };
            colors[TileKind.Finish] = new[] { mint, red, ink, white };

            var violet = Paint(164, 134, 248);
            colors[TileKind.Ramp] = new[] { mint, teal, ink, white };
            colors[TileKind.Stairs] = new[] { cream, blue, ink, gold };
            colors[TileKind.Truss] = new[] { sky, blue, ink, orange };
            colors[TileKind.Piston] = new[] { gold, orange, ink, cream };
            colors[TileKind.Flag] = new[] { red, white, ink, gold };
            colors[TileKind.Sign] = new[] { gold, ink, ink, white };
            colors[TileKind.Pinwheel] = new[] { mint, red, ink, gold };
            colors[TileKind.Balloon] = new[] { violet, orange, ink, cream };
            colors[TileKind.Wall] = new[] { sky, blue, ink, white };
            colors[TileKind.Railing] = new[] { gold, orange, ink, white };
            colors[TileKind.Train] = new[] { sky, gold, ink, white };
            colors[TileKind.Rotor] = colors[TileKind.Tower] = colors[TileKind.Train];
            colors[TileKind.Checkpoint] = new[] { mint, teal, ink, white };
            colors[TileKind.Taffy] = colors[TileKind.Popcorn] = new[] { cream, red, ink, gold };
            colors[TileKind.ClockLock] = colors[TileKind.Vortex] = new[] { gold, orange, ink, cream };
            colors[TileKind.Bubble] = new[] { sky, teal, ink, white };
            colors[TileKind.Neon] = new[] { violet, sky, ink, mint };
            colors[TileKind.Jet] = colors[TileKind.Switch] = new[] { white, blue, ink, gold };
            colors[TileKind.Magnet] = colors[TileKind.Wreck] = new[] { red, gold, ink, white };
            colors[TileKind.Downdraft] = new[] { mint, violet, ink, white };
            colors[TileKind.Geyser] = new[] { orange, red, ink, gold };

            // 색을 바꾸더라도 틈과 진행 표식에는 명암차를 남긴다. 팔레트별 배열과 머티리얼을 공유한다.
            tint[1] = new[] { mint, teal, ink, white };
            tint[2] = new[] { sky, blue, ink, white };
            tint[3] = new[] { gold, orange, ink, white };
            tint[4] = new[] { orange, red, ink, white };
            tint[5] = new[] { red, ink, ink, gold };
            tint[6] = new[] { violet, blue, ink, white };
            tint[7] = new[] { white, teal, ink, gold };

            var sample = DeviceDefinition.Load(DeviceKind.IceFloor);
            var good = sample && sample.Prefab ? sample.Prefab.PreviewMaterial(true) : mint;
            var bad = sample && sample.Prefab ? sample.Prefab.PreviewMaterial(false) : red;
            allowed = new[] { good, good, good, good };
            blocked = new[] { bad, bad, bad, bad };
        }

        private Mesh MeshFor(CourseTile tile)
        {
            // 로컬 모양이 같으면 회전·높이·좌표에 관계없이 메시 한 벌을 공유한다.
            var style = tile.IsProp ? CourseTheme.Sky : theme;
            var key = (style, tile.Kind, tile.SizeCode);
            if (!meshes.TryGetValue(key, out var mesh))
            {
                tile.Rotation = tile.X = tile.Z = tile.Height = 0;
                meshes[key] = mesh = new CourseTileMesh().Make(tile, style);
            }
            return mesh;
        }

        // 기본 배경과 표지판·체크포인트의 색상 규칙은 그대로 유지한다.
        private Material[] PaletteFor(CourseTile tile)
        {
            var source = BasePalette(tile);
            return tile.IsProp || tile.IsKinetic ? source : coating.Stamp(theme, source);
        }

        private Material[] BasePalette(CourseTile tile)
        {
            if (theme == CourseTheme.Sky || tile.IsProp)
                return tile.Tint == 0 ? colors[tile.Kind] : tint[tile.Tint];
            var key = (theme, tile.Tint);
            if (themedPaint.TryGetValue(key, out var materials)) return materials;
            if (!themedPaint.TryGetValue((theme, 0), out var basePaint))
                themedPaint[(theme, 0)] = basePaint = CreatePalette();
            if (tile.Tint == 0) return basePaint;
            // 색상 도구로 칠하는 윗판과 배경 고유의 구조재를 분리한다.
            return themedPaint[key] = new[] { tint[tile.Tint][0], basePaint[1], basePaint[2], basePaint[3] };
        }

        private Material[] CreatePalette()
        {
            var (top, rim, frame, mark) = theme switch
            {
                CourseTheme.Candy     => (0xFFCE82, 0xF24A80, 0x904237, 0xFFF3DB),
                CourseTheme.Clockwork => (0xF8CE6A, 0xE38B28, 0x28385C, 0xFFF6CA),
                CourseTheme.Bubble    => (0x87F6E6, 0xFF6B58, 0x165590, 0xFCFFED),
                CourseTheme.Midnight  => (0x6563AD, 0xFF55BA, 0x1E2052, 0x52FFF5),
                CourseTheme.Express   => (0xBDE4F5, 0x2864CF, 0x10284A, 0xFFD044),
                _                     => (0x90A4AE, 0xCA552E, 0x332B3E, 0xFFCB37)
            };
            bool night = theme == CourseTheme.Midnight;
            var edge = Coat(rim, night);
            var body = Coat(frame);
            if (theme == CourseTheme.Clockwork || theme == CourseTheme.Scrap)
            {
                edge.SetFloat("_Metallic", .34f);
                edge.SetFloat("_Smoothness", .53f);
                body.SetFloat("_Metallic", .17f);
            }
            return new[] { Coat(top), edge, body, Coat(mark, night) };
        }

        private Material Coat(int rgb, bool lit = false)
        {
            var material = Paint((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            if (lit)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.GetColor("_BaseColor") * .58f);
            }
            return material;
        }

        private Material Paint(byte r, byte g, byte b)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", new Color32(r, g, b, 255));
            material.SetFloat("_Smoothness", .36f);
            paints.Add(material);
            return material;
        }

        public void Dispose()
        {
            Restore();
            if (root) Object.Destroy(root.gameObject);
            if (blades) Object.Destroy(blades);
            trapKit?.Dispose();
            foreach (var mesh in meshes.Values) Object.Destroy(mesh);
            coating.Dispose();
            foreach (var material in paints) Object.Destroy(material);
        }
    }
}
