using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using static WhoPutThatThere.KineticShapes;

namespace WhoPutThatThere
{
    // 지형의 이동·충돌은 부모가 맡는다. 이 계층에는 장식만 두고 틱을 되감아도 같은 자세를 복원한다.
    internal sealed class KineticModel : IDisposable
    {
        private sealed class Enamel
        {
            internal int Users;
            internal readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
            internal readonly Texture2D Palette, Lights;
            internal readonly Material Paint;

            internal Enamel()
            {
                Palette = new Texture2D(Colors.Length, 1, TextureFormat.RGBA32, false)
                    { name = "TransitPaint", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var swatches = Array.ConvertAll(Colors, c =>
                    new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255));
                Palette.SetPixels32(swatches);
                Palette.Apply(false, true);
                Lights = new Texture2D(Colors.Length, 1, TextureFormat.RGBA32, false)
                    { name = "TransitLights", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < swatches.Length; i++)
                    swatches[i] = (Color)swatches[i] * Mathf.Sqrt(Glow(i));
                Lights.SetPixels32(swatches);
                Lights.Apply(false, true);
                Paint = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                    { name = "TransitEnamel", enableInstancing = true };
                Paint.SetTexture("_BaseMap", Palette);
                Paint.SetFloat("_Smoothness", .34f);
                Paint.EnableKeyword("_EMISSION");
                Paint.SetTexture("_EmissionMap", Lights);
                Paint.SetColor("_EmissionColor", Color.white);
            }

            internal Mesh Cast(string name, Action<ToyMould> sculpt)
            {
                if (Meshes.TryGetValue(name, out var mesh)) return mesh;
                var shape = new ToyMould();
                sculpt(shape);
                mesh = shape.Finish(name);
                // 장치와 같은 금형을 쓰되 도료 수에 맞춰 팔레트의 중앙을 다시 짚는다.
                var uv = mesh.uv;
                for (int i = 0; i < uv.Length; i++) uv[i].x *= 8f / Colors.Length;
                mesh.uv = uv;
                Meshes.Add(name, mesh);
                return mesh;
            }
        }

        private static Enamel shared;
        private readonly Enamel enamel;
        private readonly KineticKind kind;
        private readonly Transform root;
        private readonly Transform gear, rods, caution, dial, hand;
        private readonly Transform[] wheels, steam, roofs, walls;
        private bool disposed, panelsStill;

        internal KineticModel(Transform parent, KineticKind kind)
        {
            this.kind = kind;
            root = Node(parent, "KineticModel");
            if (shared == null || !shared.Paint) shared = new Enamel();
            enamel = shared;
            enamel.Users++;
            switch (kind)
            {
                case KineticKind.Rotor:
                    Part("SwingBridge", Bridge);
                    gear = Part("Flywheel", Flywheel);
                    break;
                case KineticKind.Train:
                    Part("Skyliner", Engine);
                    wheels = new Transform[4];
                    for (int i = 0; i < wheels.Length; ++i)
                    {
                        wheels[i] = Part("Wheelset", Wheelset);
                        wheels[i].localPosition = new Vector3(0, AxleY, (i - 1.5f) * AxleSpacing);
                    }
                    rods = Part("Crank", Crank);
                    steam = new Transform[8];
                    for (int i = 0; i < steam.Length; ++i) steam[i] = Part("Steam", Steam, false);
                    break;
                case KineticKind.Tower:
                    Part("ArtDeco", Skyscraper);
                    roofs = new Transform[4];
                    walls = new Transform[8];
                    for (int i = 0; i < roofs.Length; ++i) roofs[i] = Part("RoofQuarter", Quarter);
                    for (int i = 0; i < walls.Length; ++i) walls[i] = Part("BayWindows", Windows);
                    dial = Part("CountdownDial", CountdownDial, false);
                    hand = Part("DialHand", DialHand, false);
                    caution = Part("Fracture", Fracture, false);
                    break;
            }
            Tick(0, 0);
        }

        private static Transform Node(Transform parent, string name)
        {
            var node = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        private Transform Part(string name, Action<ToyMould> sculpt, bool shadows = true)
        {
            var joint = Node(root, name);
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh = enamel.Cast(name, sculpt);
            var renderer = joint.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = enamel.Paint;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            if (!shadows) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return joint;
        }

        internal void Tick(float phase, float failure)
        {
            if (disposed || !root) return;
            switch (kind)
            {
                case KineticKind.Rotor:
                    gear.localRotation = Quaternion.Euler(0, -phase * 720, 0);
                    break;
                case KineticKind.Train:
                    TrainPose(phase);
                    break;
                case KineticKind.Tower:
                    TowerPose(phase, failure);
                    break;
            }
        }

        private void TrainPose(float phase)
        {
            // 차륜의 각도는 실제 주행 거리 / 반지름. 왕복 끝에서는 바퀴와 연결봉도 감속·반전한다.
            float turn = phase * 2 * Mathf.PI;
            float travel = -KineticMotion.TrainTravel * Mathf.Cos(turn);
            var spin = Quaternion.Euler(travel / WheelRadius * Mathf.Rad2Deg, 0, 0);
            foreach (var wheel in wheels) wheel.localRotation = spin;
            rods.localPosition = Vector3.up * AxleY + spin * (Vector3.up * PinRadius);
            // 연기는 뿜어져 나온 위치에 남는다. 6회 분사에 걸친 한 주기의 이음매도 연속이다.
            for (int i = 0; i < steam.Length; i++)
            {
                int side = (i & 1) == 0 ? -1 : 1;
                float age = Mathf.Repeat(phase * 6f + i / (float)steam.Length, 1f);
                float old = -KineticMotion.TrainTravel * Mathf.Cos(turn - age * Mathf.PI / 3);
                steam[i].localPosition = new Vector3(side * (StackX + age * 1.3f), -.22f + age * 3.8f,
                    StackZ + old - travel);
                float size = (.24f + age * .79f) * Mathf.Clamp01((1f - age) * 4);
                steam[i].localScale = Vector3.one * size;
            }
        }

        private void TowerPose(float phase, float failure)
        {
            // 1.12초간 느낌표·균열을 먼저 노출한다. 점멸 대신 홈을 넓혀 경고를 강조한다.
            bool warning = phase >= .52f && phase < .66f;
            bool normal = phase < .52f;
            if (dial.gameObject.activeSelf != normal)
            {
                dial.gameObject.SetActive(normal);
                hand.gameObject.SetActive(normal);
            }
            if (normal) hand.localRotation = Quaternion.Euler(0, phase * 360f / .66f, 0);
            if (caution.gameObject.activeSelf != warning) caution.gameObject.SetActive(warning);
            // 평온한 동안에는 시곗바늘 이외의 12개 조각을 매 프레임 재배치하지 않는다.
            bool still = normal && failure == 0;
            if (still && panelsStill) return;
            panelsStill = still;
            float t = Mathf.Clamp01((phase - .52f) / .14f);
            float tremor = warning ? Mathf.Sin(t * 10 * Mathf.PI) * t : 0;
            caution.localScale = new Vector3(1 + .025f * tremor, 1, 1 + .025f * tremor);
            float burst = Mathf.Sqrt(Mathf.Max(0, failure));
            for (int i = 0; i < roofs.Length; ++i)
            {
                var facing = Quaternion.Euler(0, i * 90, 0);
                float sign = i % 2 == 0 ? 1 : -1;
                float d = 2.5f + burst * 1.95f;
                roofs[i].localPosition = facing * new Vector3(d, -burst * (3.6f + i * .54f), d);
                roofs[i].localRotation = facing * Quaternion.Euler(43 * burst, sign * 18 * burst, -34 * burst);
                for (int j = 0; j < 2; ++j)
                {
                    var wall = walls[2 * i + j];
                    float dir = j == 0 ? -1 : 1;
                    float scatter = 2.2f + .7f * j + .35f * i;
                    wall.localPosition = facing * new Vector3(dir * (1.98f + burst),
                        -5.9f - (2.29f - i * .22f + j * .28f) * failure, 4.16f + burst * scatter + .12f * tremor * dir);
                    wall.localRotation = facing * Quaternion.Euler(-19 * burst * scatter,
                        36 * dir * burst, sign * dir * 29 * burst);
                }
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            if (--enamel.Users != 0) return;
            foreach (var mesh in enamel.Meshes.Values) Object.Destroy(mesh);
            Object.Destroy(enamel.Paint);
            Object.Destroy(enamel.Palette);
            Object.Destroy(enamel.Lights);
            if (enamel == shared) shared = null;
        }
    }
}
