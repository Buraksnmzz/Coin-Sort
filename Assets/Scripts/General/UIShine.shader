Shader "UI/ShineEffect"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _ShineColor ("Shine Color", Color) = (1,1,1,0.6)
        _ShineWidth ("Shine Width", Range(0.01, 0.5)) = 0.15
        _ShineSpeed ("Shine Speed", Float) = 1.5
        _ShineInterval ("Interval", Float) = 2.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _ShineColor;
            float _ShineWidth;
            float _ShineSpeed;
            float _ShineInterval;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;
                
                // Zaman bazlı döngü ve eğimli çizgi hesabı
                float cycle = fmod(_Time.y * _ShineSpeed, _ShineInterval + 1.5);
                float pos = (IN.texcoord.x + IN.texcoord.y * 0.4) - (cycle - 0.5);
                
                float shine = smoothstep(_ShineWidth, 0.0, abs(pos));
                c.rgb += _ShineColor.rgb * shine * _ShineColor.a * c.a;
                
                return c;
            }
            ENDCG
        }
    }
}
