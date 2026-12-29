using System;
using UnityEngine;

namespace WhoPutThatThere.EditorTools
{
    public static partial class DevicePrefabBuilder
    {
        private const string Violet = "994AC5";
        private const string Lime = "A3DD64";

        private static DeviceView BuildHazard(GameObject root, Transform model, DeviceKind kind,
            DeviceSpec spec, out Transform guide)
        {
            guide = null;
            Transform part = null;
            void Base(string color) => Art.Box(model, "Base", Vector3.up * .035f,
                new Vector3(spec.Width, .07f, spec.Depth), color);
            switch (kind)
            {
                case DeviceKind.Punch:
                    Base(Ink);
                    Art.Box(model, "Cuff", new Vector3(0, .58f, -.58f), new Vector3(1.24f, 1.16f, .54f), Blue);
                    part = Group(root.transform, "Fist", Vector3.up * .85f);
                    Art.Ball(part, "Glove", Vector3.zero, new Vector3(1.5f, 1.08f, 1), Red);
                    Art.Ball(part, "Thumb", new Vector3(.55f, -.26f, .14f), Vector3.one * .58f, Orange);
                    guide = Group(model, "Strike", new Vector3(0, .1f, .58f));
                    Chevron(guide, 0, 1, Gold);
                    break;
                case DeviceKind.Crusher:
                    Base(Ink);
                    for (int i = -1; i <= 1; i += 2)
                        Art.Box(model, "Guide", new Vector3(.83f * i, 1.6f, -.8f), new Vector3(.14f, 3.2f, .14f), Gold);
                    part = Group(model, "Piston", Vector3.up * .34f);
                    Art.Box(part, "Press", Vector3.zero, new Vector3(1.8f, .52f, 1.8f), Red);
                    for (int i = -1; i <= 1; ++i)
                        Art.Box(part, "Warning", new Vector3(i * .5f, 0, .91f), new Vector3(.24f, .48f, .04f), Gold)
                            .transform.localRotation = Quaternion.Euler(0, 0, -21);
                    break;
                case DeviceKind.ElectricFloor:
                    Base(Ink);
                    part = Group(model, "Charge", Vector3.up * .1f);
                    for (int i = -2; i <= 2; ++i)
                        Art.Box(part, "Contact", new Vector3(i * .34f, 0, 0), new Vector3(.14f, .05f, 1.6f), Sky);
                    for (int i = -1; i <= 1; ++i)
                        Art.Box(model, "Spark", new Vector3(0, .15f, i * .4f),
                            new Vector3(.18f, .035f, .73f), Gold).transform.localRotation =
                            Quaternion.Euler(0, i == 0 ? -51 : 51, 0);
                    break;
                case DeviceKind.SpeedPad:
                    Base(Teal);
                    guide = Group(model, "Rush", Vector3.up * .09f);
                    for (int i = -1; i <= 1; ++i) Chevron(guide, i * .47f, 1.07f, i == 1 ? Gold : White);
                    break;
                case DeviceKind.Banana:
                    Art.Drum(model, "Spot", Vector3.up * .02f, new Vector3(1.2f, .04f, 1.2f), Orange);
                    Art.Drum(model, "Stem", Vector3.up * .32f, new Vector3(.22f, .48f, .22f), Gold);
                    Art.Ball(model, "Tip", Vector3.up * .58f, Vector3.one * .17f, Ink);
                    for (int i = 0; i < 3; ++i)
                    {
                        var peel = Group(model, "Peel", Vector3.up * .14f);
                        peel.localRotation = Quaternion.Euler(15, i * 120, 0);
                        Art.Ball(peel, "Skin", Vector3.forward * .26f, new Vector3(.36f, .18f, .68f), Gold);
                    }
                    break;
                case DeviceKind.BlackHole:
                    Art.Drum(model, "Rim", Vector3.up * .04f, new Vector3(1.8f, .08f, 1.8f), Violet);
                    Art.Ball(model, "Core", Vector3.up * .15f, new Vector3(1.25f, .49f, 1.25f), Ink);
                    part = Group(model, "Spiral", Vector3.up * .28f);
                    for (int i = 0; i < 3; ++i)
                    {
                        var mote = Group(part, "Orbit", Vector3.zero);
                        mote.localRotation = Quaternion.Euler(0, i * 120, 0);
                        Art.Ball(mote, "Star", Vector3.forward * .72f, new Vector3(.53f, .16f, .21f), Sky);
                    }
                    break;
                case DeviceKind.Lava:
                    Base(Red);
                    for (int i = -2; i <= 2; ++i)
                        Art.Ball(model, "Glow", new Vector3(.31f * i, .1f, .42f * Mathf.Sin(i * 2)),
                            new Vector3(.42f, .15f, .67f), i % 2 == 0 ? Orange : Gold);
                    break;
                case DeviceKind.BlinkPlatform:
                    Art.Box(model, "Float", Vector3.down * .15f, new Vector3(1.8f, .3f, 1.8f), Violet);
                    for (int i = -1; i <= 1; ++i)
                        Art.Drum(model, "Dot", new Vector3(.5f * i, 0, 0), new Vector3(.24f, .02f, .24f), White);
                    return root.AddComponent<PlatformView>();
                case DeviceKind.Laser:
                    Base(Ink);
                    Art.Box(model, "Emitter", new Vector3(0, .46f, -.37f), new Vector3(.83f, .92f, .74f), Red);
                    Art.Ball(model, "Lens", Vector3.up * .55f, Vector3.one * .34f, Cream);
                    part = Group(root.transform, "Beam", Vector3.up * .55f);
                    Art.Box(part, "Light", Vector3.forward * .5f, new Vector3(.12f, .13f, 1), Red);
                    Art.Box(part, "Core", Vector3.forward * .5f, new Vector3(.07f, .14f, 1), White);
                    part.localScale = new Vector3(1, 1, spec.Travel);
                    break;
                case DeviceKind.Saw:
                    Art.Drum(model, "Disc", Vector3.up * .2f, new Vector3(1.62f, .19f, 1.62f), Ink);
                    for (int i = 0; i < 8; ++i)
                    {
                        var tooth = Group(model, "Blade", Vector3.up * .2f);
                        tooth.localRotation = Quaternion.Euler(0, i * 45, 0);
                        Art.Box(tooth, "Tooth", Vector3.forward * .8f, new Vector3(.38f, .15f, .35f),
                            i % 2 == 0 ? Red : Gold).transform.localRotation = Quaternion.Euler(0, 28, 0);
                    }
                    Art.Drum(model, "Hub", Vector3.up * .31f, new Vector3(.63f, .17f, .63f), Red);
                    break;
                case DeviceKind.StickyFloor:
                    Base(Lime);
                    for (int i = 0; i < 6; ++i)
                        Art.Ball(model, "Gum", new Vector3((i % 3 - 1) * .55f, .08f, i < 3 ? .35f : -.35f),
                            new Vector3(.43f, i % 2 == 0 ? .24f : .12f, .48f), Teal);
                    break;
                case DeviceKind.MovingWall:
                case DeviceKind.Bumper:
                    Base(Ink);
                    bool sliding = kind == DeviceKind.MovingWall;
                    Art.Box(model, "Wall", Vector3.up * .72f,
                        new Vector3(spec.Width, 1.34f, spec.Depth), sliding ? Orange : Blue);
                    for (int i = -1; i <= 1; ++i)
                        Art.Ball(model, "Pad", new Vector3(i * .55f, .8f, 0),
                            new Vector3(.48f, 1.1f, spec.Depth + .16f), sliding ? Ink : Sky);
                    guide = Group(model, "Push", Vector3.up * 1.41f);
                    Chevron(guide, 0, 1, White);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
            if (!part) return root.AddComponent<DeviceView>();
            var machine = root.AddComponent<FactoryView>();
            machine.ConfigureMachine(kind, part);
            return machine;
        }
    }
}
