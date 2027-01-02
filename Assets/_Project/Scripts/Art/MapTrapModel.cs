using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 하나의 지형 조각이 두 렌더러를 재사용한다. 받침과 회전축은 CourseTerrain의 로컬 좌표를 따른다.
    internal sealed class MapTrapModel
    {
        internal enum Lamp { Rest, Warning, Active }

        // 런타임 지형이 이 자원을 소유한다. 같은 종류의 설치물, 편집 미리보기, 재경기에서 공유한다.
        internal sealed class Kit : IDisposable
        {
            private readonly Dictionary<TileKind, Mesh> heads = new();
            private readonly Texture2D swatches;
            internal readonly Mesh[] Border = new Mesh[3];
            internal readonly Material Paint;

            internal Kit()
            {
                for (int i = 0; i < Border.Length; ++i) Border[i] = MapTrapShapes.Border((Lamp)i);
                swatches = MapTrapShapes.Palette();
                Paint = new Material(ToySurface.Coating(Shader.Find("Universal Render Pipeline/Lit")))
                    { name = "TrapEnamel", enableInstancing = true };
                Paint.SetTexture("_BaseMap", swatches);
                Paint.SetFloat("_Smoothness", .36f);
                Paint.EnableKeyword("_EMISSION");
                Paint.SetTexture("_EmissionMap", swatches);
                Paint.SetColor("_EmissionColor", Color.white * .26f);
            }

            internal Mesh Head(TileKind kind)
            {
                if (!heads.TryGetValue(kind, out var mesh)) heads[kind] = mesh = MapTrapShapes.Head(kind);
                return mesh;
            }

            public void Dispose()
            {
                foreach (var mesh in heads.Values) Object.Destroy(mesh);
                foreach (var mesh in Border) Object.Destroy(mesh);
                Object.Destroy(Paint);
                Object.Destroy(swatches);
            }
        }

        private readonly MeshFilter head, border;
        private readonly MeshRenderer headPaint, borderPaint;
        private readonly Transform joint, rim;
        private TileKind kind;
        private Kit kit;
        private Lamp light;
        internal Transform Socket => joint.parent;

        internal MapTrapModel(Transform parent)
        {
            (head, headPaint) = Part(parent, "TrapHead");
            (border, borderPaint) = Part(parent, "TrapBoundary");
            joint = head.transform;
            rim = border.transform;
        }

        private static (MeshFilter, MeshRenderer) Part(Transform parent, string name)
        {
            var piece = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            piece.transform.SetParent(parent, false);
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            return (piece.AddComponent<MeshFilter>(), renderer);
        }

        internal void Show(Kit source, TileKind type, Material preview)
        {
            kind = type;
            kit = source;
            head.sharedMesh = kit.Head(kind);
            headPaint.sharedMaterial = borderPaint.sharedMaterial = preview ? preview : kit.Paint;
            // 움직이는 본체만 투영한다. 밝은 경고선과 설치 미리보기는 그림자를 만들지 않는다.
            headPaint.shadowCastingMode = preview ? ShadowCastingMode.Off : ShadowCastingMode.On;
            joint.gameObject.SetActive(true);
            rim.gameObject.SetActive(true);
            float radius = MapTrapRules.Radius(kind);
            rim.localScale = new Vector3(radius, 1, radius);
            light = Lamp.Rest;
            border.sharedMesh = kit.Border[(int)light];
            Present(0, 1);
        }

        internal void Hide()
        {
            joint.gameObject.SetActive(false);
            rim.gameObject.SetActive(false);
        }

        internal void Present(int tick, float fraction)
        {
            // 경계는 판정 틱에 즉시 전환한다. 위상 보간은 가동부의 자세에만 쓴다.
            bool firing = MapTrapRules.Active(kind, tick);
            var next = firing ? Lamp.Active : MapTrapRules.Warning(kind, tick) ? Lamp.Warning : Lamp.Rest;
            if (next != light)
            {
                light = next;
                border.sharedMesh = kit.Border[(int)light];
            }
            float phase = MapTrapRules.Phase(kind, tick);
            if (tick > 0 && fraction < 1f)
            {
                float last = MapTrapRules.Phase(kind, tick - 1);
                phase = Mathf.Repeat(last + Mathf.Repeat(phase - last, 1) * Mathf.Clamp01(fraction), 1);
            }

            float angle = 2f * Mathf.PI * phase;
            float pulse = Mathf.Sin(angle * 4);
            // 외곽선은 반경을 유지하고 높이와 문양으로 세 상태를 구분한다.
            rim.localPosition = Vector3.up * (light == Lamp.Warning ? .134f + pulse * .038f : .089f);
            float lift = firing ? .18f : light == Lamp.Warning ? .06f : 0;
            var p = Vector3.up * (.62f + lift + pulse * .026f);
            var turn = Vector3.zero;
            switch (kind)
            {
                case TileKind.Taffy:
                    turn.x = pulse * (firing ? 28 : 9);
                    p.z = firing ? .27f * pulse : 0;
                    break;
                case TileKind.ClockLock:
                    // 시계와 표지판 정면은 로컬 -Z. 뒤에서 달려와도 눈금이 보이도록 위로 젖힌다.
                    turn.x = 68;
                    turn.z = firing ? 0 : -phase * 360f;
                    break;
                case TileKind.Bubble:
                    p.y += lift + .12f * Mathf.Sin(angle * 2);
                    turn.y = phase * 360;
                    break;
                case TileKind.Neon:
                    p.x = (firing ? .36f : .08f) * pulse;
                    turn.z = 15 * pulse;
                    break;
                case TileKind.Jet:
                    turn.z = phase * (firing ? 1800 : 360);
                    break;
                case TileKind.Magnet:
                    turn.x = 25;
                    turn.z = firing ? 20 * pulse : 0;
                    break;
                case TileKind.Downdraft:
                    p.y = firing ? 2.82f - 2.06f * Mathf.Repeat(phase * 4, 1) : 1.07f + pulse * .16f;
                    turn.y = phase * 360;
                    break;
                case TileKind.Geyser:
                    p.y += firing ? Mathf.Abs(pulse) * .8f : 0;
                    p.z = firing ? .27f : 0;
                    turn.x = 21;
                    break;
                case TileKind.Popcorn:
                    p.y += firing ? Mathf.Abs(pulse) * .45f : 0;
                    turn.z = 12 * pulse;
                    break;
                case TileKind.Vortex:
                    turn.y = -phase * (firing ? 1440 : 360);
                    break;
                case TileKind.Switch:
                    turn.x = firing ? 82 : 54;
                    p.z = firing ? .22f : -.19f;
                    break;
                case TileKind.Wreck:
                    turn.x = (firing ? -48 : 12) * pulse;
                    p.z = Mathf.Sin(-turn.x * Mathf.Deg2Rad) * .73f;
                    p.y += (1f - Mathf.Cos(turn.x * Mathf.Deg2Rad)) * .73f;
                    break;
            }
            // 경고에 눌리고 작동 시 튀어 오른다. 판정 위치와 바닥 위험 표식은 움직이지 않는다.
            float stretch = firing ? pulse * .093f : light == Lamp.Warning ? -.105f * Mathf.Abs(pulse) : 0;
            float breadth = 1f / Mathf.Sqrt(1f + stretch);
            joint.localScale = new Vector3(breadth, 1f + stretch, breadth);
            joint.SetLocalPositionAndRotation(p, Quaternion.Euler(turn));
        }
    }
}
