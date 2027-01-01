#ifndef RANCH_SKY_INCLUDED
#define RANCH_SKY_INCLUDED
// A single seamless sky field in metres. R silhouette, G silver lining, B penumbra.
TEXTURE2D(_RanchSky);
SAMPLER(sampler_RanchSky);
half3 RanchClouds(float2 p)
{
    float2 uv = (p - float2(0.46,0.101)*_Time.y) / float2(36.0,30.0);
    return SAMPLE_TEXTURE2D(_RanchSky,sampler_RanchSky,uv).rgb;
}
half3 CloudLight(half light, half dusk, half night)
{
    half3 c = lerp(half3(0.54,0.73,0.86),half3(1.0,0.985,0.84),light);
    return lerp(lerp(c,half3(1,0.52,0.24),dusk*0.78),half3(0.17,0.24,0.44),night);
}
#endif
