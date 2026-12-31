using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 편집 중에는 원점에 주차한다. 판정용 표면과 화면용 모델이 같은 변환을 두 번 받지 않도록 형제로 둔다.
    internal sealed class KineticDeck : IDisposable
    {
        private readonly Transform anchor, body, visual;
        private readonly BoxCollider deck;
        private readonly KineticModel model;
        private readonly Mesh hub;
        private readonly KineticKind kind;
        private readonly int turn;

        public KineticDeck(Transform parent, CourseTile tile)
        {
            kind = tile.MotionKind;
            turn = tile.Rotation;
            anchor = new GameObject("KineticDeck").transform;
            anchor.SetParent(parent, false);
            body = new GameObject("RideSurface").transform;
            body.SetParent(anchor, false);
            visual = new GameObject("Display").transform;
            visual.SetParent(anchor, false);
            model = new KineticModel(visual, kind);
            // 이동하거나 사라지는 면은 정적 벽처럼 공중에서 매달리거나 벽차기할 수 없다.
            var rigidbody = body.gameObject.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            deck = body.gameObject.AddComponent<BoxCollider>();
            deck.size = kind == KineticKind.Train ? new Vector3(8, .68f, 18) :
                kind == KineticKind.Rotor ? new Vector3(6, .68f, 30) : new Vector3(10, .68f, 10);
            deck.center = Vector3.down * .34f;
            if (kind == KineticKind.Rotor)
            {
                hub = HubMesh();
                var disc = body.gameObject.AddComponent<MeshCollider>();
                disc.sharedMesh = hub;
                disc.convex = true;
            }
            SetTick(0);
            Present(0, 1);
        }

        // 원판의 모서리가 네모난 콜라이더의 빈 공간을 받치지 않게 한다.
        private static Mesh HubMesh()
        {
            const int sides = 36;
            var points = new Vector3[sides * 2];
            var indices = new int[6 * (sides - 2)];
            for (int i = 0; i < sides; i++)
            {
                float a = 2 * Mathf.PI * i / sides;
                points[i] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 6;
                points[i + sides] = points[i] + Vector3.down * .68f;
                if (i < 2) continue;
                int k = (i - 2) * 6;
                indices[k] = 0; indices[k + 1] = i - 1; indices[k + 2] = i;
                indices[k + 3] = sides; indices[k + 4] = sides + i; indices[k + 5] = sides + i - 1;
            }
            return new Mesh { name = "RotorSupport", vertices = points, triangles = indices };
        }

        // 호스트 자세를 받은 시점의 지지면에서 발의 상대 위치를 찾는다. 빌딩은 무너질 때까지 고정이다.
        internal Transform RiderFrame(Vector3 point, out Vector3 foot)
        {
            foot = default;
            if (kind == KineticKind.Tower || !deck.enabled) return null;
            foot = body.InverseTransformPoint(point);
            const float edge = .25f;
            if (Mathf.Abs(foot.y) > edge) return null;
            var size = deck.size;
            if (Mathf.Abs(foot.x) <= size.x * .5f + edge && Mathf.Abs(foot.z) <= size.z * .5f + edge)
                return visual;
            return hub && foot.x * foot.x + foot.z * foot.z <= (6 + edge) * (6 + edge) ? visual : null;
        }

        internal void SetTick(int tick, LandmarkClock clock = default)
        {
            var state = new KineticMotion(kind, turn, tick, clock);
            // 붕괴 때 탑에 선 주자를 강제로 아래로 끌지 않는다. 복귀가 끝나야 다시 밟을 수 있다.
            if (deck.enabled != state.Solid) deck.enabled = state.Solid;
            body.SetLocalPositionAndRotation(Vector3.forward * state.Travel, Quaternion.Euler(0, state.Yaw, 0));
        }

        internal void Present(int tick, float fraction, LandmarkClock clock = default)
        {
            var state = new KineticMotion(kind, turn, tick, clock);
            var last = tick == 0 ? state : new KineticMotion(kind, turn, tick - 1, clock);
            float travel = Mathf.Lerp(last.Travel, state.Travel, fraction);
            float yaw = Mathf.LerpAngle(last.Yaw, state.Yaw, fraction);
            float failure = Mathf.Lerp(last.Failure, state.Failure, fraction);
            visual.SetLocalPositionAndRotation(new Vector3(0, -14 * failure, travel), Quaternion.Euler(0, yaw, 0));
            float phase = kind == KineticKind.Tower ? state.Phase :
                Mathf.Repeat(last.Phase + Mathf.Repeat(state.Phase - last.Phase, 1) * Mathf.Clamp01(fraction), 1);
            model.Tick(phase, failure);
        }

        public void Dispose()
        {
            if (anchor) anchor.gameObject.SetActive(false);
            model.Dispose();
            if (anchor) Object.Destroy(anchor.gameObject);
            if (hub) Object.Destroy(hub);
        }
    }
}
