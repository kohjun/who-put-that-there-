using UnityEngine;

namespace WhoPutThatThere
{
    // 움직이는 발판과 가짜 바닥은 똑같은 지지면을 쓴다. 설치 미리보기에는 지지면을 만들지 않는다.
    public sealed class PlatformView : DeviceView
    {
        private BoxCollider surface;

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview)
        {
            if (preview) return;
            surface = gameObject.AddComponent<BoxCollider>();
            surface.center = new Vector3(0, -.15f, 0);
            surface.size = new Vector3(spec.Width, .3f, spec.Depth);
        }

        protected override void SetSurface(bool solid, bool shaking, int tick)
        {
            if (surface && surface.enabled != solid) surface.enabled = solid;
            if (Model.gameObject.activeSelf != solid) Model.gameObject.SetActive(solid);
            // 경고 진동은 접지와 탑승자의 위치를 바꾸지 않는다.
            Model.localRotation = shaking
                ? Quaternion.Euler(0, 0, Mathf.Sin(tick * (60f / RoomSession.TickRate)) * 3f)
                : Quaternion.identity;
        }
    }
}
