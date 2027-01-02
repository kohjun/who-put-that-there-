using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 두 가지 도료와 윤곽선을 주자·전시대가 공유한다. 원본 스킨과 플레이어별 색상 블록은 수정하지 않는다.
    internal sealed class WindupInk : System.IDisposable
    {
        private static Material ink, frame, suit;
        private static Mesh trimmed, trimmedFar, shell, shellFar, visor;
        private static bool standard;
        internal bool HeroGloves { get; private set; }
        internal static bool StockVisor(Mesh mesh, WindupSkin skin) =>
            mesh && (mesh == skin.visor || skin == stock && mesh == visor);
        private static WindupSkin stock;
        private static int users;
        private readonly Renderer[] parts;
        private readonly WindupSkin skin;

        internal static WindupInk Attach(WindupRig rig)
        {
            if (!Application.isPlaying || !rig.Skin || !rig.isActiveAndEnabled ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            if (users == 0)
            {
                var line = Resources.Load<Shader>("VFX/WindupInk");
                if (line && line.isSupported)
                    ink = new Material(line) { name = "WindupInk", hideFlags = HideFlags.HideAndDontSave };
                stock = Resources.Load<WindupSkin>(WindupSkin.Resource);
                standard = WindupHero.Standard(stock);
                var finish = Resources.Load<Shader>("VFX/WindupFinish");
                if (stock && stock.Ready && finish && finish.isSupported)
                {
                    frame = Coating(finish, stock.paint, true);
                    suit = Coating(finish, stock.enamel, false);
                }
            }
            return new WindupInk(rig);
        }

        // 원본과 다른 셰이더, 표면 설정, 작업복 텍스처를 쓰면 그 재질을 그대로 둔다.
        // 에디터에서 저장한 Lit의 로컬 키워드는 재임포트와 그래픽 API에 따라 다시 만들어진다.
        // 원본을 식별할 때는 WindupBaker가 만든 세 개의 실제 팔레트와 치수를 확인한다.
        private static bool Swatch(Material source, string slot, string name)
        {
            var texture = source.GetTexture(slot);
            return texture && texture.name == name && texture.width == 16 && texture.height == 1;
        }

        internal static Material Coating(Shader finish, Material source, bool palette)
        {
            if (!source.shader || source.shader.name != "Universal Render Pipeline/Lit" ||
                source.GetFloat("_Surface") != 0 || source.GetFloat("_AlphaClip") != 0 ||
                source.IsKeywordEnabled("_NORMALMAP") || source.IsKeywordEnabled("_PARALLAXMAP") ||
                source.IsKeywordEnabled("_OCCLUSIONMAP")) return null;

            if (palette)
            {
                if (source.name != "Porcelain" || !Swatch(source, "_BaseMap", "Swatches") ||
                    !Swatch(source, "_MetallicGlossMap", "Finish") || !Swatch(source, "_EmissionMap", "LED")) return null;
            }
            else
            {
                var texture = source.GetTexture("_BaseMap");
                if (source.name != "Suit" || (texture && texture != Texture2D.whiteTexture) ||
                    source.GetTexture("_EmissionMap") || source.GetTexture("_MetallicGlossMap") ||
                    source.GetFloat("_Metallic") != 0) return null;
            }
            var material = new Material(finish)
            {
                name = "WindupFinish_" + source.name,
                hideFlags = HideFlags.HideAndDontSave
            };
            material.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            material.SetFloat("_Smoothness", source.GetFloat("_Smoothness"));
            if (palette)
            {
                material.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                material.SetTexture("_MetallicGlossMap", source.GetTexture("_MetallicGlossMap"));
                material.SetTexture("_EmissionMap", source.GetTexture("_EmissionMap"));
                material.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            return material;
        }

        private WindupInk(WindupRig rig)
        {
            ++users;
            skin = rig.Skin;
            parts = rig.GetComponentsInChildren<Renderer>(true);
            VisualBudget.Changed += Quality;
            Quality(VisualBudget.Economy);
        }

        private void Quality(bool economy)
        {
            // 처음 고품질 외장이 필요할 때만 파일을 읽는다. 실패하면 0.59 외장을 유지한다.
            if (!economy && standard && skin == stock && frame && suit && !trimmed && !shell)
            {
                var asset = Resources.Load<TextAsset>(WindupHero.Resource);
                var hero = asset ? WindupHero.Read(stock, asset.bytes) : null;
                if (hero != null)
                {
                    trimmed = hero[0];
                    shell = hero[1];
                    trimmedFar = hero[2];
                    shellFar = hero[3];
                    visor = hero[4];
                }
                else Debug.LogWarning("WindupHero.bytes를 읽을 수 없어 이전 태엽 외장을 사용합니다.");
            }
            bool nearHands = false, farHands = false;
            foreach (var r in parts)
            {
                if (!r || !skin) continue;
                var current = r.sharedMaterial;
                if (visor && r is MeshRenderer && r.name == "Visor" && r.TryGetComponent<MeshFilter>(out var pane))
                {
                    bool apply = !economy && skin == stock && (current == skin.paint || current == frame)
                        && r.sharedMaterials.Length == 1;
                    if (apply && pane.sharedMesh == skin.visor) pane.sharedMesh = visor;
                    else if (!apply && pane.sharedMesh == visor) pane.sharedMesh = skin.visor;
                }
                // 꾸미기 전시대는 이미 장식한 주자를 복제하기도 한다. 교체한 도료와
                // 절약 모드에서는 공용 메시를 반환하고 원래 외장으로 복원한다.
                if (r is SkinnedMeshRenderer previous && (economy || skin != stock || current != frame))
                {
                    var active = previous.sharedMesh;
                    if (active && (active == trimmed || active == trimmedFar))
                    {
                        previous.sharedMesh = active == trimmed ? skin.frame : skin.frameFar;
                        previous.quality = SkinQuality.Bone1;
                    }
                }
                if (r is SkinnedMeshRenderer enamel && (economy || skin != stock || current != suit))
                {
                    if (shell && enamel.sharedMesh == shell) enamel.sharedMesh = skin.suit;
                    if (shellFar && enamel.sharedMesh == shellFar) enamel.sharedMesh = skin.suitFar;
                }
                if (!current) continue;
                // 대기실에서 복제한 모델에는 이미 런타임 도료와 윤곽선이 있을 수 있다.
                var original = current == frame ? skin.paint : current == suit ? skin.enamel : current;
                if (original != skin.paint && original != skin.enamel) continue;
                var mats = r.sharedMaterials;
                bool lined = mats.Length == 2 && ink && mats[1] == ink;
                if (mats.Length != 1 && !lined) continue;
                bool near = false;
                bool coat = !economy && skin == stock;
                if (r is SkinnedMeshRenderer body)
                {
                    var model = body.sharedMesh;
                    bool main = original == skin.paint;
                    if (standard && coat && main && frame && (model == skin.frame || model == skin.frameFar))
                    {
                        bool distant = model == skin.frameFar;
                        if (distant && !trimmedFar) trimmedFar = WindupTrim.Make(skin, true);
                        if (!distant && !trimmed) trimmed = WindupTrim.Make(skin);
                        var tailored = distant ? trimmedFar : trimmed;
                        if (tailored)
                        {
                            // 원본 프리팹에 저장된 한 본 제한을 두 관절 소매에만 풀어 준다.
                            body.quality = SkinQuality.Bone2;
                            body.sharedMesh = model = tailored;
                        }
                    }
                    if (standard && coat && !main && suit)
                    {
                        if (model == skin.suit)
                        {
                            if (!shell) shell = WindupShell.Make(skin, false);
                            if (shell) body.sharedMesh = model = shell;
                        }
                        else if (model == skin.suitFar)
                        {
                            if (!shellFar) shellFar = WindupShell.Make(skin, true);
                            if (shellFar) body.sharedMesh = model = shellFar;
                        }
                    }
                    if (main && visor)
                    {
                        nearHands |= model == trimmed;
                        farHands |= model == trimmedFar;
                    }
                    near = model && model.subMeshCount == 1 &&
                        (main ? model == skin.frame || model == trimmed : model == skin.suit || model == shell);
                    coat &= near || (model && (main ? model == skin.frameFar || model == trimmedFar : model == skin.suitFar || model == shellFar));
                }
                else
                {
                    coat &= r is MeshRenderer && original == skin.paint &&
                        r.name is "Visor" or "Eyes" or "Headgear" or "Mark" or "Patch";
                }

                var replacement = original == skin.paint ? frame : suit;
                var desired = coat && replacement ? replacement : original;
                bool outline = near && !economy && ink;
                if (desired == current && lined == outline) continue;
                r.sharedMaterials = outline ? new[] { desired, ink } : new[] { desired };
            }
            HeroGloves = nearHands && farHands;
        }

        public void Dispose()
        {
            VisualBudget.Changed -= Quality;
            Quality(true);
            if (--users > 0) return;
            if (trimmed) Object.Destroy(trimmed);
            if (trimmedFar) Object.Destroy(trimmedFar);
            if (shell) Object.Destroy(shell);
            if (shellFar) Object.Destroy(shellFar);
            if (visor) Object.Destroy(visor);
            trimmed = trimmedFar = shell = shellFar = visor = null;
            standard = false;
            if (ink) Object.Destroy(ink);
            if (frame) Object.Destroy(frame);
            if (suit) Object.Destroy(suit);
            ink = frame = suit = null;
            stock = null;
        }
    }
}
