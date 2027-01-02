#ifndef WPTT_FACTORY_LIGHT_INCLUDED
#define WPTT_FACTORY_LIGHT_INCLUDED

// 도료와 건물의 광량 기준을 맞춘다. 밝은 쪽만 완만하게 말고 투영 그림자는 그 뒤에 적용한다.
half3 FactoryTone(half3 n, Light sun, out half light)
{
    half key = dot(sun.color, half3(.25h,.62h,.13h));
    half wrapped = smoothstep(-.50h, 1.05h, dot(n, sun.direction));
    half energy = wrapped * key * 1.95h;
    half shoulder = max(0.0h, energy - .76h);
    light = (min(.76h, energy) + .24h * shoulder / (.24h + shoulder))
        * sun.shadowAttenuation * sun.distanceAttenuation;
    half3 tint = clamp(sun.color / max(key, .01h), .74h, 1.25h);
    half3 sky = saturate(SampleSH(half3(0,1,0)));
    half3 fill = lerp(half3(.56h,.46h,.70h), half3(.73h,.72h,.88h), saturate(n.y * .66h + .34h));
    fill *= .91h + .24h * sky;
    half3 tone = lerp(fill, half3(1.075h,1.055h,1.01h) * lerp(1.0h, tint, .30h), light);
    #if !defined(UNITY_COLORSPACE_GAMMA)
        tone *= tone;
    #endif
    return tone;
}
#endif
