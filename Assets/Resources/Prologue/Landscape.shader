Shader "Dungeon/PrologueLandscape" {
    Properties { [PerRendererData] _MainTex ("Landscape", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            Varyings vert(appdata_full v) {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i):SV_Target {
                float2 d = _MainTex_TexelSize.xy * 4;
                half4 c = tex2D(_MainTex,i.uv);
                half3 around = (tex2D(_MainTex,i.uv + float2(d.x,0)).rgb
                              + tex2D(_MainTex,i.uv - float2(d.x,0)).rgb
                              + tex2D(_MainTex,i.uv + float2(0,d.y)).rgb
                              + tex2D(_MainTex,i.uv - float2(0,d.y)).rgb) * .25;
                c.rgb = saturate(c.rgb + clamp((c.rgb-around)*.75,-.055,.055));
                return c * i.color;
            }
            ENDCG
        }
    }
}
