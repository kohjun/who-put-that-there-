using UnityEngine;

namespace WhoPutThatThere
{
    // 예측 포즈와 로컬 시계는 대전에 쓰지 않는다. 방에서 받은 한 시점만으로
    // 계산하므로 프레임을 건너뛰거나 관전 대상을 바꿔도 다시 같은 자세를 얻는다.
    internal readonly struct LandmarkSignal
    {
        internal readonly int Tick;
        internal readonly bool Networked;
        internal readonly float Cheer, Impact, Lean;
        internal float Seconds => Tick / (float)RoomSession.TickRate;

        private LandmarkSignal(int tick, float cheer, float impact, float lean, bool networked = false)
        {
            Tick = tick;
            Networked = networked;
            Cheer = Mathf.Max(cheer, impact);
            Impact = impact;
            Lean = Mathf.Clamp(lean / 12f, -1, 1);
        }

        internal static LandmarkSignal Ambient(float time) =>
            new LandmarkSignal(Mathf.RoundToInt(time * RoomSession.TickRate), 0, 0, 0);

        internal LandmarkSignal Encourage(int elapsed)
        {
            float bounce = Mathf.Sin(elapsed * (Mathf.PI * 4 / RoomSession.TickRate));
            return new LandmarkSignal(Tick, Mathf.Max(Cheer, .76f + bounce * .24f), Impact, Lean * 12, Networked);
        }

        private static float Lift(in RunnerPose pose)
        {
            if (pose.Dive > 0) return 1;
            if (pose.Grounded || pose.Ledge > 0 || pose.TrapTicks > 0 ||
                (pose.Vertical == 0 && pose.Velocity == System.Numerics.Vector3.Zero)) return 0;
            return Mathf.Clamp01(1 - Mathf.Abs(pose.Vertical) / 11);
        }

        private static float Hit(in RunnerPose pose) =>
            pose.TrapTicks > 0 ? 1 : Mathf.Clamp01(pose.Stun * 4);

        internal static LandmarkSignal Solo(float time, in RunnerPose pose, bool finished) =>
            new LandmarkSignal(Mathf.RoundToInt(time * RoomSession.TickRate),
                finished ? 1 : Lift(pose), Hit(pose), pose.Position.X);

        internal static LandmarkSignal Race(int tick, RoomPlayer[] players, CourseLayout layout)
        {
            int count = 0;
            float cheer = 0, impact = 0, lean = 0;
            foreach (var player in players)
            {
                if (player == null) continue;
                if (player.FinishPlace > 0) cheer = Mathf.Max(cheer, .6f);
                if (player.Done) continue;
                var pose = player.Pose;
                count++;
                lean += pose.Position.X;
                if (tick > 0) cheer = Mathf.Max(cheer, Lift(pose));
                impact = Mathf.Max(impact, Hit(pose));
                int age = tick - player.LastDeviceTick;
                if (player.LastDevice >= 0 && age >= 0 && age < RoomSession.TickRate)
                    impact = Mathf.Max(impact, 1 - age / (float)RoomSession.TickRate);

                // 체크포인트에 닿은 뒤 멀어지면 다시 평상 동작으로 돌아온다.
                int index = player.CheckpointIndex;
                if (layout == null || (uint)index >= layout.Tiles.Count) continue;
                var gate = layout.Tiles[index];
                var p = pose.Position;
                float dx = p.X - gate.X, dy = p.Y - gate.Height, dz = p.Z - gate.Z;
                float distance = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                cheer = Mathf.Max(cheer, Mathf.Clamp01(1 - distance / 8));
            }
            return new LandmarkSignal(tick, cheer, impact, count == 0 ? 0 : lean / count, true);
        }
    }
}
