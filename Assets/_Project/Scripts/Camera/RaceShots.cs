using UnityEngine;

namespace WhoPutThatThere
{
    // 카운트다운은 방 시계, 재생은 로컬의 완주 승인 이후 시간만 사용한다.
    internal sealed class RaceShots
    {
        internal const float Duration = 2.35f;
        private FinishTape tape;
        private RunnerVisual actor;
        private Transform root;
        private float age, clock, progress;
        private bool handled, skipGrid;
        internal bool Playing { get; private set; }
        internal bool ShowingRun { get; private set; }
        internal Vector3 Feet { get; private set; }

        internal void Restore() => tape?.Restore();

        internal void Reset()
        {
            tape?.Clear();
            Playing = ShowingRun = handled = skipGrid = false;
            root = null;
            actor = null;
            clock = 0;
        }

        internal void Skip()
        {
            skipGrid = true;
            if (!Playing) return;
            Playing = ShowingRun = false;
            tape?.Clear();
        }

        internal void Grid(RaceCamera camera, Transform spawn, double remaining)
        {
            if (skipGrid || !spawn || !camera.isActiveAndEnabled || camera.Reaction <= 0) return;
            float age = (float)(RoomSession.CountdownDuration - remaining);
            float sweep = Mathf.SmoothStep(0, 1, (age - .16f) / 2.12f);
            float blend = Mathf.SmoothStep(0, 1, (age - 1.63f) / 1.08f);
            if (blend >= 1) return;
            var aim = spawn.TransformPoint(0, 1.28f, -1.65f);
            float high = Mathf.Sin(sweep * Mathf.PI);
            var arm = Quaternion.Euler(0, Mathf.Lerp(163, 0, sweep), 0) *
                new Vector3(0, 1.62f + high * 4.5f, -7.45f);
            camera.Frame(aim, spawn.rotation * arm, blend);
        }

        // 16명 모두의 뼈대를 저장하지 않는다. 로컬 주자가 결승에 다가왔을 때만 녹화한다.
        internal bool Track(Transform display, BoxCollider goal, bool finished, bool enabled, float delta)
        {
            if (!enabled || !display || !goal)
            {
                if (Playing) Skip();
                tape?.Clear();
                root = null;
                if (finished) handled = true;
                return false;
            }
            // 주행과 재생에 동일한 시간원을 쓴다. 캡처나 창 전환에 소요된 실시간은 기록에 더하지 않는다.
            if (!finished && handled) Reset();
            clock += Mathf.Max(0, delta);
            if (!finished)
            {
                if (goal.bounds.SqrDistance(display.position) > 16 * 16)
                {
                    tape?.Clear();
                    root = null;
                    return false;
                }
                if (display != root)
                {
                    root = display;
                    clock = 0;
                    actor = root.GetComponentInChildren<RunnerVisual>();
                    if (!actor || actor.transform == root)
                    {
                        actor = null;
                        return false;
                    }
                    if (tape == null || !tape.Matches(actor.transform)) tape = new FinishTape(actor.transform);
                    else tape.Clear();
                }
                return false;
            }
            if (!handled)
            {
                handled = true;
                // 결승선 안에서 바로 시작하거나 포털로 건너온 경우, 빈 영상을 기다리지 않고 관전한다.
                if (display != root || !actor || tape == null || !tape.Ready(display.position)) return false;
                Playing = true;
                age = 0;
            }
            else if (Playing)
            {
                age += Mathf.Max(0, delta);
                if (age >= Duration || !root || !actor) Skip();
            }
            return Playing;
        }

#if UNITY_EDITOR
        // 테스트 코루틴에서 Camera.Render를 직접 호출하는 시점은 Update와 LateUpdate 사이일 수 있다.
        // 이전 렌즈와 같은 재생 시각의 뼈대만 복원하며 호스트와 애니메이션 시계를 진행하지 않는다.
        internal bool RestoreForCapture() => ShowingRun && tape != null && !tape.Showing && tape.Show(progress, out _);
#endif

        internal void Present(RaceCamera camera)
        {
            if (!camera.isActiveAndEnabled || !root || !actor || tape == null || !tape.Valid) return;
            if (!handled)
            {
                tape.Add(clock, root);
                return;
            }
            if (!Playing) return;
            if (age == 0)
            {
                tape.Add(clock, root, true);
                if (!tape.Ready(root.position))
                {
                    Skip();
                    return;
                }
            }
            var focus = new Pose(root.position, root.rotation);
            progress = Mathf.Clamp01((age - .22f) / 1.52f);
            ShowingRun = age >= .22f && progress < 1;
            if (ShowingRun) tape.Show(progress, out focus);
            Feet = focus.position;
            // 컷 전에는 결승선의 정면, 다시 볼 때는 옆에서 추적해 발이 닿는 순간을 드러낸다.
            float angle = age < .22f ? -19 : Mathf.Lerp(70, 17, Mathf.SmoothStep(0, 1, (age - .22f) / 1.93f));
            var arm = Quaternion.Euler(0, angle, 0) * new Vector3(0, .67f, 3.82f);
            camera.Frame(focus.position + Vector3.up * 1.02f, focus.rotation * arm, 0);
        }
    }
}
