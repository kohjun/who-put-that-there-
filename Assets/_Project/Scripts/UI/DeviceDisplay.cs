using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 아홉 칸을 한 장에 촬영한다. 설치용 유령이나 네트워크 장치 목록에 넣지 않는다.
    internal sealed class DeviceDisplay : System.IDisposable
    {
        private readonly GameObject root;
        private readonly Camera camera;
        private readonly RenderTexture sheet;
        private readonly Item[] items = new Item[BuildController.ShopSize];
        private static readonly System.Collections.Generic.HashSet<int> Seats = new();
        private int seat = -1, hovered = -1;
        private float turnedAt, next;
        private bool drawn;

        private sealed class Item
        {
            internal DeviceKind Kind;
            internal DeviceView Model;
            private readonly Renderer[] parts;
            private readonly Vector3 centre;

            internal Item(Transform parent, int index, DeviceKind kind, DeviceSpec spec)
            {
                Kind = kind;
                Model = DeviceView.Spawn(kind, spec, 0, false, false);
                if (!Model) return;
                Model.transform.SetParent(parent, false);
                Model.Show(parent.position, 0, true, false, true, 0);
                foreach (var shape in Model.GetComponentsInChildren<Collider>(true)) shape.enabled = false;
                parts = Model.GetComponentsInChildren<Renderer>();
                foreach (var piece in parts)
                {
                    piece.gameObject.layer = 2;
                    piece.shadowCastingMode = ShadowCastingMode.Off;
                    piece.receiveShadows = false;
                }
                centre = new Vector3((index % 3 - 1) * 3, (1 - index / 3) * 3, 6);
                Turn(0);
            }

            internal void Turn(float delta)
            {
                if (!Model || parts.Length == 0) return;
                var t = Model.transform;
                t.localRotation = Orientation(Kind, delta);
                t.localScale = Vector3.one;
                t.localPosition = Vector3.zero;
                // 부품이 회전축 한쪽에 몰린 망치와 대포도 정중앙에 맞춘다.
                Bounds box = parts[0].bounds;
                for (int i = 1; i < parts.Length; ++i) box.Encapsulate(parts[i].bounds);
                float extent = Mathf.Max(box.size.x, box.size.y);
                float scale = 2.77f / Mathf.Max(.01f, Mathf.Max(extent, box.size.z * .39f));
                t.localScale = Vector3.one * scale;
                t.localPosition = centre - (box.center - t.parent.position) * scale;
            }
        }

        // 전시 카메라는 +Z 방향을 본다. 장치 윗면의 법선이 렌즈(-Z)를 향하도록 기울인다.
        internal static Quaternion Orientation(DeviceKind kind, float turn)
        {
            float yaw = kind == DeviceKind.RotatingHammer ? 73 :
                kind == DeviceKind.TeleportPortal ? 158 : 142;
            float tilt = DeviceShelf.GroupOf(kind) == ShopGroup.Floor ||
                kind == DeviceKind.MovingPlatform || kind == DeviceKind.FakeFloor ||
                kind == DeviceKind.JumpPad || kind == DeviceKind.SpeedPad ? 43 : 29;
            return Quaternion.Euler(-tilt, 0, 0) * Quaternion.Euler(0, yaw + turn, 0);
        }

        internal DeviceDisplay()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            sheet = DisplaySamples.Create(768, 768, "WorkshopTray");
            sheet.wrapMode = TextureWrapMode.Clamp;
            if (!sheet.Create()) return;
            root = new GameObject("DeviceDisplay");
            seat = 0;
            while (!Seats.Add(seat)) seat++;
            root.transform.position = new Vector3(seat * 24, 3250, 0);
            camera = root.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 4.5f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 12;
            camera.aspect = 1;
            camera.targetTexture = sheet;
            camera.cullingMask = 1 << 2;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            Showroom.AddFill(root.transform, true);
            var fill = root.GetComponentInChildren<Light>();
            fill.intensity = 5;
            fill.range = 12;
            fill.spotAngle = 118;
            // 모서리 카드도 동일한 광원 원뿔 안에 둔다. 비싼 그림자 투영은 켜지 않는다.
            fill.innerSpotAngle = 105;
        }

        internal static Rect Source(int slot) =>
            new Rect((slot % 3) / 3f, (2 - slot / 3) / 3f, 1f / 3, 1f / 3);

        internal void Prepare(BuildController build, int hot, float now)
        {
            if (!root) return;
            var cards = build.Local.Cards;
            var shelf = build.Room.CreditBuild ? build.Shelf : null;
            bool dirty = !drawn;
            for (int i = 0; i < items.Length; i++)
            {
                int index = shelf != null ? shelf.Index(build.ShopPage, i) : i < cards.Length ? i : -1;
                if (items[i] != null)
                {
                    if (index >= 0 && items[i].Kind == cards[index]) continue;
                    if (items[i].Model)
                    {
                        items[i].Model.gameObject.SetActive(false);
                        Object.Destroy(items[i].Model.gameObject);
                    }
                    items[i] = null;
                    dirty = true;
                }
                if (index < 0) continue;
                var kind = cards[index];
                items[i] = new Item(root.transform, i, kind, build.Room.Spec(kind));
                dirty = true;
            }
            if (hovered != hot)
            {
                if (hovered >= 0) items[hovered]?.Turn(0);
                hovered = hot;
                turnedAt = now;
                dirty = true;
            }
            if (hovered >= 0 && !VisualBudget.Economy && (dirty || now >= next))
            {
                float age = now - turnedAt;
                float tilt = Mathf.SmoothStep(0, 1, age * 2.5f);
                items[hovered]?.Turn(tilt * (28 + 26 * Mathf.Sin(2.4f * age)));
                dirty = true;
                next = now + 1f / 30;
            }
            if (!dirty) return;
            camera.Render();
            drawn = true;
        }

        internal bool Draw(Rect area, int slot, DeviceKind kind)
        {
            if (!drawn || items[slot] == null || items[slot].Kind != kind || !items[slot].Model) return false;
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTextureWithTexCoords(area, sheet, Source(slot), true);
            return true;
        }

        public void Dispose()
        {
            if (seat >= 0) Seats.Remove(seat);
            seat = -1;
            if (root)
            {
                camera.targetTexture = null;
                root.SetActive(false);
                Object.Destroy(root);
            }
            if (!sheet) return;
            sheet.Release();
            Object.Destroy(sheet);
        }
    }
}
