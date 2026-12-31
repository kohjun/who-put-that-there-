using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 원경 마스코트의 동작이 들어 있는 메시와 도료를 그대로 공유한다.
    // 보이는 고리와 장식은 지면·카메라·장치 설치 레이캐스트에 들어가지 않는다.
    internal sealed class CheerDisplay : System.IDisposable
    {
        private readonly SignalMesh surface;
        private readonly MeshFilter figure;
        private readonly MeshRenderer paint;
        private static readonly Color32 Ink = new Color32(24, 48, 87, 255);
        private static readonly Color32 Gold = new Color32(255, 192, 32, 255);
        private static readonly Color32 Aqua = new Color32(44, 233, 195, 255);
        private static readonly Color32 Rest = new Color32(140, 166, 181, 255);
        private int drawn = int.MinValue, previousStart;
        private Vector3 center;
        private Quaternion face;
        private bool economical;

        internal CheerDisplay(Transform parent)
        {
            surface = new SignalMesh(parent, 192, "CheerPad");
            var toy = new GameObject("CheerMascot");
            toy.transform.SetParent(parent, false);
            figure = toy.AddComponent<MeshFilter>();
            paint = toy.AddComponent<MeshRenderer>();
            paint.shadowCastingMode = ShadowCastingMode.Off;
            paint.enabled = false;
        }

        internal void Hide()
        {
            if (!paint || !paint.enabled) return;
            paint.enabled = false;
            surface.Hide();
            drawn = int.MinValue;
        }

        internal void Show(CourseSkyline district, Transform spawn, Transform eye, int start, int tick)
        {
            var here = CheerPad.Center(spawn);
            var toward = here - eye.position;
            bool cheap = VisualBudget.Economy;
            float reach = cheap ? 26 : 47;
            if (toward.sqrMagnitude > reach * reach || Vector3.Dot(toward, eye.forward) < -3.5f ||
                !district.Mascot || !district.Root.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }

            bool changed = figure.sharedMesh != district.Mascot || paint.sharedMaterial != district.Paint;
            if (changed)
            {
                figure.sharedMesh = district.Mascot;
                paint.sharedMaterial = district.Paint;
            }
            // 한 모양에 맞춰 둔 계수를 다른 코스에 그대로 쓰면 얼굴 높이가 서로 달라진다.
            var bounds = figure.sharedMesh.bounds;
            float size = 2.3f / Mathf.Max(1, Mathf.Max(bounds.size.x, bounds.size.y));
            int frame = cheap ? tick / 2 : tick;
            if (!changed && drawn == frame && previousStart == start && center == here &&
                face == spawn.rotation && economical == cheap) return;

            center = here;
            face = spawn.rotation;
            previousStart = start;
            drawn = frame;
            economical = cheap;
            paint.enabled = true;
            float time = tick / (float)RoomSession.TickRate;
            bool active = CheerClock.Active(start, tick);
            bool ready = CheerClock.Available(start, tick);
            float age = active ? (tick - start) / (float)RoomSession.TickRate : 0;
            float jump = active ? Mathf.Abs(Mathf.Sin(age * Mathf.PI * 2)) : 0;
            float roll = Mathf.Sin(time * 3.2f) * (active ? 17 : 6);
            // 마스코트는 발판 바로 옆에서 뛰어 후속 주자의 시선을 가리지 않는다.
            Vector3 where = new Vector3(1.92f, 1.61f + .12f * Mathf.Sin(time * 3.3f) + jump * .85f, .84f);
            var q = face * Quaternion.Euler(4 - 15 * jump, 211 + 8 * Mathf.Sin(time * 2), roll);
            figure.transform.SetPositionAndRotation(center + face * where - q * (size * bounds.center), q);
            figure.transform.localScale = Vector3.one * size;

            surface.Begin(eye);
            int count = cheap ? 16 : 32;
            Color32 hue = active ? Aqua : ready ? Gold : Rest;
            float radius = CheerPad.Radius;
            for (int i = 0; i < count; ++i)
            {
                Vector3 a = SignalMesh.Radial(360f * i / count);
                Vector3 b = SignalMesh.Radial(360f * (i + 1) / count);
                Band(a, b, radius, radius, .045f, .135f, Ink);
                Band(a, b, radius, 1.34f, .135f, .18f, hue);
                Band(a, b, 1.34f, 0, .18f, .18f, Ink);
                float phase = (tick - start) / (float)CheerClock.Recharge;
                if (ready || i < phase * count || active)
                    Band(a, b, 1.21f, 1.10f, .19f, .19f, Color.white);
                if (active)
                {
                    float wave = Mathf.Repeat(age * 1.48f, 1);
                    float r = radius + wave * 2.3f;
                    Band(a, b, r, r + .16f * (1 - wave), .052f, .052f, Aqua);
                }
            }
            for (int i = -1; i <= 1; i += 2)
            {
                for (int j = 0; j < 2; ++j)
                {
                    float z = .81f - .65f * j;
                    var tint = j == 0 ? hue : (Color32)Color.white;
                    surface.Face(P(0,z), P(i * .77f, z - .41f), P(i * .77f, z - .77f), P(0,z - .36f), tint);
                }
                if (!active) continue;
                // 응원 방향으로 솟는 색종이. 틱이 같은 화면에서는 순서도 같다.
                for (int j = 0; j < (cheap ? 4 : 10); ++j)
                {
                    float u = Mathf.Repeat(age * .97f + j * .313f, 1);
                    Vector3 p = center + face * new Vector3(i * (1.26f + .65f * u),
                        .16f + (2.1f + j % 3 * .37f) * 4 * u * (1 - u), 5 * u + j % 3);
                    Vector3 delta = face * (Quaternion.AngleAxis(j * 72 + u * 640, Vector3.forward) * Vector3.up) * .13f;
                    surface.Stroke(p, p + delta, .08f, j % 2 == 0 ? Aqua : Gold);
                }
            }
            surface.Submit();
        }

        private Vector3 P(float x, float z) => center + face * new Vector3(x, .202f, z);

        private void Band(Vector3 a, Vector3 b, float outer, float inner, float y, float z, Color tint)
        {
            Vector3 low = center + Vector3.up * y;
            Vector3 high = center + Vector3.up * z;
            surface.Face(low + a * outer, low + b * outer, high + b * inner, high + a * inner, tint);
        }

        public void Dispose()
        {
            surface.Dispose();
            if (figure) Object.Destroy(figure.gameObject);
        }
    }
}
