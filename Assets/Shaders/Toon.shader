// MODIFIKASI: Toon / cel shading untuk Built-in Render Pipeline.
// - Pencahayaan dibagi menjadi beberapa "band" (bukan gradasi halus)
// - Specular highlight bertepi tajam
// - Rim light di tepi objek
// - Outline hitam (inverted hull)
// - Menerima & memberi bayangan
Shader "RollABall/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}

        [Header(Cel Shading)]
        _ShadowColor ("Shadow Tint", Color) = (0.45, 0.45, 0.6, 1)
        _Steps ("Light Bands", Range(1, 5)) = 2
        _Ambient ("Ambient Strength", Range(0, 1)) = 0.35

        [Header(Specular)]
        _Glossiness ("Specular Strength", Range(0, 1)) = 0.5
        _SpecSize ("Specular Size", Range(1, 64)) = 24

        [Header(Rim)]
        _RimColor ("Rim Color", Color) = (1,1,1,1)
        _RimAmount ("Rim Amount", Range(0, 1)) = 0.75
        _RimThreshold ("Rim Threshold", Range(0, 1)) = 0.1

        [Header(Outline)]
        _OutlineColor ("Outline Color", Color) = (0.05, 0.05, 0.08, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.2)) = 0.07
        [Toggle] _OutlineBox ("Box Outline (untuk kubus)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        // ---------- Pass 1: cel shading ----------
        Pass
        {
            Name "TOON"
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _ShadowColor;
            float _Steps;
            float _Ambient;
            float _Glossiness;
            float _SpecSize;
            fixed4 _RimColor;
            float _RimAmount;
            float _RimThreshold;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = WorldSpaceViewDir(v.vertex);
                TRANSFER_SHADOW(o)
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 normal = normalize(i.worldNormal);
                float3 viewDir = normalize(i.viewDir);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);

                // Diffuse dibagi menjadi beberapa band.
                float NdotL = dot(normal, lightDir);
                float shadow = SHADOW_ATTENUATION(i);
                float light = saturate(NdotL) * shadow;
                float banded = floor(light * _Steps + 0.5) / _Steps;
                float3 diffuse = lerp(_ShadowColor.rgb, 1.0, banded) * _LightColor0.rgb;

                // Ambient dari skybox / environment.
                float3 ambient = ShadeSH9(float4(normal, 1)) * _Ambient;

                // Specular bertepi tajam.
                float3 halfVector = normalize(lightDir + viewDir);
                float NdotH = saturate(dot(normal, halfVector));
                float spec = pow(NdotH * banded, _SpecSize * _SpecSize * 0.25);
                spec = smoothstep(0.005, 0.01, spec) * _Glossiness;

                // Rim light di tepi yang terkena cahaya.
                float rimDot = 1 - dot(viewDir, normal);
                float rimIntensity = rimDot * pow(saturate(NdotL), _RimThreshold);
                rimIntensity = smoothstep(_RimAmount - 0.01, _RimAmount + 0.01, rimIntensity);

                fixed4 albedo = tex2D(_MainTex, i.uv) * _Color;
                float3 col = albedo.rgb * (diffuse + ambient)
                           + spec * _LightColor0.rgb
                           + rimIntensity * _RimColor.rgb * 0.5;
                return fixed4(col, 1);
            }
            ENDCG
        }

        // ---------- Pass 2: outline (inverted hull) ----------
        Pass
        {
            Name "OUTLINE"
            Cull Front

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineBox;

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                // Mode normal: dorong vertex searah normal (cocok untuk bola).
                float3 offset = UnityObjectToWorldNormal(v.normal);

                // Mode box: kubus punya normal terpisah per sisi sehingga outline bolong
                // di sudut. Dorong vertex ke arah sudutnya di tiap sumbu objek,
                // hasilnya kotak yang membesar rata -> outline utuh.
                if (_OutlineBox > 0.5)
                {
                    float3 s = sign(v.vertex.xyz);
                    offset = normalize(unity_ObjectToWorld._m00_m10_m20) * s.x
                           + normalize(unity_ObjectToWorld._m01_m11_m21) * s.y
                           + normalize(unity_ObjectToWorld._m02_m12_m22) * s.z;
                }

                // Offset di world space supaya tebal outline tidak terpengaruh scale objek.
                worldPos += offset * _OutlineWidth;
                o.pos = UnityWorldToClipPos(worldPos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }

        // ---------- Pass 3: bayangan ----------
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }

    Fallback "Diffuse"
}
