using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // 기본 부품을 생성할 때만 처리한다. 도장별 재질을 공유해 타격마다 새 재질을 만들지 않는다.
    internal static class ToySurface
    {
        private enum Finish { Rubber, Enamel, Metal }
        private static readonly Dictionary<(Color, Finish), Material> Paint = new();
        private static Shader shader;

        internal static Shader Coating(Shader fallback)
        {
            if (!shader) shader = Resources.Load<Shader>("Factory/ToySurface");
            return shader && shader.isSupported ? shader : fallback;
        }

        // 원본 도장을 바꾸지 않고 공장 기본색에만 놀이기구용 안료를 얹는다.
        // 표식과 장치 본체의 색을 맞추며, 포털 쌍의 실시간 연결색은 덮지 않는다.
        private static Color32 Pigment(string name) => name switch
        {
            "Toy_23345A" => new Color32(55, 51, 131, 255),
            "Toy_FFF3D6" => new Color32(255, 251, 230, 255),
            "Toy_FFCA36" => new Color32(255, 205, 26, 255),
            "Toy_F65558" => new Color32(255, 42, 98, 255),
            "Toy_0CABA7" => new Color32(6, 223, 190, 255),
            "Toy_89D9FF" => new Color32(107, 225, 255, 255),
            "Toy_FF843E" => new Color32(255, 116, 29, 255),
            "Toy_994AC5" => new Color32(154, 86, 249, 255),
            "Toy_A3DD64" => new Color32(169, 234, 68, 255),
            "Toy_3188D9" => new Color32(29, 158, 255, 255),
            _ => default
        };

        internal static readonly Color32[] Inks =
        {
            Pigment("Toy_23345A"), Pigment("Toy_FFF3D6"), Pigment("Toy_FFCA36"), Pigment("Toy_F65558"),
            Pigment("Toy_0CABA7"), Pigment("Toy_89D9FF"), Pigment("Toy_FF843E"), Pigment("Toy_994AC5")
        };

        internal static void Coat(MeshFilter part, Material seed)
        {
            // 제작자가 바꾼 도장, 발광부, 사용자 메시와 상태 표시는 원본을 사용한다.
            if (string.IsNullOrEmpty(seed.name) || !Mathf.Approximately(seed.GetFloat("_Smoothness"), .34f) ||
                seed.GetFloat("_Metallic") != 0 || seed.IsKeywordEnabled("_NORMALMAP") ||
                seed.IsKeywordEnabled("_METALLICSPECGLOSSMAP") ||
                seed.IsKeywordEnabled("_EMISSION") || seed.GetFloat("_Surface") != 0 ||
                seed.IsKeywordEnabled("_OCCLUSIONMAP") || seed.IsKeywordEnabled("_PARALLAXMAP") ||
                seed.IsKeywordEnabled("_DETAIL_MULX2") || seed.IsKeywordEnabled("_DETAIL_SCALED") ||
                seed.IsKeywordEnabled("_ALPHATEST_ON") || seed.GetFloat("_Cull") != 2f) return;

            Finish finish;
            switch (part.name)
            {
                case "Bumper": case "Belt": case "Pad": case "Wall": case "Cuff":
                case "Glove": case "Thumb": case "Gum": case "Contact": case "FoamBall":
                case "Button": case "Skin": case "Core":
                    finish = Finish.Rubber;
                    break;
                case "Rivet": case "Collar": case "Axle": case "Hub": case "Bracket":
                case "Tooth": case "Bolt": case "Tube": case "Rail": case "Chamber":
                case "Pillar": case "Cord": case "Guide":
                    finish = Finish.Metal;
                    break;
                case "Base": case "Plate": case "Casing": case "Float": case "Footing":
                case "Cap": case "Rim": case "Mount": case "Socket": case "Ring":
                case "Guard": case "Sled": case "Housing": case "Press": case "Emitter":
                case "Disc": case "Spot": case "Lens": case "Sphere": case "Handle":
                case "Frost": case "Star": case "Fin": case "Stem": case "Glow":
                case "Arrow": case "Stripe": case "Ray": case "Crystal":
                case "Warning": case "Tip": case "Dot": case "Light":
                case "Seam": case "Cross": case "Spark":
                    finish = Finish.Enamel;
                    break;
                default: return;
            }

            if (!Coating(null)) return;
            var color = seed.GetColor("_BaseColor");
            // 생성기의 Toy_RRGGBB에서 직접 색을 바꾼 자산은 원래 셰이더와 설정까지 보존한다.
            string name = seed.name;
            if (name.Length != 10 || string.CompareOrdinal(name, 4, ColorUtility.ToHtmlStringRGB(color), 0, 6) != 0)
                return;
            if (!Paint.TryGetValue((color, finish), out var coat) || !coat)
            {
                coat = new Material(shader) { name = "ToySurface_" + finish, enableInstancing = true };
                coat.SetColor("_BaseColor", color);
                coat.SetColor("_SpecColor", Pigment(name));
                coat.SetFloat("_Smoothness", finish == Finish.Rubber ? .18f : finish == Finish.Metal ? .81f : .57f);
                coat.SetFloat("_ClearCoatMask", finish == Finish.Enamel ? .88f : .04f);
                coat.SetFloat("_Metallic", finish == Finish.Metal ? .76f : 0);
                Paint[(color, finish)] = coat;
            }
            part.GetComponent<MeshRenderer>().sharedMaterial = coat;
        }
    }
}
