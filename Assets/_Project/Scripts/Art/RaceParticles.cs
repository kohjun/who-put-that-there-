using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 모든 효과가 하나의 동적 메시를 공유한다. 슬롯이 차면 가장 오래된 입자부터 재사용한다.
    internal sealed class RaceParticles
    {
        private struct Particle
        {
            public Vector3 Start, Velocity, Size;
            public float Life, Age, Gravity;
        }

        private const int Confetti = 80, Movement = 48;
        private const int Capacity = Confetti + Movement;
        private const int Corners = 6;
        private readonly Particle[] pool = new Particle[Capacity];
        private readonly Vector3[] vertices = new Vector3[Capacity * Corners];
        private readonly Vector3[] normals = new Vector3[Capacity * Corners];
        private readonly MeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly System.Random random = new System.Random(871);
        private int next, paper;
        private bool active;

        public RaceParticles(Transform parent, Material paint)
        {
            var go = new GameObject("RaceParticles");
            go.transform.SetParent(parent, false);
            renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            mesh = new Mesh { name = "WPTT_Paper" };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            // 팔면체의 세 축 비율을 바꾸어 먼지 방울과 납작한 색종이를 모두 그린다.
            Color[] colors = { Color.white, new Color(1, .77f, .07f), new Color(.04f, .96f, .83f), new Color(1, .20f, .46f) };
            int[] faces = { 0, 2, 4, 4, 2, 1, 1, 2, 5, 5, 2, 0, 4, 3, 0, 1, 3, 4, 5, 3, 1, 0, 3, 5 };
            mesh.subMeshCount = colors.Length;
            var materials = new Material[colors.Length];
            for (int c = 0; c < colors.Length; c++)
            {
                materials[c] = paint;
                var indices = new int[Capacity / colors.Length * faces.Length];
                for (int k = 0; k < indices.Length; k++)
                    indices[k] = (k / faces.Length * colors.Length + c) * Corners + faces[k % faces.Length];
                mesh.SetTriangles(indices, c);
            }
            renderer.sharedMaterials = materials;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < colors.Length; i++)
            {
                block.SetColor("_BaseColor", colors[i]);
                renderer.SetPropertyBlock(block, i);
            }
        }

        private float Sample(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private void Emit(Vector3 start, Vector3 velocity, Vector3 size, float life, float gravity, bool confetti = false)
        {
            // 이동과 기절 반응을 색종이로 덮어쓰지 않는다.
            int index = confetti ? Movement + paper : next;
            pool[index] = new Particle { Start = start, Velocity = velocity, Size = size, Life = life, Gravity = gravity };
            if (confetti) paper = (paper + 1) % Confetti;
            else next = (next + 1) % Movement;
            active = true;
        }

        public void Ring(Vector3 origin, int count, float force)
        {
            for (int i = 0; i < count; ++i)
            {
                float a = i * (Mathf.PI * 2 / count);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Emit(origin + dir * .27f + Vector3.up * .09f, (dir + Vector3.up * Sample(.4f, 1)) * force,
                    Vector3.one * Sample(.055f, .12f), Sample(.18f, .34f), 6f);
            }
        }

        // 약한 착지는 바닥을 스치는 작은 원, 강한 착지는 안쪽의 짧은 불꽃까지 두 겹으로 그린다.
        public void Touchdown(Vector3 feet, float strength)
        {
            if (strength <= 0) return;
            Ring(feet, VisualBudget.Economy ? 6 : 7 + Mathf.RoundToInt(9 * strength), 1.15f + strength * 1.85f);
            if (VisualBudget.Economy || strength < .48f) return;
            for (int i = 0; i < 8; i++)
            {
                var radial = Quaternion.Euler(0, 45 * i, 0) * Vector3.forward;
                Emit(feet + radial * .24f + Vector3.up * .08f,
                    radial * 2.9f + Vector3.up * (Sample(1.2f, 3.7f) * strength),
                    new Vector3(.036f, .18f, .051f), .235f, 11);
            }
        }

        public void Impact(Vector3 center, Vector3 push)
        {
            float power = Mathf.Clamp01(push.magnitude / 15);
            var dir = push.normalized;
            Ring(center - dir * .21f, VisualBudget.Economy ? 8 : 14, 2.2f + power * 1.84f);
            if (VisualBudget.Economy) return;
            // 파편은 충격을 받은 쪽으로 짧게 뻗고 본체와 갈라져 충돌 방향을 드러낸다.
            for (int i = 0; i < 8; i++)
            {
                var spread = new Vector3(Sample(-1.6f, 1.6f), Sample(.4f, 3.1f), Sample(-1.6f, 1.6f));
                Emit(center - dir * .27f, spread - dir * Sample(2.1f, 4.6f) * power,
                    new Vector3(.065f, .08f, .13f), Sample(.14f, .3f), 10);
            }
        }

        public void Trail(Vector3 feet, Vector3 back, bool diving)
        {
            Vector3 offset = Vector3.up * (diving ? .84f : .12f) + Vector3.Cross(back, Vector3.up) * Sample(-.32f, .32f);
            Emit(feet + back * .38f + offset, back * 1.5f + Vector3.up, Vector3.one * Sample(.06f, .13f), .24f, 3f);
        }

        public void Celebrate(Vector3 origin, int group = 1)
        {
            for (int i = 0; i < Confetti / Mathf.Max(1, group); i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                Vector3 velocity = new Vector3(-side * Sample(-2, 4), Sample(5, 10), Sample(-1, 3));
                Emit(origin + new Vector3(side * 1.9f, .4f, .6f), velocity, new Vector3(.08f, .16f, .023f),
                    Sample(1.1f, 2f), 10f, true);
            }
        }

        public void Tick(float dt)
        {
            if (!active) return;
            active = false;
            var local = renderer.transform.worldToLocalMatrix;
            for (int i = 0; i < Capacity; i++)
            {
                ref Particle p = ref pool[i];
                if (p.Life <= 0) continue;
                float t = p.Age += dt;
                int first = i * Corners;
                if (t >= p.Life)
                {
                    p.Life = 0;
                    System.Array.Clear(vertices, first, Corners);
                    continue;
                }

                active = true;
                var world = p.Start + p.Velocity * t + Vector3.down * (.5f * p.Gravity * t * t);
                float age = t / p.Life;
                // 축하 종이만 한 장씩 다른 박자로 날린다. 발밑 입자의 탄도와 수명은 유지한다.
                float flutter = 0;
                if (i >= Movement)
                {
                    flutter = Mathf.Sin((7 + i % 5) * t + i) * age;
                    world.x += flutter * .36f;
                    world.z += flutter * ((i & 1) == 0 ? .19f : -.19f);
                }
                var center = local.MultiplyPoint3x4(world);
                var size = p.Size * (1 - Mathf.SmoothStep(0, 1, 2 * age - 1));
                var spin = Quaternion.Euler(300 * t + i * 23 + 65 * flutter, 215 * t, i * 61 + 180 * t);
                Axis(first, center, spin * Vector3.right, size.x);
                Axis(first + 2, center, spin * Vector3.up, size.y);
                Axis(first + 4, center, spin * Vector3.forward, size.z);
            }
            renderer.enabled = active;
            if (!active) return;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        private void Axis(int index, Vector3 center, Vector3 normal, float radius)
        {
            vertices[index] = center + normal * radius;
            vertices[index + 1] = center - normal * radius;
            normals[index] = normal;
            normals[index + 1] = -normal;
        }

        public void Clear()
        {
            if (!active) return;
            active = false;
            System.Array.Clear(pool, 0, pool.Length);
            System.Array.Clear(vertices, 0, vertices.Length);
            if (renderer) renderer.enabled = false;
        }

        public void Dispose()
        {
            if (renderer) Object.Destroy(renderer.gameObject);
            if (mesh) Object.Destroy(mesh);
        }
    }
}
