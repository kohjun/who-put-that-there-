Shader "WhoPutThatThere/WindupFinish"
{
    Properties
    {
        [MainColor] _BaseColor ("Paint", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Swatches", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0,1)) = .42
        _MetallicGlossMap ("Finish", 2D) = "black" {}
        _EmissionMap ("LED", 2D) = "black" {}
        [HDR] _EmissionColor ("LED color", Color) = (0,0,0,0)
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "WindupFinish"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex RobotVertex
            #pragma fragment RobotFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_local_fragment _ _METALLICSPECGLOSSMAP
            // 깊이와 그림자 패스도 같은 UnityPerMaterial 레이아웃을 쓴다.
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "../Factory/HallLighting.hlsl"

            struct RobotInput
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 shell : TEXCOORD1;
                float2 pattern : TEXCOORD2;
                float2 cavity : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct RobotVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 face : TEXCOORD2;
                half4 fillAndFog : TEXCOORD3;
                half4 shell : TEXCOORD4;
                half cavity : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            RobotVaryings RobotVertex(RobotInput v)
            {
                RobotVaryings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.world = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.face = half4(v.uv, v.positionOS.xy);
                o.shell = half4(v.shell, v.pattern);
                o.cavity = saturate(v.cavity.x);
                // 전시대의 따뜻한 보조 조명은 정점에서 계산한다. 코스에는 주자마다 조명을 붙이지 않는다.
                half3 fill = 0;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                    uint count = GetAdditionalLightsCount();
                    for (uint index = 0; index < count; ++index)
                    {
                        Light lamp = GetAdditionalLight(index, o.world);
                        fill += lamp.color * lamp.distanceAttenuation * saturate(dot(lamp.direction, o.normal));
                    }
                #endif
                o.fillAndFog = half4(saturate(fill), ComputeFogFactor(o.positionCS.z));
                return o;
            }

            // 불투명한 바이저의 윗부분에만 촬영 조명을 비춘다. 가운데 눈은 머리 각도와 관계없이 비워 둔다.
            half GlassReflection(half2 xy, half3 reflected)
            {
                half2 p = xy + half2(.075h * reflected.x, .027h * reflected.y);
                p.y += .29h * p.x * p.x;
                half stripe = 1.0h - smoothstep(.011h, .039h, abs(p.y - .185h));
                half window = 1.0h - smoothstep(.09h, .141h, abs(p.x - .184h));
                half cut = smoothstep(.105h, .14h, xy.y);
                // 양쪽 끝만 살짝 비치는 가는 보조 반사판. 가운데 표정과 LED는 가리지 않는다.
                half dotLight = 1.0h - smoothstep(.009h, .022h, length(p - half2(-.28h, .182h)));
                return (stripe * window + .53h * dotLight) * cut;
            }

            half4 RobotFragment(RobotVaryings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 n = NormalizeNormalPerPixel(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.world);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadow = ComputeScreenPos(TransformWorldToHClip(i.world));
                #else
                    float4 shadow = TransformWorldToShadowCoord(i.world);
                #endif
                Light key = GetMainLight(shadow, i.world, half4(1,1,1,1));
                half3 paint = _BaseColor.rgb;
                half3 led = 0;
                half smoothness = _Smoothness;
                half metal = 0;
                half glass = 0;
                half brass = 0;
                half rubber = 0;
                half porcelain = 0;
                #if defined(_METALLICSPECGLOSSMAP)
                    // WindupBaker의 16칸 팔레트. 두 LOD와 꾸미기 부품에 동일한 재질을 사용한다.
                    half2 uv = i.face.xy;
                    paint *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                    half4 finish = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv);
                    led = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb * _EmissionColor.rgb;
                    half slot = floor(uv.x * 16.0h);
                    glass = 1.0h - step(.5h, abs(slot - 10.0h));
                    rubber = 1.0h - step(.5h, abs(slot));
                    porcelain = 1.0h - step(.5h, abs(slot - 2.0h));
                    brass = 1.0h - step(.5h, abs(abs(slot - 2.0h) - 1.0h));
                    smoothness *= finish.a;
                    metal = max(finish.r * (1.0h - glass), brass * .53h);
                #endif

                #if defined(UNITY_COLORSPACE_GAMMA)
                    paint = SRGBToLinear(paint);
                    led = SRGBToLinear(led);
                #endif
                half3 sky = saturate(SampleSH(half3(0,1,0)));
                half3 ground = saturate(SampleSH(half3(0,-1,0)));
                // 환경의 색을 남기되 역광이나 야간에도 플레이어 색 구분을 유지한다.
                half3 dome = lerp(half3(.62h,.8h,1), sky, .39h);
                half3 floorTint = lerp(half3(.95h,.64h,.49h), ground, .54h);
                half top = saturate(n.y * .5h + .5h);
                half3 indirect = lerp(floorTint * .36h, dome * .82h, top);
                half3 direct = key.color * (key.shadowAttenuation * key.distanceAttenuation);
                half nl = dot(n, key.direction);
                half nv = saturate(dot(n, v));
                half diffuse = saturate((nl + .24h) / 1.24h);
                half3 viewN = TransformWorldToViewDir(n);
                half side = saturate(dot(viewN, half3(-.75h,.58h,.32h)));
                half3 irradiance = .23h + indirect + diffuse * direct + i.fillAndFog.rgb * .31h;
                irradiance += half3(.28h,.24h,.17h) * side;
                #if !defined(_METALLICSPECGLOSSMAP)
                    // 머리를 돌려도 턱과 하부 캡은 외피에 붙어 있어야 한다.
                    half helmet = step(1.5h, i.shell.x);
                    half latitude = i.shell.x - 3.0h;
                    half join = latitude + .41h + .16h * i.shell.y;
                    half chin = lerp(smoothstep(-.24h,-.085h,i.face.w), 1.0h - smoothstep(-.98h,-.53h,latitude), helmet);
                    irradiance *= 1.0h - .26h * chin;
                    half lip = helmet * (1.0h - smoothstep(-.18h,.018h,join));
                    irradiance *= lerp(half3(1,1,1), half3(.74h,.73h,.91h), lip);
                    smoothness -= .14h * lip;
                    // 작업복의 허리 감싸개. 몸통 앞 교체용 배지와 겹치지 않게 가장자리를 낮춘다.
                    half2 local = i.shell.zw;
                    half waist = local.y + .412h - .56h * local.x * local.x;
                    half hem = (1.0h - helmet) * (1.0h - smoothstep(-.012h,.01h,waist));
                    irradiance *= lerp(half3(1,1,1), half3(.39h,.49h,.7h), hem);
                    smoothness -= .11h * hem;
                #endif
                // 밝은 면, 반그늘, 깊은 그늘의 경계를 완만하게 둔다. 화면 아래를 향한
                // 면만 더 차갑게 칠해 역광의 로봇과 어두운 색 작업복도 구분되게 한다.
                half lightBand = smoothstep(-.24h, .36h, nl) * key.shadowAttenuation;
                half shadowBand = smoothstep(.09h, .45h, top + .27h * lightBand);
                half3 halfTone = lerp(half3(.89h,.9h,1.04h), half3(1.04h,1.02h,.97h), lightBand);
                irradiance *= halfTone * lerp(half3(.75h,.79h,.94h), half3(1,1,1), shadowBand);
                half3 diffusePaint = paint * irradiance;
                half3 r = reflect(-v, n);
                half horizon = smoothstep(-.14h,.28h,r.y);
                half3 room = lerp(floorTint * .34h, dome, horizon);
                half ribbon = 1.0h - smoothstep(.012h,.22h - .13h * smoothness, abs(r.y - .52h));
                // 황동에는 바닥과 천장 사이의 짙은 반사띠를 남긴다. 손잡이가 돌면
                // 띠가 따라 흐르도록 화면 좌표나 프레임 수 대신 반사 방향으로 계산한다.
                half horizonLine = 1.0h - smoothstep(.016h, .28h, abs(r.y + .05h));
                half3 alloy = paint * (room + .62h * diffuse * direct + .3h);
                alloy *= 1.0h - brass * .52h * horizonLine;
                half3 base = lerp(diffusePaint, alloy, metal);
                half3 specularTint = lerp(half3(1,1,1), paint, metal);
                half3 h = SafeNormalize(v + key.direction);
                half glint = pow(saturate(dot(n, h)), 17.0h + 138.0h * smoothness * smoothness);
                half coat = smoothstep(.23h,.69h,smoothness);
                half edge = 1.0h - nv;
                half fresnel = .035h + .965h * edge * edge * edge * edge * edge;
                // 표면을 바라보는 각도에 따라 바탕색의 몫을 줄이고 도막 반사를 더한다.
                half film = fresnel * (.26h + coat * .42h) * (1.0h - .78h * rubber);
                half3 color = lerp(base, room * specularTint, film);
                color += specularTint * direct * glint * saturate(nl * 5.0h) *
                    (.12h + .62h * coat) * (1.0h - .87h * rubber);
                #if defined(_METALLICSPECGLOSSMAP)
                    // 모자와 유니폼에는 몸체보다 작은 반사판을 쓴다. 눈과 금속, 바이저는 각자 반사를 유지한다.
                    half fabric = saturate(1.0h - glass - brass - rubber - step(.5h, max(led.r, max(led.g, led.b))));
                    half2 swatch = viewN.xy - .33h * TransformWorldToViewDir(v).xy - half2(-.34h,.58h);
                    swatch.y += .6h * swatch.x * swatch.x - .28h * swatch.x;
                    swatch *= half2(2.9h,6.2h);
                    half varnish = 1.0h - smoothstep(.09h,1.3h,dot(swatch,swatch));
                    color += half3(1,.96h,.91h) * fabric * varnish * (.05h + .105h * coat) * smoothstep(.12h,.55h,nv);
                    color += ribbon * (.012h + .055h * coat + .44h * brass) * (1.0h - glass - rubber) *
                        lerp(specularTint, half3(1,.9h,.6h), brass) * smoothstep(.08h,.38h,n.y);
                    // 장갑과 신발에는 넓고 약한 반사를 주고 그늘에는 푸른 회광을 둔다.
                    color += porcelain * (.13h * varnish * half3(1,.98h,.88h) + .095h * (1.0h - top) * dome);
                #else
                    // 둥근 도막 위에 큰 반사판 하나를 비춘다. 카메라 가장자리에서도
                    // 입사각에 따라 움직이도록 화면 UV 대신 시선과 표면 법선을 사용한다.
                    half2 panel = viewN.xy - .42h * TransformWorldToViewDir(v).xy - half2(-.35h, .56h);
                    panel.y += .51h * panel.x * panel.x - .31h * panel.x;
                    panel *= half2(2.55h, 5.75h);
                    half d = dot(panel, panel);
                    half box = 1.0h - smoothstep(.15h, 1.26h, d);
                    half halo = saturate(1.0h - .125h * d);
                    half facing = smoothstep(.14h, .57h, nv);
                    half core = 1.0h - smoothstep(.035h,.37h,d);
                    color += half3(1, .95h, .89h) * facing * (.22h * box + .27h * core + .064h * halo * halo);
                    // 상단은 맑은 도막, 하단은 사출 캡이다. 얇은 이음새와 립은
                    // 한 픽셀보다 작아지면 함께 줄여 달리는 원격 주자의 깜박임을 막는다.
                    half footprint = max(.001h, fwidth(join));
                    half detail = helmet * facing * (1.0h - smoothstep(.055h,.185h,footprint));
                    half width = .031h + .48h * footprint;
                    half seam = 1.0h - smoothstep(.006h,width,abs(join));
                    half bevel = 1.0h - smoothstep(.006h,width,abs(join - .042h));
                    // 추적 시점에 보이는 뒤통수 환기구. 스키닝 전 좌표라 고개를 숙여도 미끄러지지 않는다.
                    // 세 슬롯과 허리 이음매은 한 픽셀 안에 들어오기 전에 감쇠시킨다.
                    half aa = max(.001h, .5h * (fwidth(local.x) + fwidth(local.y)));
                    half read = facing * (1.0h - smoothstep(.019h,.055h,aa));
                    half belt = (1.0h - helmet) * (1.0h - smoothstep(.002h,.010h + aa,abs(waist - .011h)));
                    color += read * belt * .21h * dome;
                    half dx = abs(local.x);
                    half2 hole = half2(min(dx,abs(dx-.091h)), max(0,abs(local.y-.339h) - .043h + .12h*dx));
                    half dist = length(hole);
                    half vent = helmet * read * (1.0h - smoothstep(-.89h,-.76h,i.shell.y));
                    half groove = 1.0h - smoothstep(.022h-aa,.03h+aa,dist);
                    half bevelLight = 1.0h - smoothstep(.028h-aa,.039h+aa,dist);
                    color += .15h * dome * vent * (bevelLight - groove) * step(local.y,.339h);
                    color = lerp(color,half3(.007h,.013h,.035h),vent * groove * .86h);
                    color *= 1.0h - .37h * detail * seam;
                    color += (.064h + .12h * side) * detail * bevel * lerp(dome, paint, .4h);
                    half shoulder = smoothstep(.51h,.96h,viewN.x) * smoothstep(-.13h,.48h,viewN.y);
                    color += dome * shoulder * (.27h + .18h * coat) * facing;
                    // 옆면의 차가운 빛과 밑면의 회광이 역광에서도 몸통을 분리한다.
                    half bounce = saturate(-viewN.y) * (1.0h - top);
                    color += half3(.072h,.044h,.064h) * bounce * bounce;
                #endif
                // 고무 이음매·밑창은 흐린 반사만 남기고 광택 도막과 구분한다.
                color += rubber * (.042h * side * side + .026h * top) * dome;
                // 곡면 외곽부의 차가운 역광과 반대편의 넓은 반사판으로 실루엣을 분리한다.
                half kicker = saturate(dot(viewN, half3(.92h,.39h,0)));
                color += dome * kicker * kicker * edge * (.19h + .26h * coat - .14h * rubber);
                // 유리의 아래 가장자리에서 지면 빛이 돌아온다. 표정이 놓이는 중앙부는 어둡게 유지한다.
                half underGlass = 1.0h - smoothstep(-.258h,-.155h,i.face.w - .31h * i.face.z * i.face.z);
                color += glass * (GlassReflection(i.face.zw, r) * .54h + .065h * smoothstep(.04h,.24h,i.face.w)) * dome;
                color += glass * underGlass * half3(.012h,.054h,.092h);
                // Blender에서 구운 틈새는 LED 발광에 영향을 주지 않는다. UV4가 없는 기존 부품의 값은 0이다.
                color *= 1.0h - i.cavity * half3(.46h,.42h,.35h);
                color = HallBounce(i.world, n, r, smoothness * (1.0h - glass) * (1.0h - .85h * rubber), color);
                color += led * .92h;
                // 밝은 실외와 전시대의 조명이 겹쳐도 가장 밝은 채널부터 부드럽게 압축한다.
                half3 excess = max(0, color - .78h);
                color = min(.78h, color) + excess / (1.0h + excess * 4.55h);
                #if defined(UNITY_COLORSPACE_GAMMA)
                    color = LinearToSRGB(color);
                #endif
                return half4(MixFog(color, i.fillAndFog.w), 1.0h);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
