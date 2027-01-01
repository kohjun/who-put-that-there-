using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    // 카메라 한 대에 메시와 도료 한 벌만 둔다. 받침 경계 안에서 양발의 움직임과 도약을 표시한다.
    internal sealed class StandShadow
    {
        private static readonly int Left = Shader.PropertyToID("_StandLeft");
        private static readonly int Right = Shader.PropertyToID("_StandRight");
        private readonly WindupRig rig;
        private readonly MeshRenderer stamp;
        private readonly MaterialPropertyBlock feet = new();

        internal static Mesh Disc()
        {
            const int sides = 24;
            var points = new Vector3[sides + 1];
            var colors = new Color32[points.Length];
            var triangles = new int[sides * 3];
            for (int i = 0; i < sides; i++)
            {
                float a = i * (2 * Mathf.PI / sides);
                points[i + 1] = new Vector3(.56f * Mathf.Cos(a), 0, .5f * Mathf.Sin(a));
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % sides + 1;
            }
            colors[0] = new Color32(21, 50, 97, 164);
            for (int i = 1; i < colors.Length; i++) colors[i] = new Color32(21, 50, 97, 0);
            return new Mesh { name = "StandContact", vertices = points, triangles = triangles, colors32 = colors };
        }

        internal StandShadow(Transform stand, RunnerVisual model, Material paint, Mesh disc)
        {
            rig = model.GetComponent<WindupRig>();
            var go = new GameObject("StandContact");
            go.transform.SetParent(stand, false);
            go.transform.localPosition = Vector3.up * .002f;
            go.AddComponent<MeshFilter>().sharedMesh = disc;
            stamp = go.AddComponent<MeshRenderer>();
            stamp.sharedMaterial = paint;
            stamp.shadowCastingMode = ShadowCastingMode.Off;
            stamp.receiveShadows = false;
            Follow();
        }

        internal void Follow()
        {
            if (!rig) return;
            var space = stamp.transform.parent.worldToLocalMatrix;
            feet.SetVector(Left, Contact(space, rig.LeftSole));
            feet.SetVector(Right, Contact(space, rig.RightSole));
            stamp.SetPropertyBlock(feet);
        }

        internal static Vector4 Contact(Matrix4x4 stage, Transform sole)
        {
            if (!sole) return default;
            var p = stage.MultiplyPoint3x4(sole.position);
            float weight = 1 - Mathf.SmoothStep(0, 1, (p.y - .025f) / .15f);
            return new Vector4(p.x, p.z, weight, 0);
        }
    }
}
