// Shades a mesh in greys. The overlay's own color tints it afterwards, so HUD colors and highlights keep working.
Shader "Hidden/EVRC/HolographicMesh"
{
	SubShader
	{
		// Depth hides the far side of the mesh, so both sides of each face can be drawn
		Cull Off ZWrite On ZTest LEqual Blend Off

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			#include "UnityCG.cginc"

			float3 _EyePosition;

			struct v2f
			{
				float4 pos : SV_POSITION;
				float3 normal : TEXCOORD0;
				float3 worldPos : TEXCOORD1;
			};

			v2f vert (appdata_base v)
			{
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.normal = UnityObjectToWorldNormal(v.normal);
				o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target
			{
				float3 n = normalize(i.normal);
				float3 toEye = normalize(_EyePosition - i.worldPos);

				// Bright, solid edges with a dimmer, see-through middle, lit softly from above
				float edge = pow(1 - abs(dot(n, toEye)), 2);
				float light = saturate(dot(n, normalize(float3(0.3, 1, -0.4))));
				float shade = saturate(0.2 + 0.35 * light + 0.8 * edge);
				float alpha = lerp(0.65, 1, edge);

				return fixed4(shade, shade, shade, alpha);
			}
			ENDCG
		}
	}
}
