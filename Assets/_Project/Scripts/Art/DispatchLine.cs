using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class FactoryDocks
    {
        // 출발장 양옆의 태엽 신호기와 분류장 하부를 하나로 굽는다. 이동과 건설 판정은
        // 기존 발판이 소유한다. 덧붙이는 부품에는 콜라이더와 움직이는 스크립트가 없다.
        private static Mesh DispatchLine(Transform course)
        {
            var m = new ToyMould();
            bool any = false;
            foreach (var box in course.GetComponentsInChildren<BoxCollider>(true))
            {
                var deck = box.transform;
                if (deck.name != "Deck" || !deck.parent || deck.parent.rotation != course.rotation ||
                    !deck.parent.Find("Chassis") || !deck.parent.Find("Bumper") ||
                    !deck.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                    filter.sharedMesh.name != "Cube" || !deck.TryGetComponent<MeshRenderer>(out var paint) ||
                    !paint.sharedMaterial || !paint.sharedMaterial.name.StartsWith("Toy_", System.StringComparison.Ordinal))
                    continue;
                var size = deck.localScale;
                if (size.x < 3 || size.z < 4 || !Mathf.Approximately(size.y, .68f)) continue;
                var p = course.InverseTransformPoint(deck.parent.position);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (deck.parent.name == "FirstHop" && size.x >= 12)
                        DispatchPost(m, p + new Vector3(side * (size.x * .5f + 1.12f), 0, .47f), side);
                    if (deck.parent.name == "LaunchPlaza" && size.x >= 20 && size.z >= 14)
                        StartingGrid(m, p, side);
                    if (size.x >= 9) Hangar(m, p, size, side);
                    else if (deck.parent.name.StartsWith("Piston", System.StringComparison.Ordinal))
                    {
                        var strut = p + new Vector3(side * (size.x * .5f - .32f), -1.45f, 0);
                        m.Box(Blue, strut, new Vector3(.47f, .45f, size.z - 1), rounded: true);
                        for (int j = -1; j <= 1; ++j)
                            m.Box(Gold, strut + new Vector3(0, 0, j), new Vector3(.55f, .52f, .42f));
                    }
                }
                any = true;
            }
            return any ? m.Finish("DispatchLine") : null;
        }

        private static void StartingGrid(ToyMould m, Vector3 p, int side)
        {
            // 체크 선, 출발 위치, 점프 표시와 겹치지 않는 바깥 차선에만 색을 입힌다.
            float lane = side * 5.76f;
            m.Box(Blue, p + new Vector3(lane, .002f, -.66f), new Vector3(.52f, .008f, 11.6f));
            for (int i = 0; i < 9; ++i)
                m.Box(Ivory, p + new Vector3(lane, .009f, i * 1.26f - 5.7f),
                    new Vector3(.4f, .006f, .6f), new Vector3(0, side * -22, 0));
            for (int i = 0; i < 3; ++i)
            {
                var badge = p + new Vector3(side * 3.51f, .001f, -2.5f + i);
                for (int tip = -1; tip <= 1; tip += 2)
                    m.Box(Ink, badge + new Vector3(tip * .55f, 0, -.15f),
                        new Vector3(1.075f, .006f, .22f), new Vector3(0, tip * 31, 0));
            }
        }

        // 발판 위를 비워 두고 양옆에 큰 태엽과 두 개의 날개를 단다.
        private static void DispatchPost(ToyMould m, Vector3 p, int s)
        {
            m.Box(Ink, p + new Vector3(-s * .88f, -.82f, 0), new Vector3(1.97f, .76f, 1.33f), rounded: true);
            m.Ring(Orange, p, .72f, 0, 2.48f, sides: 12);
            m.Ring(Ink, p + Vector3.up * .93f, .73f, 0, .25f, sides: 12);
            m.Ring(Gold, p + Vector3.up * 1.34f, .54f, 0, .59f, sides: 12);
            m.Ring(Ivory, p + Vector3.up * 1.87f, .37f, 0, .7f, sides: 12);
            var axis = new Vector3(90, 0, 0);
            var hub = p + new Vector3(.37f * s, 3.04f, 0);
            for (int i = 0; i < 3; ++i)
            {
                var wing = hub + new Vector3((1.74f - .19f * i) * s, .72f - i * .54f, .18f);
                m.Box(i == 1 ? Mint : Ivory, wing, new Vector3(2.47f - i * .37f, .5f, .54f),
                    new Vector3(0, 0, 21 * s), true);
            }
            m.Ring(Blue, hub, 1.24f, 0, .56f, axis, 24);
            m.Ring(Gold, hub, 1.09f, .84f, .84f, axis, 24);
            m.Ring(Ink, hub, .88f, 0, .75f, axis, 24);
            // 정면에서 로봇의 등과 같은 두 고리 손잡이로 보인다.
            for (int i = -1; i <= 1; i += 2)
            {
                m.Ring(Aqua, hub + new Vector3(.316f * i, .13f, -.41f), .36f, .2f, .1f, axis, 16);
                m.Box(Orange, hub + new Vector3(0, i * .86f, -.43f), new Vector3(.26f, .16f, .09f));
            }
            m.Box(Aqua, hub + new Vector3(0, -.33f, -.42f), new Vector3(.17f, .59f, .1f));
        }

        private static void Hangar(ToyMould m, Vector3 p, Vector3 size, int s)
        {
            // 발판마다 다른 폭에 맞춰 정비창 창문 개수만 바꾼다. 아래에서 봐도 상판 밖으로 나가지 않는다.
            var rail = p + new Vector3(0, -1.7f, s * (size.z * .5f - .62f));
            m.Box(Blue, rail, new Vector3(size.x * .84f, 1.03f, 1), rounded: true);
            m.Box(Ink, rail + Vector3.down * .59f, new Vector3(size.x * .74f, .23f, .73f));
            int count = Mathf.Clamp(Mathf.RoundToInt(size.x / 2), 4, 11);
            for (int j = 0; j < count; j++)
            {
                float x = ((j + .5f) / count - .5f) * size.x * .72f;
                var window = rail + new Vector3(x, 0, .49f * s);
                m.Box(Ink, window, new Vector3(1.1f, .58f, .12f));
                m.Box((j & 3) == 1 ? Gold : Aqua, window + Vector3.forward * (.065f * s),
                    new Vector3(.88f, .34f, .04f));
            }
        }
    }
}
