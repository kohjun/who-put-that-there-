using UnityEngine;

namespace WhoPutThatThere
{
    // 한 번에 한 경기장만 활성화된다. 재질을 복제하거나 건물마다 실시간 광원을 추가하지 않는다.
    internal static class HallLighting
    {
        private static readonly int Projection = Shader.PropertyToID("_WpttHallFromWorld");
        private static readonly int Fill = Shader.PropertyToID("_WpttHallFill");

        // 입구와 출구를 -1, +1로 맞춘다. 바닥 아래층에 색이 새지 않도록 경사를 먼저 뺀다.
        internal static Matrix4x4 Frame(Transform course, PassageSite site)
        {
            var middle = Vector3.Lerp(site.Entrance, site.Exit, .5f);
            // 천공 도약탑은 오르막이 끝난 뒤 평지로 이어진다. 두 면 위의 높이를 함께 전달한다.
            bool landing = site.Power == LandmarkPower.Moon;
            if (landing) middle.y = site.Center.y;
            var local = Matrix4x4.Translate(-middle);
            var slope = Matrix4x4.identity;
            slope.m12 = 2 * (site.Entrance.y - middle.y) / site.Length;
            var scale = Matrix4x4.Scale(new Vector3(2f / site.Width, 1f / site.Ceiling, 2f / site.Length));
            var frame = scale * slope * local * course.worldToLocalMatrix;
            // x,z는 평면 좌표, y는 경사 기준 높이, w는 평지 기준 높이다.
            var flat = Matrix4x4.Translate(Vector3.down * site.Exit.y) * course.worldToLocalMatrix;
            frame.SetRow(3, landing ? flat.GetRow(1) / site.Ceiling : frame.GetRow(1));
            return frame;
        }

        internal static void Bind(Transform course, PassageSite site)
        {
            Vector4 fill = site.Theme switch
            {
                CourseTheme.Bubble => new Vector4(.32f,.92f,1f,1),
                CourseTheme.Candy => new Vector4(1f,.55f,.54f,1),
                CourseTheme.Midnight => new Vector4(.48f,.54f,1f,1),
                CourseTheme.Scrap => new Vector4(1f,.52f,.24f,1),
                CourseTheme.Clockwork => new Vector4(1f,.78f,.41f,1),
                CourseTheme.Express => new Vector4(.41f,1f,.81f,1),
                _ => new Vector4(.55f,.78f,1f,1)
            };
            if (VisualBudget.Economy) fill.w = .5f;
            Shader.SetGlobalMatrix(Projection, Frame(course, site));
            Shader.SetGlobalVector(Fill, fill);
        }

        internal static void Clear() => Shader.SetGlobalVector(Fill, Vector4.zero);
    }
}
