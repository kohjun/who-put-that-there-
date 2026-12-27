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

            public Piece(Transform parent, bool solid)
            {
                var obj = new GameObject(solid ? "Tile" : "Preview");
                Root = obj.transform;
                Root.SetParent(parent, false);
                Filter = obj.AddComponent<MeshFilter>();
                Renderer = obj.AddComponent<MeshRenderer>();
                if (solid) Floor = obj.AddComponent<BoxCollider>();
                else
                {
                    Renderer.shadowCastingMode = ShadowCastingMode.Off;
                    Renderer.receiveShadows = false;
                }
            }

            public void Show(CourseTile tile, Mesh mesh, Material[] palette)
            {
                if (Filter.sharedMesh != mesh)
                {
                    Filter.sharedMesh = mesh;
                    if (Floor)
                    {
                        // 충돌체도 로컬 좌표 기준이므로 회전 전 크기를 사용한다.
                        var shape = new CourseTile { Kind = tile.Kind };
                        Floor.size = new Vector3(shape.Width, .68f, shape.Depth);
                        Floor.center = Vector3.down * .34f;
                        Renderer.sharedMaterials = palette;
                    }
                }
                Root.SetLocalPositionAndRotation(new Vector3(tile.X, tile.Height + (Floor ? 0 : .05f), tile.Z),
                    Quaternion.Euler(0, tile.Rotation * 90, 0));
                if (!Root.gameObject.activeSelf) Root.gameObject.SetActive(true);
            }
        }

        private readonly RaceCourse course;
        private readonly List<GameObject> hidden = new List<GameObject>();
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly Dictionary<TileKind, Mesh> meshes = new Dictionary<TileKind, Mesh>();
        private readonly Dictionary<TileKind, Material[]> colors = new Dictionary<TileKind, Material[]>();
        private readonly List<Material> paints = new List<Material>();
        private Transform root, originalSpawn, spawn;
        private BoxCollider originalGoal, goal;
        private Piece preview;
        private Material[] allowed, blocked;
        private bool? previewValid;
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
                    if (!child.gameObject.activeSelf || child.name == "07_Horizon") continue;
                    hidden.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
                root.gameObject.SetActive(true);
                course.Configure(spawn, goal);
            }

            // 같은 프레임의 놓기와 되돌리기 사이에도 이전 콜라이더가 남지 않도록 풀을 재사용한다.
            for (int i = 0; i < layout.Tiles.Count; i++)
            {
                var tile = layout.Tiles[i];
                if (i == pieces.Count) pieces.Add(new Piece(root, true));
                pieces[i].Show(tile, MeshFor(tile.Kind), colors[tile.Kind]);
                if (tile.Kind == TileKind.Start) spawn.localPosition = new Vector3(tile.X, .12f, tile.Z);
                if (tile.Kind == TileKind.Finish) goal.transform.localPosition = new Vector3(tile.X, 0, tile.Z);
            }
            for (int i = layout.Tiles.Count; i < activeCount; i++) pieces[i].Root.gameObject.SetActive(false);
            activeCount = layout.Tiles.Count;
            Physics.SyncTransforms();
        }

        public int Pick(Ray ray)
        {
            int index = -1;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < activeCount; ++i)
            {
                if (!pieces[i].Floor.Raycast(ray, out var hit, distance)) continue;
                distance = hit.distance;
                index = i;
            }
            return index;
        }

        public void Preview(CourseTile tile, bool valid)
        {
            if (!root || !root.gameObject.activeSelf) return;
            preview ??= new Piece(root, false);
            if (valid != previewValid)
            {
                preview.Renderer.sharedMaterials = valid ? allowed : blocked;
                previewValid = valid;
            }
            preview.Show(tile, MeshFor(tile.Kind), null);
        }

        public void HidePreview()
        {
            if (preview != null && preview.Root) preview.Root.gameObject.SetActive(false);
        }

        public void Restore()
        {
            if (!root || !root.gameObject.activeSelf) return;
            HidePreview();
            root.gameObject.SetActive(false);
            course.Configure(originalSpawn, originalGoal);
            foreach (var obj in hidden) if (obj) obj.SetActive(true);
            hidden.Clear();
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

            var sample = DeviceDefinition.Load(DeviceKind.IceFloor);
            var good = sample && sample.Prefab ? sample.Prefab.PreviewMaterial(true) : mint;
            var bad = sample && sample.Prefab ? sample.Prefab.PreviewMaterial(false) : red;
            allowed = new[] { good, good, good, good };
            blocked = new[] { bad, bad, bad, bad };
        }

        private Mesh MeshFor(TileKind kind)
        {
            if (!meshes.TryGetValue(kind, out var mesh))
                meshes[kind] = mesh = new CourseTileMesh().Make(kind);
            return mesh;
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
            foreach (var mesh in meshes.Values) Object.Destroy(mesh);
            foreach (var material in paints) Object.Destroy(material);
        }
    }
}
