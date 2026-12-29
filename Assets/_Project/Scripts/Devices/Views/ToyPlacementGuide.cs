using UnityEngine;

namespace WhoPutThatThere
{
    // 설치 여부를 색과 모양으로 함께 알린다. 외곽은 본체의 설치 면적이며 이동식은 왕복 경로까지 표시한다.
    internal sealed class ToyPlacementGuide
    {
        private static Mesh solid, dashed, check, cross;
        private readonly MeshFilter outline, symbol;

        public ToyPlacementGuide(Transform root, DeviceKind kind, DeviceSpec spec)
        {
            float travel = kind == DeviceKind.MovingPlatform || kind == DeviceKind.MovingWall ? spec.Travel : 0;
            outline = Attach(root, "Footprint", new Vector3(0, .18f, travel * .5f));
            outline.transform.localScale = new Vector3(spec.Width, 1, spec.Depth + travel);
            symbol = Attach(root, "BuildMark", new Vector3(0, .18f, -spec.Depth * .5f - .38f));
        }

        public void Show(bool valid)
        {
            if (valid)
            {
                if (!solid) solid = Frame(1);
                if (!check) check = Symbol(true);
                outline.sharedMesh = solid;
                symbol.sharedMesh = check;
            }
            else
            {
                if (!dashed) dashed = Frame(8);
                if (!cross) cross = Symbol(false);
                outline.sharedMesh = dashed;
                symbol.sharedMesh = cross;
            }
        }

        private static MeshFilter Attach(Transform parent, string name, Vector3 position)
        {
            var part = new GameObject(name) { layer = parent.gameObject.layer };
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            var filter = part.AddComponent<MeshFilter>();
            part.AddComponent<MeshRenderer>();
            return filter;
        }

        private static Mesh Frame(int count)
        {
            var m = new ToyMould();
            float length = count == 1 ? 1 : .65f / count;
            for (int i = 0; i < count; i++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float offset = (i + .5f) / count - .5f;
                m.Box(0, new Vector3(.5f * sign, 0, offset), new Vector3(.031f, .025f, length));
                m.Box(0, new Vector3(offset, 0, .5f * sign), new Vector3(length, .025f, .031f));
            }
            return m.Finish(count == 1 ? "Solid" : "Dashed");
        }

        private static Mesh Symbol(bool valid)
        {
            var m = new ToyMould();
            if (valid)
            {
                m.Stripe(0, new Vector3(-.28f, 0, .04f), new Vector3(-.09f, 0, -.167f), .129f, .03f);
                m.Stripe(0, new Vector3(-.172f, 0, -.169f), new Vector3(.258f, 0, .213f), .129f, .03f);
            }
            else
            {
                for (int s = -1; s <= 1; s += 2)
                    m.Box(0, Vector3.zero, new Vector3(.134f, .03f, .61f), new Vector3(0, 45 * s, 0));
            }
            return m.Finish(valid ? "Check" : "Cross");
        }
    }
}
