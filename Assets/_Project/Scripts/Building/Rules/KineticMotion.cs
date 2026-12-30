using System;

namespace WhoPutThatThere
{
    public enum KineticKind { Rotor, Train, Tower }

    // 입력은 판정 틱과 코스에 저장한 회전뿐이다. 재생 시각을 누적하거나 상태 패킷을 만들지 않는다.
    public readonly struct KineticMotion
    {
        public const int RotorPeriod = 16 * RoomSession.TickRate;
        public const int TrainPeriod = 10 * RoomSession.TickRate;
        public const int TowerPeriod = 8 * RoomSession.TickRate;
        public const float TrainTravel = 14f;
        public readonly float Phase, Travel, Yaw, Failure;
        public readonly bool Solid, Warning;

        public KineticMotion(KineticKind kind, int rotation, int tick)
        {
            int cycle = kind == KineticKind.Rotor ? RotorPeriod :
                kind == KineticKind.Train ? TrainPeriod : TowerPeriod;
            // 탑은 90도마다 주기가 1/4씩 엇갈린다. 원점에서도 타이밍이 보인다.
            int offset = kind == KineticKind.Tower ? rotation * (cycle / 4) : 0;
            Phase = (tick % cycle + offset) % cycle / (float)cycle;
            Travel = kind == KineticKind.Train ? -TrainTravel * (float)Math.Cos(Phase * 2 * Math.PI) : 0;
            Yaw = kind == KineticKind.Rotor ? Phase * (rotation >= 2 ? -360f : 360f) : 0;
            Solid = kind != KineticKind.Tower || Phase < .66f;
            Warning = kind == KineticKind.Tower && Phase >= .52f && Solid;
            Failure = 0;
            if (!Solid)
            {
                float t = Math.Clamp((Phase - .66f) / .14f, 0f, 1f);
                float rise = Math.Clamp((Phase - .9f) * 10f, 0f, 1f);
                Failure = t * t - rise * rise * (3f - 2f * rise);
            }
        }
    }
}
