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
            var local = Matrix4x4.Translate(-Vector3.Lerp(site.Entrance, site.Exit, .5f));
            var slope = Matrix4x4.identity;
            slope.m12 = (site.Entrance.y - site.Exit.y) / site.Length;
            var scale = Matrix4x4.Scale(new Vector3(2f / site.Width, 1f / site.Ceiling, 2f / site.Length));
            return scale * slope * local * course.worldToLocalMatrix;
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
