using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // 한 번만 장식 노드를 찾는다. 원래 위치 기준으로 계산해 장시간 실행해도 드리프트가 누적되지 않는다.
    internal sealed class SkyFactoryMotion : System.IDisposable
    {
        private readonly Transform horizon, launch;
        private readonly FactoryDocks docks;
        private readonly StartingDock wings = new();
        private readonly ThroughHall passage = new();
        private readonly Camera raceLens;
        private readonly FactoryPanels panels;
        private readonly FactoryDaylight daylight;
        private readonly Shader enamel;
        private CourseTheme theme;
        private CourseSkyline skyline, skyPort;
        private BubbleHarbor harbor;
        internal CourseSkyline District => theme == CourseTheme.Sky ? skyPort : skyline;
        private readonly List<(Transform node, Vector3 center)> clouds = new List<(Transform, Vector3)>();
        private readonly List<(Transform node, Quaternion rest)> gears = new List<(Transform, Quaternion)>();
        private readonly List<(Transform node, Vector3 basePoint)> steam = new List<(Transform, Vector3)>();

        public SkyFactoryMotion(Transform course, Camera lens = null)
        {
            raceLens = lens;
            horizon = course.Find("07_Horizon");
            var goal = course.Find("06_Packing/FinishPlaza/WindUpGear");
            if (goal && !goal.GetComponentInChildren<Collider>(true))
                gears.Add((goal, goal.localRotation));

            // 수동 편집으로 판정 오브젝트가 들어간 그룹은 위치와 활성 상태를 건드리지 않는다.
            if (!horizon || !horizon.gameObject.activeSelf || horizon.GetComponentInChildren<Collider>(true))
            {
                horizon = null;
                return;
            }
            launch = course.Find("01_Launch");
            if (launch)
            {
                docks = FactoryDocks.Create(launch, horizon);
                panels = new FactoryPanels(course);
                var surface = launch.Find("LaunchPlaza/Deck");
                if (surface && surface.TryGetComponent<MeshRenderer>(out var renderer) && renderer.sharedMaterial)
                    enamel = renderer.sharedMaterial.shader;
                daylight = FactoryDaylight.Create(lens, course);
            }
            foreach (Transform child in horizon.GetComponentsInChildren<Transform>())
            {
                switch (child.name)
                {
                    case "Cloud": clouds.Add((child, child.localPosition)); break;
                    case "WindUpGear": gears.Add((child, child.localRotation)); break;
                    case "Steam" when child.localScale == Vector3.one:
                        steam.Add((child, child.localPosition));
                        break;
                }
            }
        }

        public void Tick(float time, bool building, CourseLayout layout = null, LandmarkSignal? signal = null)
        {
            // 쿼터뷰에서 공장과 구름이 설치 영역을 가리지 않게 한다.
            if (signal.HasValue && signal.Value.Networked) time = signal.Value.Seconds;
            var next = layout?.Theme ?? CourseTheme.Sky;
            if (next != theme)
            {
                skyline?.Dispose();
                skyline = null;
                harbor?.Dispose();
                harbor = null;
                theme = next;
            }
            bool original = theme == CourseTheme.Sky;
            if (!building && !original && skyline == null && enamel && horizon)
                skyline = new CourseSkyline(horizon.parent, enamel, theme, daylight);
            bool showHorizon = !building && skyline == null;
            if (horizon && horizon.gameObject.activeSelf != showHorizon) horizon.gameObject.SetActive(showHorizon);
            skyline?.Tick(layout, time, !building, signal);
            if (!building && theme == CourseTheme.Bubble && harbor == null && enamel && horizon)
                harbor = new BubbleHarbor(horizon.parent, enamel);
            harbor?.Tick(layout, time, !building);
            // 같은 배경에서도 탑과 환승역은 시간대가 다르다. 배치할 때 판별한 결과를 재사용한다.
            daylight?.Tick(building, theme, skyline?.Profile ?? CourseProfile.Standard);
            // 사용자 코스에서는 원본 발판이 꺼진다. 새 도크와 안내등도 함께 숨긴다.
            bool baseCourse = original && launch && launch.gameObject.activeSelf && (layout == null || !layout.IsCustom);
            panels?.Apply(baseCourse);
            bool showFactory = showHorizon && baseCourse;
            docks?.Tick(time, showFactory);
            if (showFactory && enamel && horizon && skyPort == null)
                skyPort = new CourseSkyline(horizon, enamel, CourseTheme.Sky, daylight);
            skyPort?.Tick(null, time, showFactory, signal);
            if (horizon)
            {
                bool foreground = original ? showFactory : !building;
                wings.Tick(horizon.parent, District, layout, foreground);
                passage.Tick(horizon.parent, raceLens, District, layout, foreground, signal ?? LandmarkSignal.Ambient(time));
            }
            if (!showHorizon) return;
            for (int i = 0; i < gears.Count; ++i)
            {
                var (node, rest) = gears[i];
                if (node) node.localRotation = rest * Quaternion.AngleAxis(time * (i % 2 == 0 ? 25 : -18), Vector3.forward);
            }
            for (int i = 0; i < clouds.Count; ++i)
            {
                var (node, center) = clouds[i];
                float phase = time * .26f + i * 2.2f;
                if (node) node.localPosition = center + new Vector3(1.6f * Mathf.Sin(phase), .68f * Mathf.Cos(phase * 2), 0);
            }
            for (int i = 0; i < steam.Count; i++)
            {
                var (node, basePoint) = steam[i];
                if (!node) continue;
                float t = Mathf.Repeat(time * .32f + i * .39f, 1);
                node.localPosition = basePoint + new Vector3(t * t * 2.4f, t * 6, 0);
                node.localScale = Vector3.one * (2.3f * Mathf.Sin(t * Mathf.PI));
            }
        }

        public void Dispose()
        {
            Restore();
            docks?.Dispose();
            panels?.Dispose();
            daylight?.Dispose();
        }

        public void Restore()
        {
            passage.Dispose();
            wings.Dispose();
            skyline?.Dispose();
            skyline = null;
            harbor?.Dispose();
            harbor = null;
            skyPort?.Dispose();
            skyPort = null;
            theme = CourseTheme.Sky;
            daylight?.Restore();
            docks?.Tick(0, false);
            panels?.Apply(false);
            if (horizon) horizon.gameObject.SetActive(true);
            foreach (var (node, center) in clouds) if (node) node.localPosition = center;
            foreach (var (node, rest) in gears) if (node) node.localRotation = rest;
            foreach (var (node, basePoint) in steam)
            {
                if (!node) continue;
                node.localPosition = basePoint;
                node.localScale = Vector3.one;
            }
        }
    }
}
