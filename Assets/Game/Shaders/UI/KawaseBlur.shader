// One pass of a Kawase blur, used by BlurredSnapshot through Graphics.Blit.
//
// Why Kawase: each pass reads only 4 texels (a Gaussian of the same softness needs
// dozens). The blur grows by widening the sample offset each pass, and the bilinear
// filter averages 4 pixels per read for free. Run on a texture already shrunk to
// 1/4 of the screen, a few passes give a soft blur for very little GPU time:
// a good fit for phones.
Shader "Hidden/Louna/KawaseBlur"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Offset ("Offset (texels)", Float) = 0
    }

    SubShader
    {
        // A full-screen copy: no depth, no culling, no blending.
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize; // (1/width, 1/height, width, height), set by Unity
            float _Offset;

            half4 frag (v2f_img i) : SV_Target
            {
                // +0.5 puts each read between 4 texels, so bilinear filtering averages them.
                float2 o = _MainTex_TexelSize.xy * (_Offset + 0.5);

                half4 color = tex2D(_MainTex, i.uv + float2( o.x,  o.y));
                color      += tex2D(_MainTex, i.uv + float2(-o.x,  o.y));
                color      += tex2D(_MainTex, i.uv + float2( o.x, -o.y));
                color      += tex2D(_MainTex, i.uv + float2(-o.x, -o.y));
                return color * 0.25;
            }
            ENDHLSL
        }
    }
}
