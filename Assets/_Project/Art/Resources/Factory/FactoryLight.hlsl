#ifndef WPTT_FACTORY_LIGHT_INCLUDED
#define WPTT_FACTORY_LIGHT_INCLUDED

// URP 17의 거리 감쇠를 함께 계산한다. 한 인자 오버로드는 마지막 캐스케이드에서
// 그림자가 사라지는 경계를 보간하지 않는다. 이 재질들은 베이크된 그림자 마스크를 쓰지 않는다.
Light FactorySun(float3 world)
{
    return GetMainLight(TransformWorldToShadowCoord(world), world, half4(1,1,1,1));
}

// 수평 상판, 빛을 받는 몰딩, 그늘진 하부가 서로 다른 방향의 환경광을 받는다.
// 셰이더의 조색 기준은 sRGB다. SampleSH의 반환값은 프로젝트의 색 공간이다.
half3 FactoryTone(half3 n, Light sun, out half light)
{
    half key = dot(sun.color, half3(.25h,.62h,.13h));
    half wrapped = smoothstep(-.44h, 1.00h, dot(n, sun.direction));
    half energy = wrapped * key * 1.95h;
    half shoulder = max(0.0h, energy - .76h);
    light = (min(.76h, energy) + .24h * shoulder / (.24h + shoulder))
        * sun.shadowAttenuation * sun.distanceAttenuation;
    half3 tint = clamp(sun.color / max(key, .01h), .74h, 1.25h);
    half3 bounce = saturate(SampleSH(n));
    #if !defined(UNITY_COLORSPACE_GAMMA)
        bounce = LinearToSRGB(bounce);
    #endif
    half upper = smoothstep(-.76h, .92h, n.y);
    half3 fill = lerp(half3(.48h,.38h,.61h), half3(.65h,.69h,.84h), upper);
    // 바닥에서 올라오는 색은 아래를 보는 면에만 짙게 남긴다.
    fill *= .84h + (.44h - .14h * upper) * bounce;
    half3 lit = half3(1.065h,1.05h,1.015h) * lerp(1.0h, tint, .38h);
    half3 tone = lerp(fill, lit, light);
    #if !defined(UNITY_COLORSPACE_GAMMA)
        tone = SRGBToLinear(tone);
    #endif
    return tone;
}
#endif
