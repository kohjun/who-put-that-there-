using UnityEngine;

namespace WhoPutThatThere
{
    // 기존 Eyes 한 장을 잠시 바꾼다. 표정마다 공유 메시 한 개만 만들고 렌더러와 재질을 늘리지 않는다.
    internal static class WindupFace
    {
        private const int Light = 8, Highlight = 5, Gold = 1, Glass = 10, Rose = 6;
        private static readonly Mesh[] Expressions = new Mesh[(int)RobotMood.Sad + 1];

        internal static bool Contains(Mesh mesh) => mesh && System.Array.IndexOf(Expressions, mesh) >= 0;

        internal static Mesh Get(RobotMood mood)
        {
            if (mood == RobotMood.Outfit) return null;
            int index = (int)mood;
            if (Expressions[index]) return Expressions[index];

            var m = new ToyMould();
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = new Vector3(.15f * side, 0, .014f);
                // 바깥 눈꼬리부터 안쪽까지 좌우를 반전한다. 광원 반사는 같은 방향에 둔다.
                Vector3 Point(float x, float y, float z = 0) => eye + new Vector3(side * x, y, z);
                // 기쁜 순간에만 바이저의 바깥쪽 두 곳에 짧은 분홍 표시등을 켠다.
                // 같은 표정 메시 안에 넣어 로봇마다 렌더러나 재질을 늘리지 않는다.
                if (mood is RobotMood.Laugh or RobotMood.Wink)
                    m.Iris(Rose, Point(.064f, -.073f, .003f), .038f, .017f, 12);
                switch (mood)
                {
                    case RobotMood.Wink:
                        if (side < 0)
                        {
                            m.Lid(Light, Point(-.065f, .006f), Point(0, .072f), Point(.075f, -.012f), .023f);
                            m.Lid(Light, Point(.025f, .017f), Point(.05f, .017f), Point(.074f, .038f), .013f);
                        }
                        else
                        {
                            m.Iris(Light, eye, .055f, .089f);
                            m.Iris(Highlight, Point(.023f, .042f, .004f), .021f, .027f);
                            m.Iris(Glass, Point(-.005f, -.009f, .002f), .024f, .044f);
                            m.Iris(Highlight, Point(.008f, .017f, .005f), .012f, .015f, 10);
                        }
                        break;
                    case RobotMood.Laugh:
                        m.Lid(Light, Point(-.071f, -.012f), Point(-.01f, .139f), Point(.077f, -.019f), .026f);
                        break;
                    case RobotMood.Star:
                        m.Iris(Gold, eye, .103f, .103f, 10, .56f);
                        m.Iris(Highlight, Point(0, 0, .004f), .063f, .063f, 10, .56f);
                        break;
                    case RobotMood.Wide:
                        m.Iris(Light, eye, .083f, .098f);
                        m.Iris(Glass, Point(0, 0, .003f), .05f, .063f);
                        m.Iris(Highlight, Point(0, 0, .006f), .021f, .028f);
                        m.Iris(Highlight, eye + new Vector3(.042f, .053f, .008f), .023f, .023f);
                        break;
                    case RobotMood.Focus:
                        m.Iris(Light, Point(.003f, -.009f), .043f, .045f);
                        m.Lid(Light, Point(-.068f, -.012f), Point(.018f, .026f), Point(.068f, .062f), .021f);
                        break;
                    case RobotMood.Squeeze:
                        for (int half = -1; half <= 1; half += 2)
                            m.Lid(Highlight, Point(-.063f, 0), Point(.015f, .013f * half),
                                Point(.062f, .059f * half), .019f);
                        break;
                    case RobotMood.Dizzy:
                        m.Coil(side < 0 ? Rose : Light, eye, side);
                        break;
                    case RobotMood.Sad:
                        m.Lid(Light, Point(-.063f, .035f), Point(.004f, -.054f), Point(.071f, -.019f), .021f);
                        if (side > 0) m.Iris(Highlight, Point(.055f, -.079f), .018f, .029f, 12);
                        break;
                }
            }
            return Expressions[index] = WindupWardrobe.Finish(m, "Visor_" + mood);
        }
    }
}
