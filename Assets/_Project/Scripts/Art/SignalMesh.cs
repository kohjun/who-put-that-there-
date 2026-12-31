using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 모든 장치의 리본·파편을 한 번에 올린다. 색상은 sRGB, 선 두께는 월드 미터 단위다.
    internal sealed class SignalMesh
    {
        public const int MaxQuads = 2048;
        private readonly List<Vector3> vertices;
        private readonly List<Color32> colors;
        private readonly List<int> indices;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly Material material;
        private Matrix4x4 local;
        private Vector3 eye, look, right, up;

        public int Count => vertices.Count / 4;

        public SignalMesh(Transform parent, int capacity = MaxQuads, string name = "DeviceSignals")
        {
            vertices = new List<Vector3>(capacity * 4);
            colors = new List<Color32>(capacity * 4);
            indices = new List<int>(capacity * 6);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            material = new Material(Resources.Load<Shader>("VFX/DeviceSignals")) { name = "WPTT_Signals" };
            renderer.sharedMaterial = material;
            mesh = new Mesh { name = "WPTT_Signals" };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Begin(Transform camera)
        {
            vertices.Clear();
            indices.Clear();
            colors.Clear();
            local = renderer.transform.worldToLocalMatrix;
            eye = camera.position;
            look = camera.forward;
            right = camera.right;
            up = camera.up;
        }

        public void Submit()
        {
            renderer.enabled = vertices.Count > 0;
            if (!renderer.enabled) return;
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        public void Hide()
        {
            if (renderer) renderer.enabled = false;
        }

        public void Dispose()
        {
            if (renderer) Object.Destroy(renderer.gameObject);
            if (material) Object.Destroy(material);
            if (mesh) Object.Destroy(mesh);
        }

        // 시선과 선분에 수직인 띠. 끝의 폭을 줄이면 불꽃이나 빠른 물체의 잔상이 된다.
        public void Stroke(Vector3 a, Vector3 b, float width, Color tint, float taper = 1f)
        {
            int start = vertices.Count;
            if (start >= MaxQuads * 4) return;
            Vector3 axis = Vector3.Cross(b - a, look);
            if (axis.sqrMagnitude < 1e-10f)
            {
                // 정면으로 달려오는 광선·포탄은 선분의 투영 길이가 0이다. 끝점을 작은 정사각형으로 남긴다.
                if ((b - a).sqrMagnitude < 1e-10f) return;
                a = b - up * (width * .5f);
                b += up * (width * .5f);
                axis = right;
            }
            axis = axis.normalized * (width * .5f);
            Add(a - axis, a + axis, b + axis * taper, b - axis * taper, tint);
        }

        // 신호 셰이더는 양면 투명이다. 볼록한 파편은 카메라를 향한 면만 올려 뒷면이 비치지 않게 한다.
        internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            if (Count < MaxQuads && Vector3.Dot(Vector3.Cross(b - a, c - a), eye - a) > 0)
                Add(a, b, c, d, tint);
        }

        private void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            int start = vertices.Count;
            vertices.Add(local.MultiplyPoint3x4(a));
            vertices.Add(local.MultiplyPoint3x4(b));
            vertices.Add(local.MultiplyPoint3x4(c));
            vertices.Add(local.MultiplyPoint3x4(d));
            for (int i = 0; i < 4; ++i) colors.Add(tint);
            indices.Add(start);
            indices.Add(start + 1);
            indices.Add(start + 2);
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 3);
        }

        public void Spark(Vector3 center, float size, Color color)
        {
            Stroke(center - up * size, center + up * size, size * .42f, color);
            Stroke(center - right * size, center + right * size, size * .42f, color);
        }

        public static Vector3 Radial(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        public void Arc(Vector3 at, float radius, float start, float sweep, float width, Color color,
            int segments = 8, bool faceCamera = false)
        {
            Vector3 a = default;
            for (int i = 0; i <= segments; ++i)
            {
                Vector3 d = Radial(start + sweep * i / segments);
                if (faceCamera) d = right * d.x + up * d.z;
                var b = at + d * radius;
                if (i > 0) Stroke(a, b, width, color);
                a = b;
            }
        }
    }
}
