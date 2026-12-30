using UnityEngine;

namespace WhoPutThatThere
{
    // 슬롯마다 서버가 확정한 함정 상태를 한 번만 읽는다. 주자의 위치는 보간된 화면 좌표를 따른다.
    internal sealed class MapTrapSignals : System.IDisposable
    {
        private struct Bubble
        {
            internal bool Held;
            internal int Relocations;
            internal Vector3 Center;
            internal float Pop;
        }

        private readonly Transform parent;
        private readonly SignalMesh mesh;
        private readonly Bubble[] bubbles = new Bubble[RoomSession.Capacity];
        private BubbleShells shells;
        private static readonly Color Foam = new Color32(131, 243, 255, 233);
        private static readonly Color Rose = new Color32(255, 124, 190, 231);
        private static readonly Color Cream = new Color32(255, 246, 184, 255);

        internal MapTrapSignals(Transform parent, SignalMesh mesh)
        {
            this.parent = parent;
            this.mesh = mesh;
        }

        internal void Clear()
        {
            shells?.Clear();
            System.Array.Clear(bubbles, 0, bubbles.Length);
        }

        public void Dispose() => shells?.Dispose();

        internal void Draw(int slot, RoomPlayer runner, Transform model, Vector3 eye, float dt)
        {
            ref var state = ref bubbles[slot];
            if (runner == null || runner.Done)
            {
                state = default;
                shells?.Hide(slot);
                return;
            }

            var pose = runner.Pose;
            if (pose.TrapTicks <= 0 && !state.Held && state.Pop <= 0) return;
            Vector3 feet = model ? model.position : PlayerMotor.ToUnity(pose.Position);
            Vector3 center = feet + Vector3.up * 1.1f;
            bool held = pose.Trap == TileKind.Bubble && pose.TrapTicks > 0;
            int moves = runner.Respawns + runner.Warps;
            // 포털과 복귀, 멀리 갔다 돌아온 관전자에게 뒤늦은 폭발을 보이지 않는다.
            if ((center - eye).sqrMagnitude > 42f * 42f || moves != state.Relocations ||
                (state.Held && (center - state.Center).sqrMagnitude > 4f * 4f))
            {
                state = default;
                shells?.Hide(slot);
                if ((center - eye).sqrMagnitude > 42f * 42f) return;
            }
            state.Relocations = moves;
            if (state.Held && !held)
            {
                shells.Hide(slot);
                state.Pop = .28f;
            }
            state.Held = held;
            if (state.Pop > 0)
            {
                Burst(state.Center, 1 - state.Pop / .28f);
                state.Pop -= dt;
            }

            if (pose.TrapTicks <= 0) return;
            float age = 1f - Mathf.Clamp01((float)pose.TrapTicks / MapTrapRules.Duration(pose.Trap));
            if (held)
            {
                state.Center = center;
                shells ??= new BubbleShells(parent);
                shells.Show(slot, center, age);
                mesh.Arc(center, 1.2f, 290 + age * 22, 39, .039f, Color.white, 6, true);
                mesh.Arc(center, 1.2f, 116 - age * 31, 67, .047f, Rose, 7, true);
                mesh.Spark(center + Vector3.up * (1.19f + age * .12f), .11f, Foam);
                return;
            }
            var flight = PlayerMotor.ToUnity(pose.Velocity);
            flight.y = 0;
            Show(pose.Trap, feet, age, flight.sqrMagnitude > .01f ? flight.normalized : SignalMesh.Radial(pose.Yaw));
        }

        // 구조는 양 끝이 모이는 민트색 고리와 십자, 방해는 앞으로 달리는 주홍색 화살표다.
        // 카메라와 두 주자가 일직선이어도 머리 위의 표식으로 두 동작을 구별한다.
        internal void Link(Transform camera, Vector3 actor, Vector3 target, bool shove, int ticks)
        {
            if (ticks <= 0) return;
            float t = Mathf.Clamp01(1 - ticks / (float)TrapInteraction.SignalTicks);
            byte alpha = (byte)(255 * Mathf.Clamp01((1 - t) * 3f));
            Color32 color = shove ? new Color32(255, 87, 52, alpha) : new Color32(43, 255, 201, alpha);
            Color32 light = new Color32(255, 251, 214, alpha);
            Color32 edge = new Color32(15, 31, 64, alpha);
            Vector3 start = actor + Vector3.up * 1.02f, end = target + Vector3.up * 1.06f;
            Vector3 side = camera.right, up = camera.up;
            Vector3 tip = target + Vector3.up * (2.62f + .25f * t);
            float pulse = Mathf.Sin(t * Mathf.PI);
            if (shove)
            {
                Vector3 dir = (end - start).normalized;
                Vector3 spread = Vector3.Cross(camera.forward, dir);
                if (spread.sqrMagnitude > .04f) spread.Normalize();
                else spread = side;
                for (int i = 0; i < 3; ++i)
                {
                    Vector3 point = Vector3.Lerp(start, end, .24f + i * .18f + t * .35f);
                    Vector3 back = point - dir * .23f;
                    mesh.Stroke(back - spread * .22f, point, .12f, i == 1 ? light : color);
                    mesh.Stroke(back + spread * .22f, point, .12f, i == 1 ? light : color);
                }
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 ray = (up + side * i) * (.21f + .066f * pulse);
                    mesh.Stroke(tip - ray, tip + ray, .21f, edge);
                    mesh.Stroke(tip - ray, tip + ray, .127f, color);
                }
            }
            else
            {
                // 구조선은 얼굴을 가리지 않게 양쪽 손 높이에서 완만하게 내려간다.
                Vector3 prev = start;
                for (int i = 1; i <= 7; ++i)
                {
                    float f = i / 7f;
                    Vector3 point = Vector3.Lerp(start, end, f) - Vector3.up * (.95f * f * (1 - f));
                    mesh.Stroke(prev, point, .097f, color);
                    if (i == 6 - Mathf.FloorToInt(5 * t)) mesh.Spark(point, .15f, light);
                    prev = point;
                }
                mesh.Arc(tip, .31f + .055f * pulse, 0, 360, .063f, color, 10, true);
                mesh.Stroke(tip - up * .214f, tip + up * .214f, .179f, edge);
                mesh.Stroke(tip - side * .214f, tip + side * .214f, .179f, edge);
                mesh.Spark(tip, .2f, light);
            }
        }

        private void Burst(Vector3 at, float age)
        {
            int count = VisualBudget.Economy ? 6 : 10;
            for (int i = 0; i < count; i++)
            {
                Vector3 drop = SignalMesh.Radial(i * (360f / count)) * (1.16f + age * .7f);
                drop.y = (i % 3 - 1) * .54f + .5f * age - age * age;
                mesh.Spark(at + drop, .14f * (1 - age), i % 2 == 0 ? Foam : Color.white);
            }
        }

        // 12명 이상이 한꺼번에 걸려도 경고선의 여유가 남도록 한 주자당 최대 24개의 사각형만 보낸다.
        private void Show(TileKind kind, Vector3 feet, float age, Vector3 direction)
        {
            Vector3 center = feet + Vector3.up;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            float turn = age * 360f;
            switch (kind)
            {
                case TileKind.Taffy:
                    for (int i = 0; i < 3; i++)
                        mesh.Arc(feet + Vector3.up * (.17f + i * .16f), .46f - i * .045f,
                            turn + i * 90, 306, .11f, i == 1 ? Cream : Rose);
                    break;
                case TileKind.ClockLock:
                    center.y += 1.48f;
                    mesh.Arc(center, .36f, 0, 360, .041f, Cream, 12, true);
                    mesh.Arc(center, .36f, 0, turn, .057f, Rose, 10, true);
                    mesh.Stroke(center, center + Vector3.up * .28f, .057f, Cream);
                    break;
                case TileKind.Neon:
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 outward = SignalMesh.Radial(90 * i + turn);
                        Vector3 bend = center + outward * .61f;
                        mesh.Stroke(bend + Vector3.up * .46f, bend, .08f, Foam);
                        mesh.Stroke(bend, bend + outward * .23f, .08f, Rose);
                        mesh.Stroke(bend + outward * .23f, bend - Vector3.up * .42f, .08f, Foam, .1f);
                    }
                    break;
                case TileKind.Magnet:
                    for (int i = 0; i < 6; ++i)
                    {
                        Vector3 dir = SignalMesh.Radial(i * 60 + turn);
                        var tip = center + dir * (1.2f - Mathf.Repeat(age * 3f, 1f) * .82f);
                        mesh.Stroke(tip, tip + dir * .35f, .12f, i % 2 == 0 ? Foam : Rose, .05f);
                    }
                    break;
                case TileKind.Jet:
                case TileKind.Switch:
                    bool rail = kind == TileKind.Switch;
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector3 end = center + side * (.6f * i);
                        mesh.Stroke(end, end - direction * (.77f + .4f * age), .08f, rail ? Cream : Foam, .08f);
                        if (rail) mesh.Stroke(end - direction * .25f + side * .18f * i, end, .08f, Rose);
                        else mesh.Arc(end, .19f, i * 90 + turn, 220, .047f, Foam, 7, true);
                    }
                    break;
                case TileKind.Downdraft:
                case TileKind.Geyser:
                    bool down = kind == TileKind.Downdraft;
                    for (int i = 0; i < 6; ++i)
                    {
                        var point = center + SignalMesh.Radial(i * 60) * .56f;
                        var axis = down ? Vector3.down : Vector3.up;
                        point += axis * (Mathf.Repeat(i * .17f + age, 1) * 2 - 1);
                        mesh.Stroke(point, point - axis * .69f, .1f, down ? Foam : new Color32(255, 118, 35, 246), .1f);
                        if (!down) mesh.Spark(point, .078f, Cream);
                    }
                    break;
                case TileKind.Popcorn:
                    for (int i = 0; i < 7; i++)
                    {
                        float t = Mathf.Repeat(age * 2.2f + i * .43f, 1f);
                        var point = feet + SignalMesh.Radial(i * 51) * (.34f + .65f * t);
                        point.y += 4.7f * t * (1 - t);
                        mesh.Spark(point, .16f, i % 2 == 0 ? Cream : Rose);
                    }
                    break;
                case TileKind.Vortex:
                    for (int i = 0; i < 3; i++)
                        mesh.Arc(feet + Vector3.up * (.21f + i * .31f), .48f + .17f * i,
                            turn * 2f + i * 78, 235, .058f, i == 1 ? Foam : Rose);
                    break;
                case TileKind.Wreck:
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 away = -direction * (.4f + .77f * age) + Vector3.up * (.19f * (i - 3));
                        away += side * (i % 2 == 0 ? .6f : -.6f);
                        mesh.Stroke(center + away, center + away * 1.74f, .12f, Cream, .04f);
                    }
                    break;
            }
        }
    }
}
