using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    /// <summary>공장 조립 라인의 진행 방향은 +Z, 각 발판의 기준점은 상단 중앙이다.</summary>
    public static class SkyFactoryBuilder
    {
        public static Vector3 Spawn => new Vector3(0f, 0.12f, 0f);
        public static Vector3 Finish => new Vector3(0f, 0f, 112f);
        public static Vector3 FinishSize => new Vector3(22f, 5f, 2f);

        const string Ink = "23345A";
        const string White = "FFFDF3";
        const string Cream = "FFF3D6";
        const string Aqua = "80EBCB";
        const string Teal = "0CABA7";
        const string Sky = "89D9FF";
        const string Blue = "3188D9";
        const string Gold = "FFCA36";
        const string Orange = "FF843E";
        const string Red = "F65558";

        public static void Build(Transform parent)
        {
            BuildLaunch(Group(parent, "01_Launch"));
            BuildJunction(Group(parent, "02_Sorter"));
            BuildDetour(Group(parent, "03_MintBelt"));
            BuildShortcut(Group(parent, "04_Stampers"));
            BuildBridge(Group(parent, "05_SkyRail"));
            BuildFinale(Group(parent, "06_Packing"));
            BuildScenery(Group(parent, "07_Horizon"));
        }

        static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        // 발판마다 충돌체는 상판 하나만 둔다. 표식, 리벳, 하부 기계는 연출용이다.
        static Transform Deck(Transform parent, string name, float x, float from, float to,
            float width, string surface, string rim, float height = 0f)
        {
            var deck = Group(parent, name);
            deck.localPosition = new Vector3(x, height, (from + to) * 0.5f);
            float length = to - from;
            Art.Box(deck, "Deck", new Vector3(0, -0.34f, 0),
                new Vector3(width, 0.68f, length), surface).AddComponent<BoxCollider>();
            Art.Box(deck, "Bumper", new Vector3(0, -0.86f, 0),
                new Vector3(width - 0.08f, 0.36f, length - 0.08f), rim);
            Art.Box(deck, "Chassis", new Vector3(0, -1.16f, 0),
                new Vector3(width - 0.48f, 0.24f, length - 0.48f), Ink);

            if (width >= 9f)
            {
                for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    var corner = new Vector3(side * (width * 0.5f - 0.45f), -0.5f, end * (length * 0.5f - 0.48f));
                    Art.Drum(deck, "Rivet", corner, new Vector3(0.78f, 1.02f, 0.78f), rim);
                }
            }
            return deck;
        }

        static void Arrow(Transform deck, float x, float z, string color, float yaw = 0f)
        {
            var arrow = Group(deck, "Chevron");
            arrow.localPosition = new Vector3(x, 0f, z);
            arrow.localRotation = Quaternion.Euler(0, yaw, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                // 꼭짓점이 겹치는 두 상면을 3mm 분리해 깊이 충돌을 피한다.
                var wing = Art.Box(arrow, "Wing", new Vector3(side * 0.5f, side > 0 ? .003f : 0f, 0f),
                    new Vector3(1.21f, 0.022f, 0.31f), color);
                wing.transform.localRotation = Quaternion.Euler(0, side * 31f, 0);
            }
        }

        static void JumpMark(Transform deck, float edge, float width, string stripe = Gold)
        {
            // 끝선 안쪽의 안전색 띠로 뛰어야 할 곳과 걸어갈 곳을 구분한다.
            Art.Box(deck, "TakeOff", new Vector3(0f, 0f, edge - 0.34f),
                new Vector3(width - 0.2f, 0.02f, 0.35f), stripe);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 2; i++)
            {
                var mark = Art.Box(deck, "Caution", new Vector3(side * (width * 0.5f - 0.51f - i * 0.66f),
                    0.01f, edge - 0.34f), new Vector3(0.29f, 0.02f, 0.46f), Ink);
                mark.transform.localRotation = Quaternion.Euler(0, side * 28f, 0);
            }
        }

        static void BuildLaunch(Transform root)
        {
            var start = Deck(root, "LaunchPlaza", 0, -7, 7, 20, Cream, Orange);
            for (int side = -1; side <= 1; side += 2)
            {
                Art.Box(start, "LaunchLane", new Vector3(side * 5.3f, 0, -0.5f),
                    new Vector3(0.24f, 0.02f, 12), Orange);
                for (int i = -1; i <= 1; ++i)
                    Arrow(start, side * 7.6f, i * 1.7f, Teal);
                Signal(start, side * 10.6f, 4, Teal);
            }
            Arrow(start, 0, 3.3f, Orange);
            Arrow(start, 0, 4.7f, Orange);
            JumpMark(start, 7, 12);

            var first = Deck(root, "FirstHop", 0, 8.5f, 15, 12, White, Blue);
            Arrow(first, 0, 0, Blue);
            Landing(first, 12, 6.5f, Blue);
            JumpMark(first, 3.25f, 10);
            var second = Deck(root, "SecondHop", 0, 16.5f, 22.5f, 10, White, Blue);
            Arrow(second, 0, 0, Blue);
            Landing(second, 10, 6, Blue);
            JumpMark(second, 3, 8);
        }

        // 도약선과 반대편 옆면의 색 띠는 낮은 추적 시점에서도 착지 폭을 보여 준다.
        static void Landing(Transform deck, float width, float depth, string color)
        {
            Art.Box(deck, "Landing", new Vector3(0, -.19f, -depth * .5f),
                new Vector3(width - .12f, .3f, .04f), color);
        }

        static void BuildJunction(Transform root)
        {
            var split = Deck(root, "SortingPlaza", 0, 24, 36, 30, Cream, Teal);
            Arrow(split, -5.6f, -1.25f, Teal, -67);
            Arrow(split, 5.6f, -1.25f, Blue, 67);
            LaneMark(split, -11, Teal, 1);
            LaneMark(split, 0, Orange, 3);
            LaneMark(split, 11, Blue, 2);
            JumpMark(split, 6, 3.6f);
        }

        // 진입로의 색상과 점 개수로 경로와 난이도를 함께 표시한다.
        static void LaneMark(Transform split, float x, string color, int difficulty)
        {
            Art.Box(split, "Lane", new Vector3(x, 0, 2.4f), new Vector3(3.6f, 0.016f, 4), color);
            Arrow(split, x, 3.15f, White);
            for (int i = 0; i < difficulty; i++)
            {
                float offset = (i - (difficulty - 1) * 0.5f) * 0.68f;
                Art.Drum(split, "Level", new Vector3(x + offset, 0, 1.4f), new Vector3(0.45f, 0.03f, 0.45f), White);
            }
        }

        static void BuildDetour(Transform root)
        {
            // 가장 긴 왼쪽 벨트는 점프 없이도 걸어서 건널 수 있다.
            Arrow(Deck(root, "Entry", -11, 36, 44, 6, Aqua, Teal), 0, 0, Teal);
            var outTurn = Deck(root, "OutTurn", -15, 44, 50, 14, Aqua, Teal);
            Arrow(outTurn, 3.5f, 0, Teal, -90);
            Arrow(outTurn, -4, 0, Teal);
            var belt = Deck(root, "OuterBelt", -19, 50, 54, 6, Aqua, Teal);
            Arrow(belt, 0, 0, Teal);
            // 외곽 띠를 따라 꺾이는 구간의 경계를 평면에서도 파악할 수 있다.
            Art.Box(outTurn, "OuterRail", new Vector3(-6.78f, 0, .1f), new Vector3(.32f, .02f, 5.8f), Teal);
            Art.Box(belt, "OuterRail", new Vector3(-2.78f, 0, 0), new Vector3(.32f, .02f, 4), Teal);
            var inTurn = Deck(root, "InTurn", -15, 54, 60, 14, Aqua, Teal);
            Art.Box(inTurn, "OuterRail", new Vector3(-6.78f, 0, -.1f), new Vector3(.32f, .02f, 5.8f), Teal);
            Arrow(inTurn, -3.5f, 0, Teal, 90);
            Arrow(inTurn, 4, 0, Teal);
            Arrow(Deck(root, "Exit", -11, 60, 68, 6, Aqua, Teal), 0, 0, Teal);
        }

        static void BuildShortcut(Transform root)
        {
            // 양쪽의 빈 공간은 추후 이동 발판을 놓을 수 있도록 비워 둔다.
            for (int i = 0; i < 4; i++)
            {
                float z = 38 + 7.5f * i;
                float lift = i == 1 || i == 2 ? 0.7f : 0.35f;
                var pad = Deck(root, "Piston" + (i + 1), 0, z, z + 5.5f, 3.6f, Gold, Orange, lift);
                Arrow(pad, 0, 0, Ink);
                Landing(pad, 3.6f, 5.5f, Ink);
                JumpMark(pad, 2.75f, 3.6f, Orange);
                Art.Drum(pad, "Plunger", new Vector3(0, -2.1f, 0), new Vector3(2.15f, 2, 2.15f), Sky);
                Art.Drum(pad, "Sleeve", new Vector3(0, -3.16f, 0), new Vector3(2.68f, 0.9f, 2.68f), Orange);
            }
        }

        static void BuildBridge(Transform root)
        {
            Arrow(Deck(root, "Entry", 11, 36, 44, 6, Sky, Blue), 0, 0, Blue);
            var rail = Deck(root, "NarrowBeam", 11, 44, 60, 2.4f, White, Blue);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(rail, "Edge", new Vector3(side * 1.05f, 0, 0), new Vector3(0.26f, 0.02f, 16), Red);
            for (int i = -1; i <= 1; i++)
                Art.Box(rail, "CenterLine", new Vector3(0, 0, i * 5), new Vector3(0.18f, 0.02f, 2), Blue);
            Arrow(Deck(root, "Exit", 11, 60, 68, 6, Sky, Blue), 0, 0, Blue);
        }

        static void BuildFinale(Transform root)
        {
            var merge = Deck(root, "Merge", 0, 68, 80, 30, Cream, Teal);
            Arrow(merge, -10, -1, Teal, 55);
            Arrow(merge, 10, -1, Blue, -55);
            Arrow(merge, 0, 2, Orange);
            var yard = Deck(root, "ObstacleYard", 0, 80, 94, 18, White, Blue);
            for (int side = -1; side <= 1; side += 2)
            {
                Signal(yard, side * 9.6f, 3.6f, Orange);
                Arrow(yard, side * 5.6f, 1.25f, Blue, -side * 42);
            }
            Arrow(yard, 0, 4.6f, Orange);
            JumpMark(yard, 7, 10);
            var hop = Deck(root, "LastHop", 0, 96, 102, 10, Gold, Orange);
            Arrow(hop, 0, 0, Ink);
            Landing(hop, 10, 6, Ink);
            JumpMark(hop, 3, 8, Orange);

            var goal = Deck(root, "FinishPlaza", 0, 104, 120, FinishSize.x, Aqua, Teal);
            Art.Box(goal, "Line", Vector3.zero, new Vector3(22, 0.02f, 2), White);
            for (int i = 0; i < 22; i++)
                Art.Box(goal, "Check", new Vector3(-10.5f + i, 0.01f, i % 2 - 0.5f),
                    new Vector3(1, 0.02f, 1), Ink);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 11.8f;
                Art.Drum(goal, "Column", new Vector3(x, 2.4f, 0), new Vector3(1.5f, 7, 1.5f), Orange);
                Art.Ball(goal, "Beacon", new Vector3(x, 6, 0), Vector3.one * 2.15f, Gold);
                Art.Drum(goal, "Collar", new Vector3(x, 0.25f, 0), new Vector3(1.85f, 1, 1.85f), Ink);
                Arrow(goal, side * 4, -4.3f, Teal);
                // 도착 아치에 줄무늬를 이어 멀리서도 결승점을 알아볼 수 있게 한다.
                for (int i = 0; i < 6; ++i)
                    Art.Box(goal, "RaceStripe", new Vector3(side * (3.3f + i * 1.26f), 5.9f, -.5f),
                        new Vector3(.6f, 1.05f, .04f), White).transform.localRotation =
                        Quaternion.Euler(0, 0, -side * 23);
            }
            Art.Box(goal, "Arch", new Vector3(0, 5.9f, 0), new Vector3(23, 1.4f, 1), Red);
            Gear(goal, new Vector3(0, 6.4f, -0.8f), 0);
        }

        static void Signal(Transform parent, float x, float z, string color)
        {
            Art.Drum(parent, "Post", new Vector3(x, 0.95f, z), new Vector3(0.54f, 3.9f, 0.54f), Ink);
            Art.Drum(parent, "Sleeve", new Vector3(x, 1.2f, z), new Vector3(0.95f, 2.2f, 0.95f), color);
            Art.Ball(parent, "Light", new Vector3(x, 3, z), Vector3.one * 1.05f, Gold);
        }

        static void Gear(Transform parent, Vector3 center, float yaw)
        {
            var gear = Group(parent, "WindUpGear");
            gear.localPosition = center;
            gear.localRotation = Quaternion.Euler(0, yaw, 0);
            Art.Drum(gear, "Wheel", Vector3.zero, new Vector3(3.25f, 0.67f, 3.25f), Gold)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 4; i++)
                Art.Box(gear, "Teeth", Vector3.zero, new Vector3(0.67f, 4.05f, 0.52f), Gold)
                    .transform.localRotation = Quaternion.Euler(0, 0, i * 45);
            Art.Drum(gear, "Bearing", new Vector3(0, 0, -0.38f), new Vector3(2.24f, 0.18f, 2.24f), White)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            Art.Ball(gear, "Hub", new Vector3(0, 0, -0.5f), new Vector3(1.42f, 1.42f, 0.64f), Orange);
        }

        static void BuildScenery(Transform parent)
        {
            // 장식은 트랙 바깥에 배치해 카메라와 플레이어의 충돌 검사에서 제외한다.
            Factory(parent, new Vector3(-28, -4, 18), -48, Teal);
            Factory(parent, new Vector3(34, 2, 45), 55, Red);
            Factory(parent, new Vector3(-42, 3, 80), -41, Blue);
            Factory(parent, new Vector3(27, -5, 102), 45, Teal);
            Factory(parent, new Vector3(-10, 1, 153), -10, Orange);

            // 매번 같은 구도를 재현하도록 전역 난수는 쓰지 않는다.
            for (int i = 0; i < 7; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                Cloud(parent, new Vector3(side * (30 + (i % 3) * 8), 10 + i % 4 * 3, i * 25 - 14), 1.6f);
                Cloud(parent, new Vector3(-side * 23, -10 - i % 3, i * 20 + 4), 1.15f);
            }
        }

        static void Factory(Transform parent, Vector3 center, float yaw, string accent)
        {
            var island = Group(parent, "ToyWorks");
            island.localPosition = center;
            island.localRotation = Quaternion.Euler(0, yaw, 0);
            Art.Ball(island, "Float", new Vector3(0, -2, 0), new Vector3(16, 8.2f, 16), Blue);
            Art.Drum(island, "Rim", Vector3.zero, new Vector3(17, 2.2f, 17), Aqua);
            Art.Box(island, "Workshop", new Vector3(-1, 3, 0), new Vector3(10, 5, 7), Cream);
            Art.Box(island, "Roof", new Vector3(-1, 5.6f, 0), new Vector3(11, 1, 8), accent);
            Gear(island, new Vector3(-1, 3.3f, -3.7f), 0);
            for (int i = 0; i < 3; ++i)
                Art.Box(island, "Window", new Vector3(-6, 3.3f, -2 + i * 2), new Vector3(.1f, 2, 1.3f), Sky);

            for (int i = 0; i < 2; i++)
            {
                var foot = new Vector3(4, 0, i * 4 - 2);
                float h = 8 + i * 3;
                Art.Drum(island, "Flue", foot + Vector3.up * (h * 0.5f), new Vector3(2.5f, h, 2.5f), accent);
                Art.Drum(island, "Stripe", foot + Vector3.up * (h - 1.6f), new Vector3(2.55f, 1.1f, 2.55f), White);
                Art.Drum(island, "Cap", foot + Vector3.up * h, new Vector3(3.1f, 0.9f, 3.1f), Ink);
                Art.Ball(island, "Steam", foot + Vector3.up * (h + .9f), Vector3.one, White);
            }
        }

        static void Cloud(Transform parent, Vector3 center, float scale)
        {
            var cloud = Group(parent, "Cloud");
            cloud.localPosition = center;
            cloud.localScale = Vector3.one * scale;
            Art.Ball(cloud, "Base", Vector3.zero, new Vector3(12, 3.3f, 5), White);
            Art.Ball(cloud, "Puff", new Vector3(-1.6f, 1.1f, 0), new Vector3(5.7f, 5, 5.1f), White);
            Art.Ball(cloud, "Puff", new Vector3(1.85f, 0.8f, 0), new Vector3(4, 3.9f, 4.6f), White);
        }
    }
}
