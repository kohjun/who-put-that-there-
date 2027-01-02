using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 고정 상판에 놓인 소켓만 묶는다. 층이나 배치가 바뀔 때만 다시 만들고 편집 미리보기는 제외한다.
    internal sealed class TrapFootShade : System.IDisposable
    {
        private const int Sides = 20;
        private readonly Mesh mesh = new Mesh { name = "TrapFeet" };
        private readonly MeshRenderer display;
        private readonly Material shade;
        private readonly List<Vector3> points = new();
        private readonly List<Color32> ink = new();
        private readonly List<int> faces = new();

        internal TrapFootShade(Transform parent)
        {
            var obj = new GameObject("TrapFootShade") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            display = obj.AddComponent<MeshRenderer>();
            display.shadowCastingMode = ShadowCastingMode.Off;
            display.receiveShadows = false;
            shade = new Material(Resources.Load<Shader>("VFX/DeviceSignals"))
                { name = "SocketShade", renderQueue = (int)RenderQueue.Transparent - 40 };
            display.sharedMaterial = shade;
        }

        internal void Refresh(List<MapTrapModel> traps)
        {
            points.Clear();
            ink.Clear();
            faces.Clear();
            foreach (var trap in traps)
            {
                var socket = trap.Socket;
                if (!socket.gameObject.activeSelf) continue;
                // 소켓 반지름 0.78m, 한 변 2m인 설치 면적 안에서만 음영이 사라진다.
                var center = socket.localPosition + Vector3.up * .012f;
                int first = points.Count;
                for (int i = 0; i < Sides; i++)
                {
                    var direction = SignalMesh.Radial(i * (360f / Sides));
                    points.Add(center + direction * .735f);
                    points.Add(center + direction * .815f);
                    points.Add(center + direction * .98f);
                    ink.Add(new Color32(36, 20, 92, 99));
                    ink.Add(new Color32(36, 20, 92, 43));
                    ink.Add(new Color32(36, 20, 92, 0));
                    for (int band = 0; band < 2; band++)
                    {
                        int a = first + i * 3 + band, b = first + (i + 1) % Sides * 3 + band;
                        faces.Add(a); faces.Add(b); faces.Add(a + 1);
                        faces.Add(b); faces.Add(b + 1); faces.Add(a + 1);
                    }
                }
            }
            mesh.Clear();
            display.enabled = points.Count > 0;
            if (!display.enabled) return;
            mesh.SetVertices(points);
            mesh.SetColors(ink);
            mesh.SetTriangles(faces, 0);
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(shade);
        }
    }
}
