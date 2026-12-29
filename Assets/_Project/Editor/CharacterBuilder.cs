using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    public static class CharacterBuilder
    {
        private const string Suit = "FF673D";
        private const string Cream = "FFF1D0";
        private const string Ink = "283960";
        private const string Honey = "FFD14C";
        private const string Mint = "80EBCB";

        public static void Build(Transform parent, PlayerMotor motor)
        {
            // 발바닥이 원점이다. 몸통 중앙의 별도 축을 돌려 다이빙 중에도 충돌체를 세워 둔다.
            var body = Joint(parent, "WindupRunner", new Vector3(0, .84f, 0));
            var panels = new List<Renderer>();
            void Paint(GameObject part) => panels.Add(part.GetComponent<Renderer>());

            Paint(Art.Ball(body, "Overalls", new Vector3(0, -.19f, 0), new Vector3(.67f, .64f, .54f), Suit));
            Art.Drum(body, "Collar", new Vector3(0, .015f, 0), new Vector3(.57f, .105f, .51f), Ink);
            Art.Ball(body, "Bib", new Vector3(0, -.17f, .225f), new Vector3(.33f, .3f, .11f), Ink);
            Art.Ball(body, "Indicator", new Vector3(0, -.145f, .273f), new Vector3(.105f, .105f, .03f), Mint);

            var head = Joint(body, "Head", new Vector3(0, .33f, 0));
            Art.Ball(head, "Shell", Vector3.zero, new Vector3(.89f, .73f, .71f), Cream);
            Art.Ball(head, "Visor", new Vector3(0, -.035f, .255f), new Vector3(.758f, .457f, .275f), Ink);
            Paint(Art.Ball(head, "HardHat", new Vector3(0, .19f, 0), new Vector3(.97f, .526f, .776f), Suit));
            Paint(Art.Ball(head, "Brim", new Vector3(0, .173f, .036f), new Vector3(1.02f, .081f, .886f), Suit));
            Art.Ball(head, "Crest", new Vector3(0, .216f, 0), new Vector3(.125f, .53f, .8f), Honey);
            var eyes = Joint(head, "Eyes", new Vector3(0, -.027f, .383f));
            for (int side = -1; side <= 1; side += 2)
            {
                Art.Ball(eyes, "Pixel", new Vector3(side * .137f, 0, 0), new Vector3(.065f, .138f, .039f), Mint);
                Art.Ball(head, "Earpiece", new Vector3(side * .428f, -.013f, 0), new Vector3(.112f, .242f, .242f), Ink);
            }

            // 후방에서도 캐릭터의 방향과 동작이 잘 보이는 경고 배지와 회전 태엽.
            Disc(head, "Badge", new Vector3(0, -.065f, -.324f), .255f, .102f, Ink);
            Art.Box(head, "Mark", new Vector3(0, -.031f, -.379f), new Vector3(.044f, .098f, .018f), Honey);
            Art.Ball(head, "Dot", new Vector3(0, -.133f, -.379f), new Vector3(.048f, .048f, .02f), Honey);

            Disc(body, "Socket", new Vector3(0, -.214f, -.248f), .325f, .133f, Ink);
            var key = Joint(body, "WindupKey", new Vector3(0, -.214f, -.34f));
            Art.Box(key, "Bar", Vector3.zero, new Vector3(.27f, .07f, .056f), Honey);
            for (int side = -1; side <= 1; side += 2)
            {
                var center = new Vector3(side * .151f, 0, 0);
                Disc(key, "Loop", center, .208f, .061f, Honey);
                Disc(key, "Inset", center, .103f, .065f, Ink);
            }

            Transform Arm(int side)
            {
                var arm = Joint(body, side < 0 ? "LeftArm" : "RightArm", new Vector3(side * .33f, -.074f, 0));
                Paint(Art.Ball(arm, "Sleeve", new Vector3(0, -.082f, 0), new Vector3(.222f, .304f, .231f), Suit));
                Art.Drum(arm, "Cuff", new Vector3(0, -.2f, 0), new Vector3(.218f, .077f, .221f), Honey);
                Art.Ball(arm, "Mitten", new Vector3(0, -.289f, .01f), new Vector3(.235f, .223f, .25f), Ink);
                return arm;
            }

            Transform Leg(int side)
            {
                var leg = Joint(body, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(side * .15f, -.395f, 0));
                Art.Ball(leg, "Leg", new Vector3(0, -.121f, 0), new Vector3(.205f, .392f, .21f), Ink);
                Art.Ball(leg, "Boot", new Vector3(0, -.289f, .047f), new Vector3(.266f, .236f, .389f), Honey);
                Art.Ball(leg, "Sole", new Vector3(0, -.39f, .047f), new Vector3(.268f, .108f, .389f), Ink);
                return leg;
            }

            var leftArm = Arm(-1);
            var rightArm = Arm(1);
            var visual = body.gameObject.AddComponent<RunnerVisual>();
            visual.Configure(motor, head, eyes, key, leftArm, rightArm, Leg(-1), Leg(1), panels.ToArray());
            visual.PrepareSignal();
            foreach (var child in body.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = parent.gameObject.layer;
        }

        private static Transform Joint(Transform parent, string name, Vector3 offset)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = offset;
            return joint;
        }

        private static void Disc(Transform parent, string name, Vector3 center, float diameter, float thickness, string color)
        {
            var disc = Art.Drum(parent, name, center, new Vector3(diameter, thickness, diameter), color);
            disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }
    }
}
