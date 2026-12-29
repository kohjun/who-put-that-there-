using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    public static partial class DevicePrefabBuilder
    {
        private static Transform Fan(FanView view, Transform model)
        {
            Art.Box(model, "Sled", new Vector3(0, .08f, 0), new Vector3(2, .16f, 1.8f), Teal);
            var rotor = Group(model, "Rotor", new Vector3(0, 1, -.22f));
            Art.Drum(model, "Housing", new Vector3(0, 1, -.56f), new Vector3(1.88f, .52f, 1.88f), Ink)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < 4; ++i)
            {
                var blade = Group(rotor, "Vane", Vector3.zero);
                blade.localRotation = Quaternion.Euler(0, 0, 90 * i);
                Art.Ball(blade, "Fin", new Vector3(.06f, .53f, 0),
                    new Vector3(.48f, .74f, .14f), i % 2 == 0 ? Sky : White);
            }
            Art.Ball(rotor, "Bolt", Vector3.forward * .1f, Vector3.one * .46f, Gold);
            var guide = Group(model, "Wind", new Vector3(0, .18f, .46f));
            Chevron(guide, 0, 1, White);
            view.ConfigureBlades(rotor);
            return guide;
        }

        private static Transform Conveyor(ConveyorView view, Transform model, DeviceSpec spec)
        {
            Art.Box(model, "Belt", Vector3.up * .035f, new Vector3(spec.Width, .07f, spec.Depth), Ink);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(model, "Guard", new Vector3(.82f * side, .062f, 0),
                    new Vector3(.13f, .06f, spec.Depth), Orange);
            var arrows = Group(model, "BeltMarks", Vector3.up * .09f);
            for (int i = 0; i < 4; ++i)
            {
                var arrow = Group(arrows, "Chevron", Vector3.forward * (i - 1.5f) * spec.Depth / 4);
                Chevron(arrow, 0, 1.12f, i == 0 ? White : Gold);
            }
            view.ConfigureBelt(arrows, spec.Depth);
            return arrows;
        }

        private static Transform Cannon(CannonView view, Transform model)
        {
            Art.Drum(model, "Mount", Vector3.up * .13f, new Vector3(1.8f, .26f, 1.8f), Ink);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(model, "Bracket", new Vector3(.55f * side, .57f, -.22f),
                    new Vector3(.26f, .92f, .86f), Red);
            var barrel = Group(model, "Barrel", Vector3.up * CannonLogic.Height);
            Art.Ball(barrel, "Chamber", Vector3.back * .29f, Vector3.one * 1.14f, Ink);
            Art.Drum(barrel, "Tube", Vector3.forward * .31f, new Vector3(.92f, 1, .92f), Ink)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            Art.Drum(barrel, "Rim", Vector3.forward * .77f, new Vector3(1.08f, .18f, 1.08f), Gold)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            var guide = Group(barrel, "Aim", new Vector3(0, .57f, -.26f));
            Chevron(guide, 0, .58f, White);
            var shot = Art.Ball(view.transform, "FoamBall", new Vector3(0, CannonLogic.Height, .9f),
                Vector3.one * (CannonLogic.Radius * 2), Red);
            view.ConfigureShot(shot.transform);
            return guide;
        }

        private static Transform Mine(MineView view, Transform model)
        {
            Art.Box(model, "Socket", Vector3.up * .045f, new Vector3(1.2f, .09f, 1.2f), Ink);
            var button = Group(model, "PressurePlate", Vector3.up * .1f);
            Art.Drum(button, "Ring", Vector3.zero, new Vector3(1.1f, .08f, 1.1f), Gold);
            Art.Drum(button, "Cap", Vector3.up * .06f, new Vector3(.9f, .11f, .9f), Red);
            var guide = Group(button, "Warning", Vector3.up * .13f);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(guide, "Cross", Vector3.zero, new Vector3(.14f, .02f, .73f), White)
                    .transform.localRotation = Quaternion.Euler(0, 45 * side, 0);
            // 1m 기준으로 모델링하고 실제 작동 반경으로 늘린다.
            var burst = Group(view.transform, "Pop", Vector3.up * .18f);
            for (int i = 0; i < 8; ++i)
            {
                var ray = Group(burst, "Ray", Vector3.zero);
                ray.localRotation = Quaternion.Euler(-15, 45 * i, 0);
                Art.Ball(ray, "Spark", Vector3.forward * .58f,
                    new Vector3(.13f, .12f, .8f), i % 2 == 0 ? Orange : Gold);
            }
            burst.gameObject.SetActive(false);
            view.ConfigureMine(button, burst);
            return guide;
        }

        private static Transform Turntable(Transform model, DeviceSpec spec)
        {
            float size = spec.Width;
            Art.Drum(model, "Rim", Vector3.up * .03f, new Vector3(size, .06f, size), Ink);
            Art.Drum(model, "Disc", Vector3.up * .06f, new Vector3(size - .24f, .04f, size - .24f), Teal);
            Art.Drum(model, "Cap", Vector3.up * .08f, new Vector3(.68f, .1f, .68f), Gold);
            var guide = Group(model, "Orbit", Vector3.up * .1f);
            for (int i = 0; i < 6; ++i)
            {
                var spoke = Group(guide, "Spoke", Vector3.zero);
                spoke.localRotation = Quaternion.Euler(0, 60 * i, 0);
                var arrow = Group(spoke, "Sweep", Vector3.forward * 1.12f);
                arrow.localRotation = Quaternion.Euler(0, 90, 0);
                Chevron(arrow, 0, .83f, i % 2 == 0 ? Gold : White);
            }
            return guide;
        }

        private static Transform Pendulum(PendulumView view, Transform model, DeviceSpec spec)
        {
            Art.Box(model, "Footing", Vector3.up * .045f, new Vector3(1.8f, .09f, 1.8f), Ink);
            var post = Group(model, "Frame", Vector3.zero);
            post.localScale = new Vector3(1, PendulumLogic.Height + spec.ArmLength, 1);
            for (int side = -1; side <= 1; side += 2)
                Art.Box(post, "Pillar", new Vector3(.82f * side, .5f, 0),
                    new Vector3(.14f, 1, .21f), Orange);
            var pivot = Group(view.transform, "Pivot", Vector3.up * post.localScale.y);
            Art.Drum(pivot, "Axle", Vector3.zero, new Vector3(.36f, 1.86f, .36f), Ink)
                .transform.localRotation = Quaternion.Euler(0, 0, 90);
            var cable = Group(pivot, "Cable", Vector3.zero);
            Art.Drum(cable, "Cord", Vector3.down * .5f, new Vector3(.1f, 1, .1f), Gold);
            cable.localScale = new Vector3(1, spec.ArmLength, 1);
            var weight = Group(pivot, "Bob", Vector3.down * spec.ArmLength);
            Art.Ball(weight, "Sphere", Vector3.zero, Vector3.one * (2 * PendulumLogic.Radius), Red);
            Art.Drum(weight, "Stripe", Vector3.zero, new Vector3(1.45f, .16f, 1.45f), Gold);
            var guide = Group(model, "Swing", Vector3.up * .11f);
            Chevron(guide, .7f, .72f, White);
            view.ConfigureSwing(pivot, cable, weight, post);
            return guide;
        }
    }
}
