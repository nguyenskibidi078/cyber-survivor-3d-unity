Shader "CyberSurvivor/CyberLit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _EmissionColor ("Emission Color", Color) = (0,0,0,0)
        _Smoothness ("Smoothness", Range(0,1)) = 0.5
        _Glossiness ("Glossiness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Back
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _BaseColor;
            fixed4 _EmissionColor;
            float _Smoothness;
            float _Glossiness;
            float _Metallic;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            float3 SafeNormalize(float3 v, float3 fallback)
            {
                float lenSq = dot(v, v);
                if (lenSq > 0.0001)
                {
                    return v * rsqrt(lenSq);
                }
                return fallback;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                o.worldPos = wp.xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = SafeNormalize(i.worldNormal, float3(0.0, 1.0, 0.0));
                float3 V = SafeNormalize(_WorldSpaceCameraPos - i.worldPos, float3(0.0, 1.0, 0.0));

                float3 albedo = _Color.rgb;

                // Dual directional sci-fi lights (matching ArenaBuilder aesthetic)
                float3 keyDir = SafeNormalize(float3(0.42, 0.78, -0.46), float3(0.0, 1.0, 0.0));
                float3 fillDir = SafeNormalize(float3(-0.52, 0.44, 0.73), float3(0.0, 1.0, 0.0));

                float keyDiff = max(0.0, dot(N, keyDir));
                float fillDiff = max(0.0, dot(N, fillDir));

                // Hemisphere ambient
                float hemi = saturate(N.y * 0.5 + 0.5);
                float3 ambient = lerp(float3(0.07, 0.09, 0.16), float3(0.24, 0.30, 0.45), hemi);

                // Blinn-Phong specular highlight driven by glossiness
                float rough = max(_Glossiness, _Smoothness);
                float specPower = lerp(8.0, 64.0, saturate(rough));
                float3 H = SafeNormalize(keyDir + V, keyDir);
                float spec = pow(max(0.0, dot(N, H)), specPower) * lerp(0.18, 0.75, saturate(rough));
                float3 specColor = lerp(float3(0.85, 0.92, 1.0), albedo, saturate(_Metallic) * 0.65);

                // Subtle Fresnel cyan rim for crisp silhouette readability in top-down view
                float ndotv = saturate(dot(N, V));
                float rim = pow(1.0 - ndotv, 3.0) * 0.32;
                float3 rimColor = float3(0.20, 0.78, 1.0) * rim;

                float3 keyLight = float3(0.88, 0.94, 1.0) * (keyDiff * 0.95);
                float3 fillLight = float3(0.55, 0.34, 0.96) * (fillDiff * 0.48);

                float3 lit = albedo * (ambient + keyLight + fillLight) + specColor * spec + rimColor;
                float3 color = lit + _EmissionColor.rgb;

                // Exponential distance fog matching camera clear color (#090C16)
                float dist = length(_WorldSpaceCameraPos - i.worldPos);
                float fogFactor = saturate(exp(-dist * 0.0115));
                float3 fogColor = float3(0.035, 0.047, 0.086);
                color = lerp(fogColor, color, fogFactor);

                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
