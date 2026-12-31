using UnityEngine;

namespace WhoPutThatThere
{
    internal enum TransitCue { GearLatch, RailJoint, SteamBrake, TowerStrain, FacadeBreak, TowerRise, HeavyTouchdown }

    // 보정 전후 같은 틱을 두 번 지나도 소리가 겹치지 않는다. 늘어난 지연을 한꺼번에 따라잡지도 않는다.
    internal sealed class TransitSound
    {
        private const int Window = RoomSession.TickRate / 5;
        internal const int BrakeLead = 18;
        private int heardThrough;
        private readonly float[] distances = new float[(int)TransitCue.HeavyTouchdown];
        private readonly Vector3[] positions = new Vector3[(int)TransitCue.HeavyTouchdown];

        internal void Clear() => heardThrough = 0;

        internal bool Advance(int tick, out int from)
        {
            from = Mathf.Max(heardThrough, tick - Window);
            if (tick <= heardThrough) return false;
            heardThrough = tick;
            return true;
        }

        private static int Rail(float travel) => Mathf.RoundToInt(travel / 3.5f);

        internal static TransitCue? Crossing(CourseTile tile, int from, int tick, out Vector3 position, LandmarkClock clock = default)
        {
            position = new Vector3(tile.X, tile.Height, tile.Z);
            if (!tile.IsKinetic || tick <= from) return null;
            float first = from + clock.Offset(tile.MotionKind, from);
            float last = tick + clock.Offset(tile.MotionKind, tick);
            if (tile.Kind == TileKind.Rotor)
            {
                const int click = KineticMotion.RotorPeriod / 8;
                return (int)first / click != (int)last / click ? TransitCue.GearLatch : null;
            }
            var a = new KineticMotion(tile.MotionKind, tile.Rotation, from, clock);
            var b = new KineticMotion(tile.MotionKind, tile.Rotation, tick, clock);
            if (tile.Kind == TileKind.Train)
            {
                position += Quaternion.Euler(0, tile.Rotation * 90, 0) * Vector3.forward * b.Travel;
                const int half = KineticMotion.TrainPeriod / 2;
                if ((int)(first + BrakeLead) / half != (int)(last + BrakeLead) / half) return TransitCue.SteamBrake;
                return Rail(a.Travel) != Rail(b.Travel) ? TransitCue.RailJoint : null;
            }

            if (!a.Warning && b.Warning) return TransitCue.TowerStrain;
            if (a.Solid && !b.Solid) return TransitCue.FacadeBreak;
            if (a.Failure >= 1 && b.Failure < 1) return TransitCue.TowerRise;
            return null;
        }

        internal void Nearby(CourseLayout layout, int tick, Vector3 ear, SfxBank bank, SfxVoices voices, LandmarkClock clock = default)
        {
            if (layout == null || !Advance(tick, out int from)) return;
            for (int i = 0; i < distances.Length; ++i) distances[i] = float.PositiveInfinity;
            foreach (var tile in layout.Tiles)
            {
                if (!tile.IsKinetic) continue;
                var sound = Crossing(tile, from, tick, out var at, clock);
                if (!sound.HasValue) continue;
                int index = (int)sound.Value;
                float distance = (at - ear).sqrMagnitude;
                if (distance > 24 * 24 || distance >= distances[index]) continue;
                distances[index] = distance;
                positions[index] = at;
            }
            // 동시에 무너지는 쌍둥이 빌딩이나 반대편 열차는 가장 가까운 음원만 남긴다.
            for (int i = 0; i < distances.Length; ++i)
            {
                if (float.IsPositiveInfinity(distances[i])) continue;
                var cue = (TransitCue)i;
                bool urgent = cue == TransitCue.TowerStrain && distances[i] <= 9 * 9;
                float gain = cue switch
                {
                    TransitCue.RailJoint => .24f,
                    TransitCue.GearLatch => .31f,
                    TransitCue.TowerStrain => urgent ? .62f : .36f,
                    TransitCue.FacadeBreak => .61f,
                    TransitCue.SteamBrake => .42f,
                    _ => .36f
                };
                voices.Play(bank.Cue(cue), urgent ? SoundPriority.Warning : SoundPriority.Nearby,
                    gain, positions[i], .032f);
            }
        }
    }
}
