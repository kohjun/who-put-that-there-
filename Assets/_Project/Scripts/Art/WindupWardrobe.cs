using UnityEngine;

namespace WhoPutThatThere
{
    // 원본 Windup023 에셋은 그대로 둔다. 새 파츠만 첫 요청에 제작해 모든 로봇과 미리보기에서 공유한다.
    internal static class WindupWardrobe
    {
        private const int Ink = 0, Gold = 1, Cream = 2, Rubber = 4, Rose = 6, Light = 8, Teal = 11;
        private static readonly Mesh[] Extras = new Mesh[9 + 2 * RoomOutfit.SetCount];
        private static readonly Vector3 Face = new Vector3(90, 0, 0);

        internal static Mesh Head(WindupSkin skin, int index) => index < 4 ? skin.hats[index]
            : index < RoomOutfit.HeadCount ? Extra(index - 4) : Extra(9 + index - RoomOutfit.HeadCount);
        internal static Mesh Eyes(WindupSkin skin, int index) => index < 3 ? skin.eyes[index] : Extra(index + 1);
        internal static Mesh Suit(WindupSkin skin, int index) => index < 3 ? skin.patches[index]
            : index < RoomOutfit.SuitCount ? Extra(index + 3) : Extra(9 + RoomOutfit.SetCount + index - RoomOutfit.SuitCount);

        // 전시용 복제본은 평소 눈, 꾸미기 눈 또는 연기 중인 눈을 물려받을 수 있다.
        internal static bool KnownEyes(WindupSkin skin, Mesh mesh) => mesh &&
            (System.Array.IndexOf(skin.eyes, mesh) >= 0 || mesh == Extras[4] || mesh == Extras[5] || WindupFace.Contains(mesh));

        private static Mesh Extra(int id)
        {
            if (Extras[id]) return Extras[id];
            var mould = new ToyMould();
            if (id <= 3) Helmet(mould, id);
            else if (id <= 5) Expression(mould, id);
            else if (id <= 8) Jacket(mould, id);
            else if (id < 9 + RoomOutfit.SetCount) Cap(mould, id - 9);
            else ClubPin(mould, id - 9 - RoomOutfit.SetCount);
            return Extras[id] = Finish(mould, "WindupPart_" + id);
        }

        internal static Mesh Finish(ToyMould mould, string name)
        {
            var mesh = mould.Finish(name);
            // 장치 팔레트 UV를 로봇의 16색 팔레트로 변환한다.
            var uv = mesh.uv;
            for (int i = 0; i < uv.Length; i++) uv[i].x *= .5f;
            mesh.uv = uv;
            mesh.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            return mesh;
        }

        private static void Helmet(ToyMould m, int kind)
        {
            switch (kind)
            {
                case 0: // 사탕 왕관. 금테 뒤쪽은 안테나를 피한다.
                    m.Ring(Gold, new Vector3(0, .504f, .07f), .223f, .168f, .128f, default, 16);
                    m.Ring(Rose, new Vector3(0, .532f, .07f), .226f, .217f, .03f, default, 16);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f;
                        var spoke = Quaternion.Euler(0, a, 0) * Vector3.forward;
                        m.Box(Gold, new Vector3(0, .59f, .07f) + .195f * spoke,
                            new Vector3(.138f, .138f, .047f), new Vector3(0, a, 45), true);
                        m.Bezel(i % 2 == 0 ? Rose : Teal, new Vector3(0, .662f, .07f) + .195f * spoke,
                            .037f, 0, .052f, new Vector3(90, a, 0), 12);
                    }
                    break;
                case 1: // 방송용 헤드셋
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var axis = new Vector3(0, 0, 90);
                        m.Ring(Rubber, new Vector3(s * .535f, 0, .015f), .184f, 0, .126f, axis);
                        m.Ring(Teal, new Vector3(s * .618f, 0, .015f), .159f, 0, .074f, axis);
                        m.Ring(Light, new Vector3(s * .656f, 0, .015f), .116f, .082f, .011f, axis);
                        m.Box(Ink, new Vector3(s * .488f, .206f, .018f), new Vector3(.065f, .34f, .109f),
                            new Vector3(0, 0, s * 26), true);
                    }
                    m.Box(Ink, new Vector3(-.485f, -.136f, .24f), new Vector3(.032f, .032f, .475f),
                        new Vector3(21, 21, 0));
                    m.Box(Teal, new Vector3(-.39f, -.223f, .466f), new Vector3(.122f, .083f, .074f), default, true);
                    break;
                case 2: // 새싹
                    m.Ring(Teal, new Vector3(0, .563f, .084f), .026f, 0, .23f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var center = new Vector3(s * .111f, .679f + s * .019f, .084f);
                        var tilt = new Vector3(0, 0, s * 34);
                        m.Box(Teal, center, new Vector3(.287f, .103f, .104f), tilt, true);
                        m.Box(Light, center + Vector3.forward * .051f, new Vector3(.183f, .018f, .011f), tilt);
                    }
                    break;
                case 3: // 리본
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var point = new Vector3(-.194f + .127f * s, .438f, .243f);
                        m.Box(Rose, point, new Vector3(.213f, .192f, .119f), new Vector3(0, 0, s * 23), true);
                        m.Ring(Cream, point + new Vector3(s * .034f, 0, .061f), .035f, 0, .014f, Face, 9);
                    }
                    m.Box(Gold, new Vector3(-.194f, .438f, .27f), new Vector3(.136f, .136f, .107f),
                        new Vector3(0, 0, 45), true);
                    break;
            }
        }

        // 모자와 등표는 기존 장식 슬롯 두 개를 쓴다. 오른쪽 뒤의 신호등과 눈 앞은 비운다.
        private static void Cap(ToyMould m, int set)
        {
            const int Orange = 9;
            switch (set)
            {
                case 0: // 비행 고글과 귀 뒤쪽 꼬리날개
                    m.Box(Ink, new Vector3(0, .437f, .247f), new Vector3(.634f, .081f, .11f), default, true);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var eye = new Vector3(s * .151f, .504f, .299f);
                        m.Hoop(Gold, eye, .12f, .026f, 14);
                        m.Oval(Ink, eye, new Vector3(.115f, .115f, .038f), 12);
                        m.Oval(Cream, eye + new Vector3(.032f, .044f, .033f), new Vector3(.021f, .021f, .01f), 7, 4);
                        var front = new Vector3(s * .292f, .438f, .228f);
                        m.Spar(Ink, front, new Vector3(s * .485f, .249f, .109f), .078f);
                        m.Spar(Cream, new Vector3(s * .445f, .247f, .098f), new Vector3(s * .69f, .345f, -.085f), .079f);
                        m.Spar(Gold, new Vector3(s * .454f, .196f, .108f), new Vector3(s * .611f, .225f, -.068f), .061f);
                    }
                    break;
                case 1: // 둥근 복어 모자. 양옆 지느러미는 뒤에서도 보인다.
                    m.Lathe(new Vector3(-.029f, .412f, .052f), 20,
                        (0, 0, Cream), (.004f, .232f, Cream), (.086f, .266f, Cream),
                        (.116f, .262f, Orange), (.216f, .205f, Orange), (.272f, .12f, Orange), (.288f, 0, Orange));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Oval(Teal, new Vector3(-.029f + s * .286f, .534f, .031f),
                            new Vector3(.131f, .053f, .084f), 10, 5);
                        var eye = new Vector3(-.029f + s * .118f, .556f, .268f);
                        m.Oval(Ink, eye, new Vector3(.034f, .048f, .032f), 8, 5);
                        m.Oval(Cream, eye + new Vector3(.008f, .016f, .025f), Vector3.one * .011f, 6, 4);
                    }
                    m.Ring(Ink, new Vector3(-.029f, .51f, .313f), .05f, 0, .017f, Face, 10);
                    m.Hoop(Teal, new Vector3(-.029f, .51f, .32f), .047f, .021f, 12);
                    break;
                case 2: // 한쪽으로 치우친 기관사 제복 모자
                    var hub = new Vector3(-.078f, .428f, .059f);
                    m.Lathe(hub, 22, (0, 0, Ink), (.01f, .275f, Ink), (.08f, .28f, Ink),
                        (.112f, .285f, Gold), (.164f, .345f, Teal), (.199f, .328f, Teal),
                        (.222f, .28f, Teal), (.244f, 0, Teal));
                    m.Oval(Ink, hub + new Vector3(0, .031f, .272f), new Vector3(.286f, .039f, .152f), 14, 5);
                    m.Ring(Gold, hub + new Vector3(0, .145f, .311f), .078f, 0, .036f, Face, 12);
                    m.Oval(Cream, hub + new Vector3(0, .145f, .33f), new Vector3(.044f, .044f, .021f), 10, 5);
                    break;
            }
        }

        private static void ClubPin(ToyMould m, int set)
        {
            int color = set == 0 ? Cream : set == 1 ? Teal : Gold;
            var pin = new Vector3(0, -.286f, .297f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(color, new Vector3(s * .154f, -.377f, -.203f), new Vector3(.137f, .054f, .068f),
                    new Vector3(0, s * -30, s * (set == 0 ? 27 : set == 1 ? -32 : 0)), true);
            }
            if (set == 0)
            {
                for (int s = -1; s <= 1; s += 2)
                    m.Spar(Cream, pin, pin + new Vector3(s * .143f, .052f, -.033f), .062f);
                m.Ring(Gold, pin, .064f, 0, .076f, Face, 8);
            }
            else if (set == 1)
            {
                m.Hoop(Teal, pin, .09f, .034f, 16);
                for (int i = 0; i < 4; ++i)
                    m.Hoop(Cream, pin, .09f, .037f, 2, 90 * i - 22.5f, 45);
            }
            else
            {
                for (int s = -1; s <= 1; s += 2)
                    m.Box(Ink, pin + Vector3.right * (s * .067f), new Vector3(.099f, .099f, .054f),
                        new Vector3(0, 0, 45), true);
                m.Ring(Gold, pin, .043f, 0, .078f, Face, 8);
            }
        }

        private static void Expression(ToyMould m, int kind)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var at = new Vector3(.15f * s, 0, .012f);
                if (kind == 4)
                {
                    m.Ring(Light, at, .069f, .039f, .021f, Face, 16);
                    m.Ring(Cream, at + new Vector3(.029f, .04f, .012f), .019f, 0, .007f, Face, 7);
                }
                else
                {
                    m.Box(Rose, at - .012f * Vector3.up, new Vector3(.084f, .084f, .023f), new Vector3(0, 0, 45));
                    for (int i = -1; i <= 1; i += 2)
                        m.Ring(Rose, at + new Vector3(i * .03f, .018f, i * .002f), .042f, 0, .024f, Face, 12);
                    m.Ring(Cream, at + new Vector3(.031f, .032f, .016f), .012f, 0, .005f, Face, 7);
                }
            }
        }

        private static void Jacket(ToyMould m, int kind)
        {
            int color = kind == 6 ? Rose : kind == 7 ? Teal : Gold;
            // 앞 배지와 뒤쪽의 작업띠를 같은 메시로 만들어 추격 시점에서도 무늬를 구분한다.
            m.Box(Rubber, new Vector3(0, -.27f, .288f), new Vector3(.257f, .16f, .037f), default, true);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Bezel(Cream, new Vector3(.178f * s, -.312f, -.255f), .021f, 0, .012f, Face, 10);
                m.Box(color, new Vector3(.175f * s, -.31f, -.211f),
                    new Vector3(.061f, .184f, .084f), new Vector3(0, 0, 20 * s), true);
            }
            var at = new Vector3(0, -.271f, .316f);
            if (kind == 6)
            {
                m.Box(Rose, at, new Vector3(.21f, .123f, .024f), default, true);
                for (int i = 0; i < 2; i++)
                    m.Box(Cream, at + Vector3.forward * (.014f + i * .002f), new Vector3(.102f, .038f, .012f),
                        new Vector3(0, 0, i * 90));
            }
            else if (kind == 7)
            {
                for (int i = -2; i <= 2; i++)
                    m.Box(i == 0 ? Light : Teal, at + Vector3.right * (.042f * i),
                        new Vector3(.026f, .041f + .04f * (2 - Mathf.Abs(i)), .014f));
            }
            else
            {
                for (int i = -2; i <= 2; i++)
                for (int j = -1; j <= 1; j++)
                    m.Box((i + j) % 2 == 0 ? Gold : Cream, at + new Vector3(.043f * i, .043f * j, 0),
                        new Vector3(.041f, .041f, .015f));
            }
        }
    }
}
