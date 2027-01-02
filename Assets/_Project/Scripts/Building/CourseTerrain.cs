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
            public MeshRenderer Rotor => rotor;
            private MeshRenderer rotor;
            private MeshCollider surface;
            private Bounds pickBounds;
            private bool isBarrier;
            public CourseTile Tile { get; private set; }
            public byte Pattern;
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

            public void Show(CourseTile tile, (Mesh model, Mesh surface) pair, Mesh blades, Material[] palette, MapTrapModel.Kit kit)
            {
                var mesh = pair.model;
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
                        Floor.enabled = !tile.IsDecoration && !tile.IsKinetic && !tile.IsShaped;
                        if (tile.IsShaped)
                        {
                            if (!surface) surface = Root.gameObject.AddComponent<MeshCollider>();
                            surface.sharedMesh = pair.surface;
                            surface.enabled = true;
                        }
                        else if (surface)
                        {
                            surface.enabled = false;
                            surface.sharedMesh = null;
                        }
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
                if (Tile.IsShaped)
                {
                    if (!surface.Raycast(ray, out var contact, distance)) return false;
                    distance = contact.distance;
                    return true;
                }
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
        private TrapFootShade contacts;
        internal List<Renderer> Decorations { get; } = new();
        private readonly List<Piece> spinners = new List<Piece>();
        private Mesh blades;
        private CourseTheme theme;
        private CourseProfile profile;
        private readonly CourseSeams seams = new();
        private readonly Dictionary<(CourseTheme, CourseProfile, TileKind, byte, byte, byte), (Mesh model, Mesh surface)> meshes = new();
        private readonly Dictionary<(CourseTheme, CourseProfile, int), Material[]> themedPaint = new();
        private readonly Dictionary<TileKind, Material[]> colors = new Dictionary<TileKind, Material[]>();
        private readonly List<Material> paints = new List<Material>();
        private readonly DeckCoating coating = new DeckCoating();
        private Transform root, originalSpawn, spawn;
        private BoxCollider originalGoal, goal;
        private Piece preview;
        private Material[] allowed, blocked;
        private Shader vinyl;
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
                Restore(layout?.HiddenRibbons ?? 0);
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
                    if (!child.gameObject.activeSelf || child.name == "07_Horizon" || child.name == "CourseSkyline" ||
                        child.name == "BubbleHarbor" || child.name == "StartingDock" || child.name == "ThroughHall") continue;
                    hidden.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
                root.gameObject.SetActive(true);
                course.Configure(spawn, goal);
            }

            // 같은 프레임의 놓기와 되돌리기 사이에도 이전 콜라이더가 남지 않도록 풀을 재사용한다.
            course.Terrain = this;
            Decorations.Clear();
            spinners.Clear();
            machines.Clear();
            traps.Clear();
            var next = ProfileFor(layout);
            bool reskin = theme != layout.Theme || profile != next;
            theme = layout.Theme;
            profile = next;
            if (reskin) previewValid = null;
            seams.Index(layout);
            bool changed = activeCount != layout.Tiles.Count;
            for (int i = 0; i < layout.Tiles.Count; i++)
            {
                var tile = layout.Tiles[i];
                if (i == pieces.Count) pieces.Add(new Piece(root, true));
                var piece = pieces[i];
                if (tile.Kind == TileKind.Pinwheel) spinners.Add(piece);
                if (tile.Kind is >= TileKind.Flag and <= TileKind.Balloon) Decorations.Add(piece.Renderer);
                // 장치만 편집하거나 일부 조각만 바뀌었으면 나머지 메시와 물리 변환을 건드리지 않는다.
                var pattern = seams.Mould(tile);
                if (!reskin && i < activeCount && piece.Tile.Equals(tile) && piece.Pattern == pattern)
                {
                    if (piece.Mechanism != null) machines.Add(piece.Mechanism);
                    if (tile.IsTrap) traps.Add(piece.Trap);
                    continue;
                }
                changed = true;
                piece.Pattern = pattern;
                piece.Show(tile, MeshFor(tile, pattern), RotorFor(tile.Kind), PaletteFor(tile), KitFor(tile));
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
            // 회전 날개는 Show에서 처음 만들어진다. 비활성으로 재활용하는 부품은 등록하지 않는다.
            foreach (var piece in spinners) if (piece.Rotor) Decorations.Add(piece.Rotor);
            if (changed && traps.Count > 0) contacts ??= new TrapFootShade(root);
            if (changed) contacts?.Refresh(traps);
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

        internal bool MoveSurfaces(int tick, LandmarkClock clock = default)
        {
            foreach (var machine in machines) machine.SetTick(tick, clock);
            return machines.Count != 0;
        }

        internal void PresentSurfaces(int tick, float fraction, LandmarkClock clock = default)
        {
            foreach (var machine in machines) machine.Present(tick, fraction, clock);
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
            if (changed)
            {
                contacts?.Refresh(traps);
                Physics.SyncTransforms();
            }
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
            preview.Show(tile, MeshFor(tile, seams.Mould(tile)), RotorFor(tile.Kind), valid ? allowed : blocked, KitFor(tile));
        }

        private MapTrapModel.Kit KitFor(CourseTile tile) =>
            tile.IsTrap ? (trapKit ??= new MapTrapModel.Kit()) : null;

        public void HidePreview()
        {
            if (preview != null && preview.Root) preview.Root.gameObject.SetActive(false);
        }

        public void Restore() => Restore(0);

        private void Restore(int hiddenRibbons)
        {
            if (course) course.Ribbons?.SetHidden(hiddenRibbons);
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
            Decorations.Clear();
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
            vinyl = DeckCoating.Vinyl();

            // 같은 색 번호를 에디터, 기본 코스와 변형 코스에서 공유한다.
            var ink = Coat(0x253584);
            var white = Coat(TintColor(CourseTheme.Sky, 7));
            var cream = Coat(0xFFEDAE);
            var gold = Coat(TintColor(CourseTheme.Sky, 3));
            var mint = Coat(TintColor(CourseTheme.Sky, 1));
            var teal = Coat(0x00ADA9);
            var sky = Coat(TintColor(CourseTheme.Sky, 2));
            var blue = Coat(0x2466E6);
            var orange = Coat(TintColor(CourseTheme.Sky, 4));
            var red = Coat(TintColor(CourseTheme.Sky, 5));
            var violet = Coat(TintColor(CourseTheme.Sky, 6));
            colors[TileKind.Plaza] = new[] { sky, teal, ink, white };
            colors[TileKind.Deck] = new[] { mint, teal, ink, white };
            colors[TileKind.Bridge] = new[] { sky, blue, ink, gold };
            colors[TileKind.Step] = new[] { gold, orange, ink, white };
            colors[TileKind.RoundIsland] = colors[TileKind.Deck];
            colors[TileKind.Spiral] = colors[TileKind.Plaza];
            colors[TileKind.Curve] = colors[TileKind.Bridge];
            colors[TileKind.Start] = new[] { sky, orange, ink, white };
            colors[TileKind.Finish] = new[] { mint, red, ink, white };

            colors[TileKind.Ramp] = new[] { mint, teal, ink, white };
            colors[TileKind.Stairs] = new[] { sky, blue, ink, white };
            colors[TileKind.Truss] = new[] { sky, blue, ink, gold };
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

        // 저장 이름이나 슬롯 번호와 무관하게 코스의 높이차와 실제 기계로 조형을 고른다.
        // 별도 바이트를 보내지 않아도 복사한 맵과 클라이언트의 장식이 같다.
        internal static CourseProfile ProfileFor(CourseLayout layout) => LandmarkRule.ProfileFor(layout);

        // 드래그와 실행 취소로 조합이 계속 늘어도 풀과 미리보기가 참조하는 메시만 남긴다.
        private void TrimCache()
        {
            var held = new HashSet<Mesh>();
            foreach (var piece in pieces) held.Add(piece.Filter.sharedMesh);
            if (preview != null) held.Add(preview.Filter.sharedMesh);
            foreach (var key in new List<(CourseTheme, CourseProfile, TileKind, byte, byte, byte)>(meshes.Keys))
            {
                var entry = meshes[key];
                if (held.Contains(entry.model)) continue;
                meshes.Remove(key);
                Release(entry);
            }
        }

        private static void Release((Mesh model, Mesh surface) pair)
        {
            if (pair.surface) Object.Destroy(pair.surface);
            Object.Destroy(pair.model);
        }

        private (Mesh model, Mesh surface) MeshFor(CourseTile tile, byte pattern)
        {
            // 이음 방향과 금형까지 같으면 회전·높이·좌표에 관계없이 메시 한 벌을 공유한다.
            bool plain = tile.IsProp && tile.Kind != TileKind.Checkpoint;
            var style = plain ? CourseTheme.Sky : theme;
            var trim = plain || tile.IsKinetic ? CourseProfile.Standard : profile;
            var key = (style, trim, tile.Kind, tile.SizeCode, tile.ShapeCode, tile.IsShaped ? (byte)0 : pattern);
            if (!meshes.TryGetValue(key, out var mesh))
            {
                tile.Rotation = tile.X = tile.Z = tile.Height = 0;
                if (meshes.Count >= 256) TrimCache();
                // 곡선과 섬의 충돌체는 기존 정점과 삼각형 순서를 그대로 쓴다.
                // 렌더러와 설치 미리보기만 같은 외피를 참조하며 두 메시의 수명은 같다.
                var original = new CourseTileMesh().Make(tile, style, trim, pattern);
                meshes[key] = mesh = tile.IsShaped
                    ? (new CourseTileMesh().MakeShell(tile, style, trim), original)
                    : (original, null);
            }
            return mesh;
        }

        // 기본 배경과 표지판·체크포인트의 색상 규칙은 그대로 유지한다.
        private Material[] PaletteFor(CourseTile tile)
        {
            var source = BasePalette(tile);
            return tile.IsProp || tile.IsKinetic ? source : coating.Stamp(theme, source, profile);
        }

        private Material[] BasePalette(CourseTile tile)
        {
            if (theme == CourseTheme.Sky || tile.IsProp)
                return tile.Tint == 0 ? colors[tile.Kind] : tint[tile.Tint];
            var key = (theme, profile, tile.Tint);
            if (themedPaint.TryGetValue(key, out var materials)) return materials;
            if (!themedPaint.TryGetValue((theme, profile, 0), out var basePaint))
                themedPaint[(theme, profile, 0)] = basePaint = CreatePalette();
            if (tile.Tint == 0) return basePaint;
            // 색상 도구로 칠하는 윗판과 배경 고유의 구조재를 분리한다.
            var top = Coat(TintColor(theme, tile.Tint));
            return themedPaint[key] = new[] { top, basePaint[1], basePaint[2], basePaint[3] };
        }

        // 에디터의 일곱 가지 색상 순서를 유지한 채 해안 코스용 안료만 교체한다.
        internal static int BuoyColor(int tint) => tint switch
        {
            1 => 0x24E7BD, 2 => 0x36BBFF, 3 => 0xFFD231, 4 => 0xFF9035,
            5 => 0xFF436B, 6 => 0xA970FF, 7 => 0xFFEFA2, _ => 0x12BEFA
        };

        // 같은 테마의 도전·기계 코스로 바꿔도 사용자가 선택한 색은 변하지 않는다.
        // 야간은 따뜻한 색을, 화로는 민트와 하늘색을 밝게 보정해 배경에서 분리한다.
        internal static int TintColor(CourseTheme theme, int tint) => theme switch
        {
            CourseTheme.Bubble => BuoyColor(tint),
            CourseTheme.Candy => tint switch
            {
                1 => 0x42EBC9, 2 => 0x5DCBFF, 3 => 0xFFE15C, 4 => 0xFF9562,
                5 => 0xFF528B, 6 => 0xBC83FF, _ => 0xFFFAE6
            },
            CourseTheme.Clockwork => tint switch
            {
                1 => 0x2DE4AE, 2 => 0x58CCFF, 3 => 0xFFD335, 4 => 0xFF9C2D,
                5 => 0xFF6264, 6 => 0xA98BFF, _ => 0xFFF9DC
            },
            CourseTheme.Midnight => tint switch
            {
                1 => 0x26F4CD, 2 => 0x4BB7FF, 3 => 0xFFDA49, 4 => 0xFF9464,
                5 => 0xFF6F9F, 6 => 0x9D79FF, _ => 0xE6F3FF
            },
            CourseTheme.Express => tint switch
            {
                1 => 0x37ECC5, 2 => 0x38BBFF, 3 => 0xFFCE29, 4 => 0xFF8B31,
                5 => 0xFF5D6B, 6 => 0xA786FF, _ => 0xDCF8FF
            },
            CourseTheme.Scrap => tint switch
            {
                1 => 0x24EABB, 2 => 0x44C9FF, 3 => 0xFFDA34, 4 => 0xFF9835,
                5 => 0xFF5667, 6 => 0xAB83FF, _ => 0xE8FAFF
            },
            _ => tint switch
            {
                1 => 0x31F0B7, 2 => 0x25C3FF, 3 => 0xFFCE24, 4 => 0xFF8333,
                5 => 0xFF465E, 6 => 0xA470FF, _ => 0xFFFDF3
            }
        };

        private Material[] CreatePalette()
        {
            var (top, rim, frame, mark) = theme switch
            {
                CourseTheme.Candy when profile == CourseProfile.Sprint => (0xFF93CB, 0x8847EA, 0x492B9D, 0xFFF374),
                CourseTheme.Candy     => (0xFF9CC4, 0xFC357D, 0x922864, 0xFFFEF2),
                CourseTheme.Clockwork when profile == CourseProfile.Ascent => (0x57CEFF, 0xFF6271, 0x4A389B, 0xFFF48D),
                CourseTheme.Clockwork when profile == CourseProfile.Transit => (0x4AE3CD, 0x1179BD, 0x213D85, 0xFFF26D),
                CourseTheme.Clockwork => (0xFFD136, 0xF57925, 0x343789, 0xFFFFF0),
                CourseTheme.Bubble    => (BuoyColor(0), 0xFF5489, 0x4741BD, 0xFFFEF3),
                CourseTheme.Midnight when profile == CourseProfile.Transit => (0x5599F9, 0xFF656F, 0x232878, 0xFFEA5A),
                CourseTheme.Midnight  => (0x9C84FD, 0xEF349A, 0x372781, 0x55F4E6),
                CourseTheme.Express when profile == CourseProfile.Transit => (0x7BDDFB, 0xFB3F55, 0x254C9D, 0xFFDE33),
                CourseTheme.Express   => (0x39C2FF, 0x255FE1, 0x28398C, 0xFFDF33),
                CourseTheme.Scrap when profile == CourseProfile.Descent => (0xFFD748, 0xFB4E35, 0x5A2966, 0xFFFFBD),
                _                     => (0x4DE6CC, 0xFF6F36, 0x45367C, 0xFFEF63)
            };
            bool night = theme == CourseTheme.Midnight;
            bool furnace = theme == CourseTheme.Scrap && profile == CourseProfile.Descent;
            var edge = Coat(rim, night || furnace);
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
            var material = new Material(vinyl ? vinyl : Shader.Find("Universal Render Pipeline/Lit"));
            var dye = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            material.SetColor("_BaseColor", dye);
            material.SetFloat("_Smoothness", .36f);
            if (lit)
            {
                if (!vinyl) material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.GetColor("_BaseColor") * .24f);
            }
            paints.Add(material);
            return material;
        }

        public void Dispose()
        {
            Restore();
            if (root) Object.Destroy(root.gameObject);
            if (blades) Object.Destroy(blades);
            contacts?.Dispose();
            trapKit?.Dispose();
            foreach (var mesh in meshes.Values) Release(mesh);
            coating.Dispose();
            foreach (var material in paints) Object.Destroy(material);
        }
    }
}
