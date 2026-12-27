using System;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    public static class Art
    {
        public static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, string hex) =>
            Part(PrimitiveType.Cube, parent, name, center, size, hex);

        public static GameObject Ball(Transform parent, string name, Vector3 center, Vector3 size, string hex) =>
            Part(PrimitiveType.Sphere, parent, name, center, size, hex);

        public static GameObject Drum(Transform parent, string name, Vector3 center, Vector3 size, string hex)
        {
            size.y *= .5f; // Unity 원기둥의 기본 높이는 2다.
            return Part(PrimitiveType.Cylinder, parent, name, center, size, hex);
        }

        private static GameObject Part(PrimitiveType type, Transform parent, string name,
            Vector3 center, Vector3 scale, string hex)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = center;
            part.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            part.GetComponent<MeshRenderer>().sharedMaterial = Paint(hex);
            return part;
        }

        // 색상별로 에셋을 공유한다. 기존 머티리얼의 수동 조정은 그대로 둔다.
        private static Material Paint(string hex)
        {
            string path = ProjectSetup.Root + "/Materials/Toy_" + hex + ".mat";
            var material = ProjectSetup.Existing<Material>(path);
            if (material) return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader || !ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                throw new InvalidOperationException("URP Lit 셰이더 또는 색상을 확인하세요. " + hex);

            material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .34f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
