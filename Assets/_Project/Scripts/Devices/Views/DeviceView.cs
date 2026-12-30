using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere
{
    /// <summary>호스트가 결정한 자세와 작동 상태를 표시한다. 장치마다 별도 Update를 두지 않는다.</summary>
    [DisallowMultipleComponent]
    public class DeviceView : MonoBehaviour
    {
        [SerializeField] private Transform model;
        [SerializeField] private Vector2 originalSize;
        [SerializeField] private Material allowedPreview;
        [SerializeField] private Material blockedPreview;
        [SerializeField] private Renderer[] markings;
        [SerializeField, Tooltip("직접 만든 기계를 쓸 때 자동 장식과 모서리 마감을 생략합니다.")]
        private bool keepCustomModel = false;
        private ToyPlacementGuide guide;
        private MeshRenderer indicator;
        private Material lastSignal;
        private Transform travelSign;
        private Quaternion outbound;
        private DeviceSpec travel;
        private bool returning;
        private Renderer[] previewParts;
        private bool? previousValidity;
        private ToyReaction reaction;

        internal void React(int tick, float fraction, int trigger) => reaction?.Sample(tick, fraction, trigger);

        protected Transform Model => model;
        protected float OriginalDepth => originalSize.y;

        public void Configure(Transform body, DeviceSpec original, Material allowed, Material blocked, Renderer[] signs)
        {
            model = body;
            originalSize = new Vector2(original.Width, original.Depth);
            allowedPreview = allowed;
            blockedPreview = blocked;
            markings = signs;
        }

        public static DeviceView Spawn(DeviceKind kind, DeviceSpec spec, int owner, bool exit, bool preview)
        {
            var definition = DeviceDefinition.Load(kind);
            if (!definition || !definition.Prefab) return null;
            var view = Instantiate(definition.Prefab);
            // 프리팹 생성 후 Inspector에서 크기를 바꿔도 호스트의 실제 판정 범위와 일치시킨다.
            view.model.localScale = new Vector3(spec.Width / view.originalSize.x, 1, spec.Depth / view.originalSize.y);
            Transform mount = null;
            if (!view.keepCustomModel)
            {
                var trim = ToyDeviceShell.Fit(kind, view.transform, view.model, spec.AngularSpeed);
                if (trim && !preview)
                {
                    mount = trim.transform.parent;
                    if (kind is DeviceKind.Punch or DeviceKind.Crusher or DeviceKind.Cannon or DeviceKind.Laser)
                        view.indicator = trim;
                    if (kind is DeviceKind.MovingPlatform or DeviceKind.MovingWall)
                    {
                        view.travelSign = view.model.Find(kind == DeviceKind.MovingWall ? "Push" : "Travel");
                        if (view.travelSign) view.outbound = view.travelSign.localRotation;
                        view.travel = spec;
                    }
                }
            }
            view.Prepare(spec, owner, exit, preview);
            if (mount) view.reaction = new ToyReaction(kind, spec, mount, view.model, exit);
            if (preview)
            {
                view.guide = new ToyPlacementGuide(view.transform, kind, spec);
                view.MakePreview();
            }
            return view;
        }

        protected virtual void Prepare(DeviceSpec spec, int owner, bool exit, bool preview) { }

        public void Show(Vector3 position, float yaw, bool solid, bool shaking, bool valid, int tick = 0)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            if (previewParts != null && valid != previousValidity)
            {
                foreach (var part in previewParts)
                    part.sharedMaterial = PreviewMaterial(valid);
                guide.Show(valid);
                previousValidity = valid;
            }
            if (travelSign)
            {
                // 보정으로 이전 틱에 돌아가도 바닥 예고선과 상판 화살표가 같은 방향을 가리킨다.
                bool reverse = DeviceStrokes.Returning(travel, tick, out _);
                if (reverse != returning)
                {
                    travelSign.localRotation = reverse ? outbound * Quaternion.Euler(0, 180, 0) : outbound;
                    returning = reverse;
                }
            }
            SetSurface(solid, shaking, tick);
        }

        protected void SetIndicator(bool active, bool warning)
        {
            if (!indicator) return;
            var paint = ToyDeviceShell.Indicator(active, warning);
            if (lastSignal == paint) return;
            lastSignal = paint;
            indicator.sharedMaterial = paint;
        }

        protected virtual void SetSurface(bool solid, bool shaking, int tick) { }

        internal Material PreviewMaterial(bool valid) => valid ? allowedPreview : blockedPreview;

        private void MakePreview()
        {
            previewParts = GetComponentsInChildren<Renderer>(true);
            foreach (var part in previewParts)
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.receiveShadows = false;
            }

            // 방향 표식은 배치 가능 색에 묻히지 않도록 밝게 남긴다.
            if (markings.Length == 0) return;
            var highlight = new MaterialPropertyBlock();
            highlight.SetColor("_BaseColor", new Color(1, 1, 1, .9f));
            foreach (var mark in markings) mark.SetPropertyBlock(highlight);
        }
    }
}
