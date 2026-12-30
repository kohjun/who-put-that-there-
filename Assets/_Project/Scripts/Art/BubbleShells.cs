using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 방울을 처음 띄우는 시점에만 만든다. 표시 전용 구체 하나를 모든 슬롯이 공유한다.
    internal sealed class BubbleShells : System.IDisposable
    {
        private readonly Mesh globe;
        private readonly Material film;
        private readonly Transform parent;
        private readonly Transform[] shells = new Transform[RoomSession.Capacity];

        internal BubbleShells(Transform parent)
        {
            this.parent = parent;
            globe = Sphere();
            film = new Material(Resources.Load<Shader>("VFX/BubbleCage")) { name = "BubbleFilm" };
        }

        private static Mesh Sphere()
        {
            const int slices = 24, rows = 11;
            var v = new Vector3[rows * slices + 2];
            var indices = new int[rows * slices * 6];
            int k = 0;
            void Face(int a, int b, int c)
            {
                indices[k++] = a;
                indices[k++] = b;
                indices[k++] = c;
            }

            v[v.Length - 2] = Vector3.down;
            v[v.Length - 1] = Vector3.up;
            for (int row = 0; row < rows; ++row)
            {
                float angle = Mathf.PI * ((row + 1f) / (rows + 1f) - .5f);
                for (int x = 0; x < slices; ++x)
                {
                    int a = row * slices + x, b = row * slices + (x + 1) % slices;
                    v[a] = SignalMesh.Radial(x * (360f / slices)) * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);
                    if (row == 0) Face(v.Length - 2, b, a);
                    if (row == rows - 1) Face(v.Length - 1, a, b);
                    else
                    {
                        Face(a, b, b + slices);
                        Face(a, b + slices, a + slices);
                    }
                }
            }
            return new Mesh { name = "SoapFilm", vertices = v, triangles = indices };
        }

        internal void Show(int slot, Vector3 center, float progress)
        {
            var shell = shells[slot];
            if (!shell)
            {
                shell = shells[slot] = new GameObject("BubbleCage").transform;
                shell.SetParent(parent, false);
                shell.gameObject.layer = parent.gameObject.layer;
                shell.gameObject.AddComponent<MeshFilter>().sharedMesh = globe;
                var renderer = shell.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = film;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
            if (!shell.gameObject.activeSelf) shell.gameObject.SetActive(true);
            float pulse = .04f * Mathf.Sin(progress * 26f);
            float size = 1.22f + .09f * Mathf.SmoothStep(0, 1, progress);
            shell.position = center;
            shell.localScale = new Vector3(size - pulse, size + pulse, size - pulse);
        }

        internal void Hide(int slot)
        {
            var shell = shells[slot];
            if (shell && shell.gameObject.activeSelf) shell.gameObject.SetActive(false);
        }

        internal void Clear()
        {
            for (int i = 0; i < shells.Length; i++) Hide(i);
        }

        public void Dispose()
        {
            foreach (var shell in shells)
                if (shell) Object.Destroy(shell.gameObject);
            Object.Destroy(globe);
            Object.Destroy(film);
        }
    }
}
