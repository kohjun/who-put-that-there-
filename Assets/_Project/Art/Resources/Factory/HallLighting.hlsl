#ifndef WPTT_HALL_LIGHTING_INCLUDED
#define WPTT_HALL_LIGHTING_INCLUDED
float4x4 _WpttHallFromWorld;
half4 _WpttHallFill;

// 부드럽게 열린 양쪽 문과 상부 채광창을 근사한다. 새 샘플러나 화면 공간 반사를 쓰지 않는다.
// 좌표와 반사 방향을 같은 건물 기준으로 바꿔 시점이 움직여도 광원이 주자를 따라오지 않는다.
half3 HallBounce(float3 world, half3 normal, half3 reflection, half polish, half3 color)
{
    UNITY_BRANCH if (_WpttHallFill.w > 0)
    {
        float4 floorSpace = mul(_WpttHallFromWorld, float4(world, 1));
        float3 p = float3(floorSpace.x, max(floorSpace.y, floorSpace.w), floorSpace.z);
        float edge = max(max(abs(p.x),abs(p.z)), abs(p.y - .44) * 1.6);
        UNITY_BRANCH if (edge < 1.1)
        {
            half amount = 1.0h - smoothstep(.72h, 1.1h, (half)edge);
            half roof = saturate(normal.y);
            half wall = saturate(1.0h - abs(normal.y));
            half3 tint = _WpttHallFill.rgb;
            half3 indirect = tint * (.035h + .085h * wall) + half3(.014h,.02h,.04h);
            half3 lit = color * (half3(.72h,.76h,.87h) + indirect);
            // 천장 유리창의 넓은 하이라이트만 비친다. 바닥 위에 줄무늬를 투영하지 않는다.
            half paneLight = 0;
            UNITY_BRANCH if (_WpttHallFill.w > .75h)
            {
                float4 ray = mul(_WpttHallFromWorld, float4(reflection, 0));
                ray.y = floorSpace.w > floorSpace.y ? ray.w : ray.y;
                float2 pane = p.xz + ray.xz * (1 - p.y) / max(.025, ray.y);
                half radius = (half)max(abs(pane.x) * 2.8, abs(pane.y) * 1.36);
                half blur = lerp(.76h,.15h,polish);
                paneLight = (1.0h - smoothstep(1.0h - blur, 1.0h + blur, radius)) * saturate(reflection.y * 3.0h);
            }
            lit += (1.0h - saturate(color)) * (.038h * roof * tint + (.11h + .15h * tint) * polish * paneLight);
            color = lerp(color, lit, amount);
        }
    }
    return color;
}
#endif
