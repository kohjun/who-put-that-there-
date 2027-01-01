using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 생성기가 만든 기본 큐브에 한해서만 런타임 메시와 도장을 바꾼다. BoxCollider와 원본은 유지한다.
    internal sealed class FactoryPanels : System.IDisposable
    {
        private readonly List<(MeshFilter filter, Mesh original, Mesh panel)> shapes = new();
        private readonly List<(MeshRenderer renderer, Material original, Material paint)> surfaces = new();
        private readonly Dictionary<Vector3, Mesh> moulds = new();
        private readonly Dictionary<Material, Material> trim = new();
        private readonly DeckCoating paint = new DeckCoating();
        private bool applied;

        internal FactoryPanels(Transform course)
        {
            foreach (var box in course.GetComponentsInChildren<BoxCollider>(true))
            {
                var deck = box.transform;
                if (deck.name != "Deck" || !Mathf.Approximately(deck.localScale.y, .68f) || !deck.parent) continue;
                var bumper = deck.parent.Find("Bumper");
                var frame = deck.parent.Find("Chassis");
                if (!bumper || !frame) continue;
                Panel(deck, true);
                Panel(bumper, false);
                Panel(frame, false);
            }
        }

        // 생성기에서 만든 원래 색과 광택인 경우에만 상판과 하부 사본을 칠한다.
        // 이름이 같아도 직접 수정한 재질과 에디터에서 고른 타일 색을 보존한다.
        internal static bool TryDye(Material source, out Color dye)
        {
            dye = default;
            if (source.shader.name != "Universal Render Pipeline/Lit" ||
                !Mathf.Approximately(source.GetFloat("_Smoothness"), .34f)) return false;
            string replacement = source.name switch
            {
                "Toy_FFF3D6" => "#25C3FF",
                "Toy_FFFDF3" => "#77E6FF",
                "Toy_80EBCB" => "#31F0B7",
                "Toy_89D9FF" => "#53BEFC",
                "Toy_FFCA36" => "#FFCE24",
                "Toy_23345A" => "#253584",
                "Toy_FF843E" => "#FF8333",
                "Toy_3188D9" => "#2466E6",
                "Toy_0CABA7" => "#00ADA9",
                _ => null
            };
            return replacement != null && ColorUtility.ToHtmlStringRGB(source.GetColor("_BaseColor")) == source.name.Substring(4)
                && ColorUtility.TryParseHtmlString(replacement, out dye);
        }

        private void Panel(Transform node, bool print)
        {
            var size = node.localScale;
            if (size.x < 1 || size.z < 1 || size.y < .2f || node.localRotation != Quaternion.identity ||
                !node.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh || filter.sharedMesh.name != "Cube" ||
                !node.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.sharedMaterial) return;
            var source = renderer.sharedMaterial;
            if (!source.name.StartsWith("Toy_", System.StringComparison.Ordinal) ||
                source.shader.name != "Universal Render Pipeline/Lit") return;
            var map = source.GetTexture("_BaseMap");
            if (map && map != Texture2D.whiteTexture) return;
            if (!moulds.TryGetValue(size, out var panel))
                moulds[size] = panel = new CourseTileMesh().FactoryPanel(size);
            shapes.Add((filter, filter.sharedMesh, panel));
            if (print) surfaces.Add((renderer, source, paint.Stamp(CourseTheme.Sky, source)));
            else if (TryDye(source, out var dye))
            {
                if (!trim.TryGetValue(source, out var copy))
                {
                    copy = new Material(source);
                    var vinyl = DeckCoating.Vinyl();
                    if (vinyl) copy.shader = vinyl;
                    copy.SetColor("_BaseColor", dye);
                    trim.Add(source, copy);
                }
                surfaces.Add((renderer, source, copy));
            }
        }

        internal void Apply(bool enable)
        {
            if (enable == applied) return;
            applied = enable;
            // 실행 중 다른 도구가 바꾼 재질이나 메시를 덮어쓰지 않는다.
            foreach (var item in shapes)
                if (item.filter && item.filter.sharedMesh == (enable ? item.original : item.panel))
                    item.filter.sharedMesh = enable ? item.panel : item.original;
            foreach (var item in surfaces)
                if (item.renderer && item.renderer.sharedMaterial == (enable ? item.original : item.paint))
                    item.renderer.sharedMaterial = enable ? item.paint : item.original;
        }

        public void Dispose()
        {
            Apply(false);
            paint.Dispose();
            foreach (var copy in trim.Values) Object.Destroy(copy);
            foreach (var mesh in moulds.Values) Object.Destroy(mesh);
        }
    }
}
