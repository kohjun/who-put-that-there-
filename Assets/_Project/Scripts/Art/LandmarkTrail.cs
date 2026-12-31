using UnityEngine;

namespace WhoPutThatThere
{
    // 장치와 같은 한 장의 동적 메시를 사용한다. 입자는 판정에 참여하지 않으며
    // 나이와 주자의 복제된 자세로 그려서 지연이나 관전 전환 뒤에 남지 않는다.
    internal sealed class LandmarkTrail : System.IDisposable
    {
        private readonly SignalMesh mesh;
        private static readonly Color32 Foam = new Color32(95, 239, 255, 208);
        private static readonly Color32 Shine = new Color32(255, 255, 246, 236);
        private static readonly Color32 Coral = new Color32(255, 116, 132, 224);
        private static readonly Color32 Lemon = new Color32(255, 213, 64, 243);
        private Transform lens;
        private bool cheap;
        private float seconds;
        private LandmarkPower power;

        internal LandmarkTrail(Transform parent) => mesh = new SignalMesh(parent, 1344, "LandmarkTrail");
        internal void Hide() => mesh.Hide();
        public void Dispose() => mesh.Dispose();

        internal void Draw(Transform eye, SoloTrial solo, LocalMultiplayer game, RoomSession room, int ticks)
        {
            lens = eye;
            cheap = VisualBudget.Economy;
            seconds = ticks / (float)RoomSession.TickRate;
            power = room?.Power ?? LandmarkPower.Wings;
            mesh.Begin(eye);
            var start = solo.Course.Spawn;
            if (power == LandmarkPower.Bubble) Fountain(start);
            if (room == null) DrawRunner(solo.Runner.transform, solo.Runner.CapturePose(), start);
            else
            {
                int follow = game.Spectating < 0 ? room.LocalSlot : game.Spectating;
                for (int i = 0; i < room.Players.Length; i++)
                {
                    var player = room.Players[i];
                    if (player == null || player.Done || cheap && i != follow) continue;
                    var root = game.Runner(i);
                    if (root && root.gameObject.activeInHierarchy)
                        DrawRunner(root, i == room.LocalSlot ? solo.Runner.CapturePose() : player.Pose, start);
                }
            }
            mesh.Submit();
        }

        // 복어 입에서 발판까지 방울이 날아가며 터진다. 가운데는 비워 주자의 얼굴을 가리지 않는다.
        private void Fountain(Transform start)
        {
            Vector3 pad = CheerPad.Center(start);
            if ((pad - lens.position).sqrMagnitude > 28 * 28) return;
            for (int i = 0; i < (cheap ? 3 : 8); ++i)
            {
                float u = Mathf.Repeat(seconds * .86f + i * .381966f, 1);
                Vector3 p = pad + start.rotation * new Vector3(1.65f - 3.65f * u,
                    1.55f + u * (2.8f + .47f * (i % 3) - 4.9f * u), .31f + Mathf.Sin(i * 5) * u * 2);
                Bubble(p, (.10f + .075f * (i % 4)) * (1 - u * u));
            }
        }

        private void Bubble(Vector3 p, float r)
        {
            mesh.Arc(p, r, 0, 360, r * .10f, Foam, cheap ? 9 : 16, true);
            mesh.Arc(p, r * .78f, 302, 51, r * .13f, Shine, 4, true);
            mesh.Arc(p, r * .93f, 106, 88, r * .086f, new Color32(255, 171, 224, 227), 6, true);
        }

        private void DrawRunner(Transform root, in RunnerPose pose, Transform start)
        {
            Vector3 feet = root.position;
            if ((feet - start.position).sqrMagnitude > CheerPad.Range * CheerPad.Range ||
                (feet - lens.position).sqrMagnitude > 22 * 22 || pose.Stun > 0 || pose.TrapTicks > 0) return;
            Vector3 at = feet + Vector3.up * .25f, side = root.right, forward = root.forward;
            float loop = Mathf.Repeat(seconds * 1.6f, 1);
            bool airborne = !pose.Grounded;
            bool free = pose.Ledge <= 0 && pose.Dive <= 0 && pose.Recovery <= 0;
            switch (power)
            {
                case LandmarkPower.Bubble:
                    if (!airborne) break;
                    float radius = pose.AirJumpUsed ? .96f : .61f;
                    Bubble(feet + Vector3.up * .75f, radius + .045f * Mathf.Sin(seconds * 12));
                    if (pose.AirJumpUsed)
                        mesh.Arc(at - Vector3.up * loop, radius * (.4f + loop), 0, 360, .045f, Foam, 16);
                    break;
                case LandmarkPower.Pause:
                case LandmarkPower.Brake:
                    Vector3 clock = feet + side * .99f + Vector3.up * 1.33f;
                    mesh.Arc(clock, .34f, 0, 360, .064f, Lemon, 16, true);
                    float t = power == LandmarkPower.Pause && airborne && Mathf.Abs(pose.Vertical) < 2.2f ? 0 : seconds * 4;
                    mesh.Stroke(clock, clock + lens.up * .22f, .05f, Shine);
                    mesh.Stroke(clock, clock + (lens.right * Mathf.Cos(t) + lens.up * Mathf.Sin(t)) * .24f, .05f, Lemon);
                    break;
                case LandmarkPower.Chute:
                    if (!free || !airborne || pose.Vertical >= 0) break;
                    Vector3 apex = feet + Vector3.up * 2.23f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var edge = apex + side * (s * .78f);
                        mesh.Stroke(at + side * (s * .28f), edge, .025f, Shine);
                        mesh.Stroke(edge, apex + Vector3.up * .26f, .23f, s > 0 ? Coral : Shine);
                    }
                    break;
                case LandmarkPower.Magnet:
                case LandmarkPower.Moon:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float a = s * 90 + seconds * 166;
                        mesh.Arc(at, .81f, a, power == LandmarkPower.Magnet ? 130 : 60,
                            .053f, s > 0 ? Foam : power == LandmarkPower.Magnet ? Coral : Lemon, 10);
                        mesh.Spark(at + SignalMesh.Radial(a) * .81f, .12f, Shine);
                    }
                    break;
                case LandmarkPower.Wings:
                    // 날개는 하강할 때 활공 입력을 받을 수 있다는 신호다.
                    if (free && airborne && pose.Vertical < 0)
                        for (int s = -1; s <= 1; s += 2)
                            for (int f = 0; f < 3; ++f)
                            {
                                Vector3 rootWing = feet + Vector3.up * (.73f - f * .13f) + s * side * .3f;
                                mesh.Stroke(rootWing, rootWing + side * (s * (.81f - f * .17f)) + Vector3.up * .25f,
                                    .16f, Shine, .15f);
                            }
                    break;
                case LandmarkPower.Spring:
                case LandmarkPower.Plunge:
                case LandmarkPower.Brace:
                    for (int i = 0; i < 3; ++i)
                    {
                        float u = Mathf.Repeat(loop + i / 3f, 1);
                        mesh.Arc(at + Vector3.up * (power == LandmarkPower.Plunge ? u : .75f - u),
                            .58f + .26f * u, i * 110, 264, .06f * (1 - u),
                            power == LandmarkPower.Spring ? Coral : Lemon, 12);
                    }
                    break;
                case LandmarkPower.Comet:
                case LandmarkPower.Rush:
                case LandmarkPower.Depart:
                    float length = pose.Dive > 0 ? 2.25f : .8f;
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 3; ++i)
                        {
                            Vector3 p = at + side * (s * (.46f + i * .08f)) + Vector3.up * (.15f * i);
                            mesh.Stroke(p, p - forward * (length * (.5f + Mathf.Repeat(loop + .31f * i, 1))),
                                .062f, i == 1 ? Shine : power == LandmarkPower.Rush ? Coral : Foam, .06f);
                        }
                    break;
            }
        }
    }
}
