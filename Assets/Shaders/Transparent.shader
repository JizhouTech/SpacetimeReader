Shader "UI/Transparent"
{
    Properties
    {
        _BackgroundTex("Background Texture", 2D) = "white" {}
    }
    
    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
        }
        
        LOD 100
        
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            
            #include "UnityCG.cginc"
            
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };
            
            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float4 screenPos : TEXCOORD1;  // 新增：屏幕位置
            };
            
            sampler2D _BackgroundTex;
            
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.screenPos = ComputeScreenPos(o.vertex);  // 计算屏幕位置
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {
                float2 screenUV = i.screenPos.xy / i.screenPos.w; // 使用屏幕UV，避免平面拉伸影响
				// i.uv = 1.0 - i.uv; // 修复上下左右颠倒，如果使用屏幕UV则没有这个问题
                fixed4 col = tex2D(_BackgroundTex, screenUV);
                return col;
            }
            ENDCG
        }
    }
    
    FallBack "Unlit/Texture"
}