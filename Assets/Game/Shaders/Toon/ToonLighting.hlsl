// ToonLighting.hlsl
// Toon ("cel") lighting for URP, used from a Shader Graph Custom Function node.
//
// Shader Graph cannot replace URP's lighting model, so the graph is an Unlit graph
// and this file does the lighting itself: it reads the main light, its shadows and
// the extra (point/spot) lights, then turns the smooth light values into hard bands.
//
// Custom Function node setup: Type = File, Source = this file, Name = ToonLighting
// (Shader Graph adds the _float suffix itself).

#ifndef TOON_LIGHTING_INCLUDED
#define TOON_LIGHTING_INCLUDED

// The node preview in the graph editor has no lights or shadows, so the URP
// lighting library is only included in the real shader.
#ifndef SHADERGRAPH_PREVIEW
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#endif

// Turns a smooth 0..1 value into a hard step. Smoothness is how soft the edge is:
// 0 gives a razor-sharp edge, 0.05 a slightly soft one (less aliasing on phones).
float ToonStep(float value, float threshold, float smoothness)
{
    return smoothstep(threshold - smoothness, threshold + smoothness, value);
}

void ToonLighting_float(
    float3 PositionWS,      // Position node, World space
    float3 NormalWS,        // Normal Vector node, World space
    float3 ViewDirWS,       // View Direction node, World space
    float2 ScreenUV,        // Screen Position node, Default mode (needed by Forward+)
    float3 BaseColor,       // albedo / texture color
    float3 ShadowColor,     // color of the dark band (Wind Waker uses a cool blue-purple, never black)
    float  RampThreshold,   // where light turns into shadow, around 0
    float  RampSmoothness,  // softness of that edge
    float3 RimColor,        // color of the bright rim on the lit side
    float  RimAmount,       // 0 = no rim, 1 = rim covers everything
    out float3 Color)
{
    float3 normal  = normalize(NormalWS);
    float3 viewDir = normalize(ViewDirWS);

#ifdef SHADERGRAPH_PREVIEW
    // Fake light so the node preview is readable.
    float3 lightDir   = normalize(float3(0.5, 0.5, -0.5));
    float3 lightColor = 1.0;
    float  shadow     = 1.0;
#else
    // Main (directional) light, with its shadow already looked up from the shadow map.
    float4 shadowCoord = TransformWorldToShadowCoord(PositionWS);
    Light mainLight    = GetMainLight(shadowCoord);
    float3 lightDir    = mainLight.direction;
    float3 lightColor  = mainLight.color;
    float  shadow      = mainLight.shadowAttenuation;
#endif

    // 1. Main light: N.L says how much a surface faces the light. Multiplying by the
    //    shadow makes cast shadows land in the same dark band as the unlit side,
    //    which is what gives the flat, cartoon look.
    float mainBand = ToonStep(dot(normal, lightDir) * shadow, RampThreshold, RampSmoothness);
    float3 lighting = lerp(ShadowColor, lightColor, mainBand);

#ifndef SHADERGRAPH_PREVIEW
    // 2. Extra point and spot lights, each one also stepped into a hard band.
    //    LIGHT_LOOP_BEGIN works for both Forward (Mobile renderer) and Forward+
    //    (PC renderer); in Forward+ it reads the variable named inputData.
    InputData inputData = (InputData)0;
    inputData.positionWS = PositionWS;
    inputData.normalizedScreenSpaceUV = ScreenUV;

    uint lightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lightCount)
        Light light = GetAdditionalLight(lightIndex, PositionWS, half4(1, 1, 1, 1));
        float attenuation = light.distanceAttenuation * light.shadowAttenuation;
        // The distance falloff gets its own step, so the light makes a hard-edged pool
        // that ends well inside its range. Stepping right at the range edge shows the
        // square tiles Forward+ uses to sort lights.
        float reach = ToonStep(attenuation, 0.15, RampSmoothness);
        float band = ToonStep(dot(normal, light.direction), RampThreshold, RampSmoothness) * reach;
        lighting += light.color * band;
    LIGHT_LOOP_END
#endif

    // 3. Rim light: surfaces seen edge-on (normal at 90 degrees to the view) get a
    //    bright outline glow, but only on the lit side.
    float rimFactor = 1.0 - saturate(dot(viewDir, normal));
    float rim = ToonStep(rimFactor, 1.0 - RimAmount, 0.01) * mainBand;

    Color = BaseColor * lighting + RimColor * rim;
}

#endif // TOON_LIGHTING_INCLUDED
