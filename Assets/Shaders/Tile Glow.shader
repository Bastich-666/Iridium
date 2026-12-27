// --------------------------------------------------------------------------------------------------------------
// The proximity warning glow of a tile layer: a soft red halo just outside the layer's silhouette, seen within
// half a screen of the player. The halo itself is worked out once when the level is set up (Tile_Glow, Tile Glow
// Bake.shader); this shows it, fading in as the player gets near. Drawn additively.
// --------------------------------------------------------------------------------------------------------------

Shader "Iridium/Tile Glow"
{
	Properties
	{
		_MainTex ( "Halo", 2D ) = "black" {}
		_Colour  ( "Colour", Color ) = (1,0,0,1)
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Pass
		{
			Name "Tile Glow"
			Tags { "LightMode" = "Universal2D" }

			Blend  SrcAlpha One, One One
			ZTest  Always
			ZWrite Off
			Cull   Off

			HLSLPROGRAM
			#pragma vertex   Glow_VertexShader
			#pragma fragment Glow_PixelShader

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			float4 _Colour;
			float4 _GlowPlayer;			// xy = the player's place on the screen (0..1, top left origin)

			Texture2D    _MainTex;
			SamplerState sampler_linear_clamp;

			struct Attributes
			{
				float3 position : POSITION;
				float2 uv       : TEXCOORD0;
			};

			struct PixelInputType
			{
				float4 position : SV_POSITION;
				float2 uv       : TEXCOORD0;
				float2 screen   : TEXCOORD1;
			};

			PixelInputType Glow_VertexShader( Attributes input )
			{
				PixelInputType output;

				output.position = TransformObjectToHClip( input.position );
				output.uv       = input.uv;

				float2 ndc = output.position.xy / output.position.w;

				ndc.y *= _ProjectionParams.x;

				output.screen = float2( (ndc.x * 0.5f) + 0.5f, 0.5f - (ndc.y * 0.5f) );

				return( output );
			}

			float4 Glow_PixelShader( PixelInputType input ) : SV_TARGET
			{
				float r = length( input.screen - _GlowPlayer.xy );

				clip( r > 0.5f ? -1 : 1 );

				float alpha = _MainTex.Sample( sampler_linear_clamp, input.uv ).r * (1.0f - (r * 2.0f));

				return( float4( _Colour.rgb * alpha, alpha ) );
			}
			ENDHLSL
		}
	}
}
