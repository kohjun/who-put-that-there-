using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 두 등부표의 배기구에서 올라오는 작은 비눗방울. 양쪽을 한 메시로 묶는다.
    // 출발대를 옮기거나 부표 자리에 발판을 놓으면 연출도 함께 숨긴다.
    internal sealed class HarborFoam : System.IDisposable
    {
        private static readonly int Seconds = Shader.PropertyToID("_Seconds");
        private readonly GameObject node;
        private readonly Material film;
        private readonly Mesh mesh;

        internal static HarborFoam Create(Transform parent, Vector3 left, Vector3 right)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var shader = Resources.Load<Shader>("Factory/HarborFoam");
            return shader && shader.isSupported ? new HarborFoam(parent, left, right, shader) : null;
        }

        private HarborFoam(Transform parent, Vector3 left, Vector3 right, Shader shader)
        {
            node = new GameObject("HarborFoam") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            node.transform.SetParent(parent, false);
            film = new Material(shader);
            const int count = 10;
            var origins = new Vector3[4 * count];
            var corners = new Vector4[origins.Length];
            var faces = new int[6 * count];
            for (int i = 0; i < count; i++)
            {
                int k = i * 4;
                float seed = i * .2f + (i >= count / 2 ? .12f : 0);
                float radius = (i % 5) switch { 0 => .48f, 1 => .18f, 2 => .29f, 3 => .13f, _ => .21f };
                for (int j = 0; j < 4; j++)
                {
                    origins[k + j] = i < count / 2 ? left : right;
                    corners[k + j] = new Vector4(j == 0 || j == 3 ? -1 : 1, j < 2 ? -1 : 1, seed, radius);
                }
                int first = 6 * i;
                faces[first] = k;
                faces[first + 1] = faces[first + 3] = k + 1;
                faces[first + 2] = faces[first + 5] = k + 3;
                faces[first + 4] = k + 2;
            }
            mesh = new Mesh { name = "HarborFoam", vertices = origins };
            mesh.SetUVs(0, corners);
            mesh.triangles = faces;
            // GPU에서 가로 1.4m, 위로 6.8m까지 이동하는 정점도 가시 범위에 넣는다.
            var area = new Bounds(left, Vector3.zero);
            area.Encapsulate(right);
            area.center += Vector3.up * 3.5f;
            area.Expand(new Vector3(4, 9, 4));
            mesh.bounds = area;
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = film;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        internal void Tick(float time, bool active)
        {
            if (!node) return;
            if (node.activeSelf != active) node.SetActive(active);
            if (active) film.SetFloat(Seconds, time);
        }

        public void Dispose()
        {
            if (node) node.SetActive(false);
            Object.Destroy(node);
            Object.Destroy(mesh);
            Object.Destroy(film);
        }
    }
}
