using UnityEngine;

namespace WhoPutThatThere
{
    // 기본 로봇의 기존 메시와 머티리얼만 공유하는 장식이다. 프리팹 생성기와
    // 구버전 플레이어 인스턴스가 같은 조립 경로를 쓴다. 충돌체나 물리 관절은 추가하지 않는다.
    internal sealed class RunnerSignal
    {
        private readonly Transform beacon, mast, sparks, lens;
        private readonly Renderer lamp;
        private readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private Color lastColor;

        private RunnerSignal(Transform beacon, Transform mast, Transform lens, Transform sparks)
        {
            this.beacon = beacon;
            this.mast = mast;
            this.lens = lens;
            this.sparks = sparks;
            lamp = lens.GetComponent<Renderer>();
            sparks.gameObject.SetActive(false);
        }

        internal static RunnerSignal Attach(Transform body, Transform head)
        {
            // 교체 모델, 사용자가 이름을 바꾼 부품은 그대로 둔다.
            if (!head) return null;
            var socket = head.Find("SignalBeacon");
            var stars = body.Find("StunSparks");
            // 모델만 복제하는 꾸미기 화면은 이름에 (Clone)이 붙는다.
            // 새 파츠를 만들지 않고 이 리그에 이미 있는 신호와 기절 별만 다시 연결한다.
            if (body.name != "WindupRunner" &&
                (!socket || !stars || !body.TryGetComponent<WindupRig>(out _))) return null;
            if (!socket && !stars)
            {
                var visor = head.Find("Visor");
                if (!visor || !visor.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return null;
                var sphere = filter.sharedMesh;
                // 사용자 메시를 안테나나 별로 복제하지 않도록 원래의 구형 부품 조합만 허용한다.
                Material Paint(Transform part) =>
                    part.TryGetComponent<MeshFilter>(out var mesh) && mesh.sharedMesh == sphere &&
                    part.TryGetComponent<MeshRenderer>(out var surface) ? surface.sharedMaterial : null;
                Material ink, gold, mint;
                bool skinned = body.TryGetComponent<WindupRig>(out var rig);
                if (skinned)
                {
                    if (!WindupInk.StockVisor(sphere, rig.Skin)) return null;
                    sphere = rig.Skin.signal;
                    ink = rig.Skin.ink;
                    gold = rig.Skin.honey;
                    mint = rig.Skin.lamp;
                }
                else
                {
                    var crest = head.Find("Crest");
                    var indicator = body.Find("Indicator");
                    if (!crest || !indicator) return null;
                    ink = Paint(visor);
                    gold = Paint(crest);
                    mint = Paint(indicator);
                }
                if (!ink || !gold || !mint) return null;

                void Ball(Transform parent, string name, Vector3 offset, Vector3 size, Material paint)
                {
                    var part = Joint(parent, name, offset);
                    part.localScale = size;
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh = sphere;
                    var renderer = part.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = paint;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                socket = Joint(head, "SignalBeacon", skinned ? new Vector3(.285f, .42f, -.147f) : new Vector3(.205f, .408f, -.09f));
                Ball(socket, "Base", Vector3.zero, new Vector3(.163f, .112f, .163f), ink);
                var joint = Joint(socket, "Mast", Vector3.zero);
                Ball(joint, "Stem", Vector3.up * .135f, new Vector3(.046f, .28f, .046f), ink);
                Ball(joint, "Ring", Vector3.up * .22f, new Vector3(.13f, .074f, .13f), gold);
                Ball(joint, "Bulb", Vector3.up * .304f, Vector3.one * .175f, mint);

                stars = Joint(body, "StunSparks", Vector3.zero);
                for (int i = 0; i < 3; ++i)
                {
                    var orbit = Joint(stars, "Orbit", Vector3.zero);
                    orbit.localRotation = Quaternion.Euler(0, 120 * i, 0);
                    var star = Joint(orbit, "Spark", new Vector3(.48f, i == 1 ? .09f : 0, 0));
                    star.localRotation = Quaternion.Euler(0, 0, 18);
                    Ball(star, "Ray", Vector3.zero, new Vector3(.085f, .266f, .085f), gold);
                    Ball(star, "Halo", Vector3.zero, new Vector3(.205f, .068f, .205f), gold);
                }
            }

            // 네트워크에서 로컬 캐릭터를 복제하면 이미 장식이 있으므로 연결만 복원한다.
            if (!socket || !stars) return null;
            var mast = socket.Find("Mast");
            var bulb = mast ? mast.Find("Bulb") : null;
            return bulb && bulb.GetComponent<Renderer>() ? new RunnerSignal(socket, mast, bulb, stars) : null;
        }

        private static Transform Joint(Transform parent, string name, Vector3 offset)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = offset;
            joint.gameObject.layer = parent.gameObject.layer;
            return joint;
        }

        internal void ResetPose()
        {
            sparks.gameObject.SetActive(false);
            mast.localRotation = Quaternion.identity;
            lens.localScale = Vector3.one * .175f;
            lamp.SetPropertyBlock(null);
            lastColor = default;
        }

        internal void Animate(Transform head, in RunnerMotion motion, float pitch, float roll, float time, bool visible)
        {
            if (beacon.gameObject.activeSelf != visible) beacon.gameObject.SetActive(visible);
            bool dizzy = visible && motion.Stunned;
            if (sparks.gameObject.activeSelf != dizzy) sparks.gameObject.SetActive(dizzy);
            if (!visible) return;
            if (dizzy)
            {
                // 뒤집힌 인형의 머리를 따라 별이 몸통 속으로 들어가지 않게 한다.
                var anchor = head.position;
                var center = sparks.parent.position;
                float turnover = Mathf.InverseLerp(.18f, -.15f, anchor.y - center.y);
                anchor = Vector3.Lerp(anchor, center + Vector3.up * .38f, turnover);
                sparks.SetPositionAndRotation(anchor + Vector3.up * (.58f + .05f * Mathf.Sin(time * 11f)),
                    Quaternion.Euler(8, time * 295f, -8));
            }

            mast.localRotation = Quaternion.Euler(pitch, 0, roll);
            float pulse = dizzy ? .27f * Mathf.Abs(Mathf.Sin(time * 15f)) :
                .32f * motion.Launch + .27f * motion.GetUp + .16f * motion.Landing;
            lens.localScale = Vector3.one * (.175f * (1 + pulse));
            Color color = dizzy ? new Color(1, .14f, .07f) :
                motion.Diving || motion.Hanging ? new Color(1, .65f, .08f) :
                !motion.Grounded ? new Color(.25f, .67f, 1) : new Color(.35f, 1, .7f);
            if (color == lastColor) return;
            lamp.GetPropertyBlock(tint);
            tint.SetColor(BaseColor, color);
            lamp.SetPropertyBlock(tint);
            lastColor = color;
        }
    }
}
