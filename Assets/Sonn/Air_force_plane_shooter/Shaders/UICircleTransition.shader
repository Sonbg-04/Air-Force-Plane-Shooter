// Circle transition shader viết theo chuẩn UGUI (không dùng Shader Graph) -> chạy đúng ở cả
// Screen Space - Overlay, Screen Space - Camera và World Space.
// Giữ nguyên các property mà CircleEffect (Easy Transition) đang set: _Cutoff, _Invert, _Smoothness.
Shader "Sonn/UI/CircleTransition"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (0,0,0,1)

        _Cutoff ("Cutoff", Range(0, 1)) = 0
        _Invert ("Invert", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0.001, 1)) = 0.1
        // Tỉ lệ (không phải pixel) để circle luôn tròn. Được UITransition set theo kích thước màn hình.
        _RectSize ("Rect Size (aspect)", Vector) = (1, 1, 0, 0)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Cutoff;
            float _Invert;
            float _Smoothness;
            float4 _RectSize;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // Toạ độ từ tâm, đã bù tỉ lệ để circle tròn.
                float2 aspect = max(_RectSize.xy, 0.0001);
                float2 p = (IN.texcoord - 0.5) * 2.0 * aspect;
                float dist = length(p);

                // _Cutoff 0..1 => bán kính phủ từ 0 tới hết góc màn hình (kể cả viền mờ).
                float maxDist = length(aspect);
                float s = _Smoothness;
                float radius = _Cutoff * (maxDist + s);

                // Invert = 0: phần NGOÀI circle hiện; Invert = 1: phần TRONG circle hiện.
                float outside = smoothstep(radius - s, radius, dist);
                float mask = lerp(outside, 1.0 - outside, _Invert);

                fixed4 col = tex2D(_MainTex, IN.texcoord) * IN.color;
                col.a *= mask;
                clip(col.a - 0.001);
                return col;
            }
            ENDCG
        }
    }
}
