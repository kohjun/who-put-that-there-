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
                case "Button": case "Skin":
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
                    finish = Finish.Enamel;
                    break;
                default: return;
            }

            if (!shader) shader = Resources.Load<Shader>("Factory/ToySurface");
            if (!shader || !shader.isSupported) return;
            var color = seed.GetColor("_BaseColor");
            // 생성기의 Toy_RRGGBB에서 직접 색을 바꾼 자산은 원래 셰이더와 설정까지 보존한다.
            string name = seed.name;
            if (name.Length != 10 || string.CompareOrdinal(name, 4, ColorUtility.ToHtmlStringRGB(color), 0, 6) != 0)
                return;
            if (!Paint.TryGetValue((color, finish), out var coat) || !coat)
            {
                coat = new Material(shader) { name = "ToySurface_" + finish, enableInstancing = true };
                coat.SetColor("_BaseColor", color);
                coat.SetFloat("_Smoothness", finish == Finish.Rubber ? .18f : finish == Finish.Metal ? .81f : .57f);
                coat.SetFloat("_ClearCoatMask", finish == Finish.Enamel ? .88f : .04f);
                coat.SetFloat("_Metallic", finish == Finish.Metal ? .76f : 0);
                Paint[(color, finish)] = coat;
            }
            part.GetComponent<MeshRenderer>().sharedMaterial = coat;
        }
    }
}
