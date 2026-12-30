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
        private readonly Transform gear, coach, rods, caution, dial, hand;
        private readonly Transform alignment, front, rear;
        private readonly Transform[] wheels, steam, jets, roofs, walls, dust, shards;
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
                    alignment = Part("BridgeAlignment", BridgeMarks, false);
                    break;
                case KineticKind.Train:
                    coach = Part("Skyliner", Engine);
                    // 표시 이름은 서로 달라도 양쪽이 공유하는 금형은 같다.
                    front = Part("Coupler", CoachMark, false);
                    rear = Part("Coupler", CoachMark, false);
                    front.name = "FrontCoupler";
                    rear.name = "RearCoupler";
                    front.SetParent(coach, false);
                    rear.SetParent(coach, false);
                    front.localPosition = Vector3.forward * 8.57f;
                    rear.localPosition = Vector3.back * 8.57f;
                    wheels = new Transform[4];
                    for (int i = 0; i < wheels.Length; ++i)
                    {
                        wheels[i] = Part("Wheelset", Wheelset);
                        wheels[i].localPosition = new Vector3(0, AxleY, (i - 1.5f) * AxleSpacing);
                    }
                    rods = Part("Crank", Crank);
                    jets = new Transform[4];
                    for (int i = 0; i < jets.Length; ++i) jets[i] = Part("BrakeJet", Steam, false);
                    steam = new Transform[8];
                    for (int i = 0; i < steam.Length; ++i) steam[i] = Part("Steam", Steam, false);
                    break;
                case KineticKind.Tower:
                    Part("ArtDeco", Skyscraper);
                    roofs = new Transform[4];
                    walls = new Transform[8];
                    for (int i = 0; i < roofs.Length; ++i) roofs[i] = Part("RoofQuarter", Quarter);
                    for (int i = 0; i < walls.Length; ++i) walls[i] = Part("BayWindows", Windows);
                    dust = new Transform[4];
                    shards = new Transform[8];
                    for (int i = 0; i < dust.Length; ++i) dust[i] = Part("DustBillow", Dust, false);
                    for (int i = 0; i < shards.Length; ++i) shards[i] = Part("Masonry", Shard, false);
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
                    // 두 회전교 끝의 정렬 시점은 이동 방향이 반대여도 같다.
                    float angle = Mathf.DeltaAngle(0, phase * 1440f) * .25f * Mathf.Deg2Rad;
                    Gauge(alignment, Mathf.Abs(Mathf.Sin(angle)) * 15f);
                    break;
                case KineticKind.Train:
                    TrainPose(phase);
                    break;
                case KineticKind.Tower:
                    TowerPose(phase, failure);
                    break;
            }
        }

        // 정렬까지 남은 가로 거리 또는 역까지 남은 선로 길이에 비례해 띠가 넓어진다.
        // 틱을 건너뛰거나 되감아도 서서히 따라가는 잔상이 없다.
        private static void Gauge(Transform mark, float distance)
        {
            float width = Mathf.SmoothStep(1f, .14f, Mathf.Clamp01(distance / 4f));
            mark.localScale = new Vector3(width, 1, 1);
        }

        private void TrainPose(float phase)
        {
            // 차륜의 각도는 실제 주행 거리 / 반지름. 왕복 끝에서는 바퀴와 연결봉도 감속·반전한다.
            float turn = phase * 2 * Mathf.PI;
            float travel = -KineticMotion.TrainTravel * Mathf.Cos(turn);
            Gauge(front, KineticMotion.TrainTravel - travel);
            Gauge(rear, KineticMotion.TrainTravel + travel);
            var spin = Quaternion.Euler(travel / WheelRadius * Mathf.Rad2Deg, 0, 0);
            foreach (var wheel in wheels) wheel.localRotation = spin;
            rods.localPosition = Vector3.up * AxleY + spin * (Vector3.up * PinRadius);
            // 선로 이음새를 지날 때 차체의 현가장치만 눌린다. 카메라·차륜·탑승면은 흔들지 않는다.
            float speed = Mathf.Abs(Mathf.Sin(turn));
            float spring = Mathf.Cos(travel * (Mathf.PI * 2 / 3.5f));
            coach.localPosition = Vector3.up * (speed * .013f * spring);
            coach.localRotation = Quaternion.Euler(.064f * speed * spring, 0, .091f * speed * Mathf.Sin(2 * turn));
            BrakeSteam(phase);
            // 연기는 뿜어져 나온 위치에 남는다. 6회 분사에 걸친 한 주기의 이음매도 연속이다.
            for (int i = 0; i < steam.Length; i++)
            {
                if (!Visible(steam[i], !VisualBudget.Economy || (i & 2) == 0)) continue;
                int side = (i & 1) == 0 ? -1 : 1;
                float age = Mathf.Repeat(phase * 6f + i / (float)steam.Length, 1f);
                float old = -KineticMotion.TrainTravel * Mathf.Cos(turn - age * Mathf.PI / 3);
                steam[i].localPosition = new Vector3(side * (StackX + age * 1.3f), -.22f + age * 3.8f,
                    StackZ + old - travel);
                steam[i].localRotation = Quaternion.Euler(18f * age, side * age * 131, -side * age * 46);
                float size = (.24f + age * (.54f + speed * .31f)) * Mathf.Clamp01((1f - age) * 4);
                steam[i].localScale = Vector3.one * size;
            }
        }

        private static bool Visible(Transform part, bool active)
        {
            if (part.gameObject.activeSelf != active) part.gameObject.SetActive(active);
            return active;
        }

        private void BrakeSteam(float phase)
        {
            // 제동 직전 내뿜은 수증기는 정차 직후까지 차체 아래 양옆으로 퍼진다.
            const float span = KineticMotion.TrainPeriod * .5f;
            float sample = Mathf.Repeat(phase * KineticMotion.TrainPeriod + TransitSound.BrakeLead, span);
            for (int i = 0; i < jets.Length; i++)
            {
                float age = (sample - (i / 2) * 5) / RoomSession.TickRate;
                if (!Visible(jets[i], age > 0 && age < 1 && (!VisualBudget.Economy || i < 2))) continue;
                int side = (i & 1) == 0 ? -1 : 1;
                jets[i].localPosition = new Vector3(side * (3.56f + age * 3.09f), -2.53f + age * age * 2.04f,
                    StackZ - age * 1.1f);
                float puff = Mathf.Sin(age * Mathf.PI);
                jets[i].localScale = new Vector3(1.38f, .62f + age * .47f, .73f) * puff;
                jets[i].localRotation = Quaternion.Euler(0, 0, side * age * 43);
            }
        }

        // 수명·초기 속도를 분리하는 Kvant/Spray의 원리. 위치를 적분하지 않고 표시 시각에서 직접 계산한다.
        // 수신 보정이나 되감기 후에도 이전 먼지나 조각이 남지 않으며 입자에 충돌체를 만들지 않는다.
        private void Fragments(float phase, float failure)
        {
            const float duration = (float)KineticMotion.TowerPeriod / RoomSession.TickRate;
            float seconds = (phase - .66f) * duration;
            // 부모 탑이 내려간 만큼 보정해 먼지가 옥상 높이에 남았다가 흩어지게 한다.
            float surface = 14 * failure;
            for (int i = 0; i < shards.Length; i++)
            {
                float t = seconds - (i % 3) * .043f;
                if (!Visible(shards[i], t > 0 && t < 1.19f && (!VisualBudget.Economy || i < 4))) continue;
                var side = Quaternion.Euler(0, i * 90, 0);
                float along = (i < 4 ? -1 : 1) * (1.37f + t * .57f);
                float height = surface - .23f + (3.8f + i % 4 * .85f) * t - 11.5f * t * t;
                shards[i].localPosition = side * new Vector3(along, height, 4.18f + t * 1.76f);
                shards[i].localRotation = side * Quaternion.Euler(254 * t, 175 * t, along * 114 * t);
                float size = (.74f + .13f * (i % 4)) * Mathf.Clamp01((1.19f - t) * 3.9f);
                shards[i].localScale = Vector3.one * size;
            }
            for (int i = 0; i < dust.Length; i++)
            {
                float t = seconds - (i % 2) * .11f;
                if (!Visible(dust[i], t > 0 && t < 1.48f && (!VisualBudget.Economy || i % 2 == 0))) continue;
                var side = Quaternion.Euler(0, i * 90, 0);
                dust[i].localPosition = side * new Vector3(.87f * Mathf.Sin(i * 2 + t * 3),
                    surface - .67f + 1.29f * t, 4.03f + t * .72f);
                dust[i].localRotation = side * Quaternion.Euler(0, 0, 8 * Mathf.Sin(i + t * 4));
                float size = Mathf.Clamp01(4.5f * t) * Mathf.Clamp01((1.48f - t) * 1.34f);
                dust[i].localScale = new Vector3(1.14f + t * .8f, .69f + t * .65f, 1 + t * .61f) * size;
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
            Fragments(phase, failure);
            float t = Mathf.Clamp01((phase - .52f) / .14f);
            float tremor = warning ? Mathf.Sin(t * 10 * Mathf.PI) * t : 0;
            caution.localScale = new Vector3(1 + .025f * tremor, 1, 1 + .025f * tremor);
            // 경고 마지막에 바깥 유리창만 번갈아 들썩인다. 밟을 수 있는 옥상은
            // 움직이지 않으므로 고정된 물리 상판과 화면이 어긋나지 않는다.
            float rattle = warning ? tremor * t : 0;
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
                        -5.9f - (2.29f - i * .22f + j * .28f) * failure + .23f * rattle * dir,
                        4.16f + burst * scatter + .12f * tremor * dir);
                    wall.localRotation = facing * Quaternion.Euler(-19 * burst * scatter - 4f * rattle * sign,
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
