// Outline.shader
// "Inverted hull" outline for URP. Add it as a SECOND material on a MeshRenderer:
// the mesh is drawn a second time, pushed outward along its normals, with its front
// faces culled. Only the back faces that stick out past the real mesh stay visible,
// and they form the outline.
Shader "Louna/Outline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.08, 0.06, 0.12, 1)
        _OutlineWidth ("Outline Width (pixels)", Range(0, 10)) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Outline"
            // SRPDefaultUnlit is a pass URP draws in its opaque pass, next to the
            // object's normal (UniversalForward) pass, so no Renderer Feature is needed.
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front   // keep only the inside (back faces) of the inflated mesh
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Material properties in the UnityPerMaterial buffer keep the shader
            // compatible with the SRP Batcher (fewer CPU draw-call costs on mobile).
            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(input.normalOS);
                float2 normalCS   = TransformWorldToHClipDir(normalWS).xy;

                // Direction of the normal on screen (safe when the normal points
                // straight at the camera and has no screen-space length).
                float2 direction = normalCS * rsqrt(max(dot(normalCS, normalCS), 1e-8));

                // Clip space spans 2 units across the screen, so one pixel is
                // 2 / screen size. Multiplying by w cancels the perspective divide,
                // which keeps the outline the same pixel width at any distance.
                float2 offset = direction * _OutlineWidth * 2.0 / _ScreenParams.xy;
                positionCS.xy += offset * positionCS.w;

                output.positionCS = positionCS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
