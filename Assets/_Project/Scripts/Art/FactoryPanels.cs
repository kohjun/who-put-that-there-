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
            foreach (var mesh in moulds.Values) Object.Destroy(mesh);
        }
    }
}
