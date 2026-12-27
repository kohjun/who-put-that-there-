using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class PortalView : DeviceView
    {
        [SerializeField] private Renderer[] ring;
        [SerializeField] private Transform direction;

        public void ConfigureRing(Renderer[] bands, Transform indicator)
        {
            ring = bands;
            direction = indicator;
        }

        protected override void Prepare(DeviceSpec spec, int pair, bool exit, bool preview)
        {
            // 입구는 고리 안으로, 출구는 고리 밖으로 화살표가 향한다.
            direction.localPosition = new Vector3(0, .09f, exit ? .49f : -.49f);
            if (preview) return;
            var tint = new MaterialPropertyBlock();
            // 새 쌍과 직전 쌍의 색상 차이를 크게 두고 16번째 이후에도 첫 색으로 고정되지 않는다.
            tint.SetColor("_BaseColor", Color.HSVToRGB(Mathf.Repeat(.48f + pair * .618034f, 1), .83f, 1));
            foreach (var band in ring) band.SetPropertyBlock(tint);
        }
    }
}
