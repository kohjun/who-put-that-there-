using UnityEngine;

namespace WhoPutThatThere
{
    // 기존 Eyes 한 장을 잠시 바꾼다. 표정마다 공유 메시 한 개만 만들고 렌더러와 재질을 늘리지 않는다.
    internal static class WindupFace
    {
        private const int Light = 8, Highlight = 5, Gold = 1, Rose = 6;
        private static readonly Vector3 Normal = new Vector3(90, 0, 0);
        private static readonly Mesh[] Expressions = new Mesh[(int)RobotMood.Sad + 1];

        internal static Mesh Get(RobotMood mood)
        {
            if (mood == RobotMood.Outfit) return null;
            int index = (int)mood;
            if (Expressions[index]) return Expressions[index];

            var m = new ToyMould();
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = new Vector3(.15f * side, 0, .012f);
                switch (mood)
                {
                    case RobotMood.Wink:
                        if (side < 0)
                        {
                            Stroke(m, eye, .117f, .033f, -8);
                            Stroke(m, eye + new Vector3(-.045f, .018f, .001f), .036f, .022f, -36);
                        }
                        else
                        {
                            m.Oval(Light, eye, new Vector3(.048f, .071f, .018f), 10, 5);
                            Glint(m, eye);
                        }
                        break;
                    case RobotMood.Laugh:
                        // 웃을 때는 양쪽 눈꼬리가 함께 내려간다.
                        for (int half = -1; half <= 1; half += 2)
                            Stroke(m, eye + new Vector3(.034f * half, .004f, .001f * half),
                                .085f, .035f, -half * 36);
                        break;
                    case RobotMood.Star:
                        m.Box(Gold, eye, new Vector3(.092f, .092f, .018f), new Vector3(0, 0, 45));
                        Stroke(m, eye + .004f * Vector3.forward, .143f, .031f, 90);
                        Stroke(m, eye + .006f * Vector3.forward, .126f, .031f, 0);
                        m.Ring(Highlight, eye + new Vector3(.084f * side, .065f, 0), .016f, 0, .012f, Normal, 6);
                        break;
                    case RobotMood.Wide:
                        m.Ring(Light, eye, .079f, .053f, .019f, Normal, 16);
                        m.Ring(Highlight, eye, .026f, 0, .018f, Normal, 10);
                        Glint(m, eye);
                        break;
                    case RobotMood.Focus:
                        Stroke(m, eye + .022f * Vector3.up, .139f, .034f, 21 * side);
                        m.Ring(Light, eye - .011f * Vector3.up, .034f, 0, .016f, Normal, 12);
                        break;
                    case RobotMood.Squeeze:
                        for (int half = -1; half <= 1; half += 2)
                            Stroke(m, eye + new Vector3(0, .029f * half, .001f * half),
                                .11f, .031f, 31 * side * half);
                        break;
                    case RobotMood.Dizzy:
                        Stroke(m, eye, .145f, .04f, -45, Rose);
                        Stroke(m, eye + .002f * Vector3.forward, .145f, .04f, 45);
                        break;
                    case RobotMood.Sad:
                        Stroke(m, eye, .124f, .032f, -18 * side);
                        if (side > 0)
                            m.Oval(Highlight, eye + new Vector3(.035f, -.071f, 0),
                                new Vector3(.017f, .031f, .013f), 8, 4);
                        break;
                }
            }
            return Expressions[index] = WindupWardrobe.Finish(m, "Visor_" + mood);
        }

        private static void Glint(ToyMould m, Vector3 eye) =>
            m.Ring(Highlight, eye + new Vector3(.035f, .051f, .014f), .021f, 0, .01f, Normal, 8);

        private static void Stroke(ToyMould m, Vector3 center, float span, float width, float angle, int color = Light)
        {
            var tilt = new Vector3(0, 0, angle);
            m.Box(color, center, new Vector3(span, width, .012f), tilt);
            var tip = Quaternion.Euler(tilt) * Vector3.right * (.5f * span);
            m.Ring(color, center - tip, width * .5f, 0, .0128f, Normal, 8);
            m.Ring(color, center + tip, width * .5f, 0, .0128f, Normal, 8);
        }
    }
}
