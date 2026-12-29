using UnityEngine;

namespace WhoPutThatThere
{
    // 같은 손짓을 대기실 모형과 레이스 모델 양쪽에 적용한다. 모터와 캡슐은 갱신하지 않는다.
    internal struct RobotAct
    {
        internal float Left, Right, Forward, Nodding, Tilt, Look, Crouch, Wrist, Curl, Lift, Face;

        internal static RobotGesture Key()
        {
            if (!Application.isFocused) return RobotGesture.Idle;
            if (Input.GetKeyDown(KeyCode.F6)) return RobotGesture.Wave;
            if (Input.GetKeyDown(KeyCode.F7)) return RobotGesture.Cheer;
            if (Input.GetKeyDown(KeyCode.F8)) return RobotGesture.Bow;
            return RobotGesture.Idle;
        }

        internal static RobotAct Sample(RobotGesture gesture, float t)
        {
            var pose = new RobotAct();
            if (gesture == RobotGesture.Idle)
            {
                // 눈동자가 옆을 흘깃 본 뒤 고개를 천천히 따라 돌린다.
                float glance = Mathf.SmoothStep(0, 1, (Mathf.Abs(Mathf.Sin(t * .84f)) - .72f) * 4);
                pose.Look = 13 * glance * Mathf.Sign(Mathf.Sin(t * .84f));
                pose.Nodding = 3f * Mathf.Sin(t * 2.3f);
                return pose;
            }

            float amount = Mathf.SmoothStep(0, 1, t * 4);
            if (gesture != RobotGesture.Victory && gesture != RobotGesture.Defeat)
                amount *= Mathf.SmoothStep(0, 1, (RoomSession.GestureDuration - t) * 3.6f);
            float wave = Mathf.Sin(14 * t);
            switch (gesture)
            {
                case RobotGesture.Wave:
                    pose.Right = (96 + wave * 15) * amount;
                    pose.Left = 9 * amount;
                    pose.Wrist = Mathf.Sin(14 * t - .65f) * 41 * amount;
                    pose.Nodding = 6 * Mathf.Sin(t * 6) * amount;
                    pose.Tilt = -9 * amount;
                    pose.Look = 10 * amount;
                    break;
                case RobotGesture.Cheer:
                case RobotGesture.Victory:
                    float beat = Mathf.Sin(t * 10.2f);
                    pose.Left = pose.Right = (97 + 15 * beat) * amount;
                    pose.Lift = Mathf.Max(0, beat) * (gesture == RobotGesture.Victory ? .105f : .04f) * amount;
                    pose.Nodding = -8 * beat * amount;
                    pose.Crouch = .073f * Mathf.Max(0, -beat) * amount;
                    pose.Tilt = Mathf.Sin(t * 5.1f) * 7 * amount;
                    pose.Curl = (15 - beat * 13) * amount;
                    break;
                case RobotGesture.Bow:
                    float depth = Mathf.SmoothStep(0, 1, (t - .09f) * 2.6f) * Mathf.SmoothStep(0, 1, (1.42f - t) * 2.8f);
                    pose.Nodding = 18 * depth;
                    pose.Forward = 25 * depth;
                    pose.Crouch = .058f * depth;
                    pose.Curl = 20 * depth;
                    pose.Face = .86f * depth;
                    pose.Left = pose.Right = -9 * depth;
                    break;
                case RobotGesture.Defeat:
                    pose.Forward = 11 * amount;
                    pose.Nodding = (13 + 3 * Mathf.Sin(t * 3)) * amount;
                    pose.Left = pose.Right = -5 * amount;
                    pose.Look = 10 * Mathf.Sin(t * 5) * amount;
                    pose.Crouch = .04f * amount;
                    pose.Face = .67f * amount;
                    break;
            }
            return pose;
        }
    }
}
