// --------------------------------------------------------------------------------------------------------------
// Making a tile layer's glow halo when a level is set up (Tile_Glow), not drawn during play.
//
// Pass 0: the layer's tiles as a silhouette (the alpha squared, as the glow buffer held it).
// Pass 1: the halo of that silhouette, after Thrusters 2's Sprites/Outline Glow: rings of samples, each ring
//         fainter, kept only outside the layer's own pixels.
// --------------------------------------------------------------------------------------------------------------

Shader "Hidden/Iridium/Tile Glow Bake"
{
	Properties
	{
		_MainTex ( "Texture", 2D ) = "black" {}
	}

	SubShader
	{
		ZTest  Always
		ZWrite Off
		Cull   Off
		Blend  Off

		Pass
		{
			Name "Silhouette"

			HLSLPROGRAM
			#pragma vertex   Bake_VertexShader
			#pragma fragment Silhouette_PixelShader

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			Texture2D    _MainTex;
			SamplerState sampler_trilinear_clamp;

			struct Attributes     { float3 position : POSITION;    float4 rgba : COLOR;  float2 uv : TEXCOORD0; };
			struct PixelInputType { float4 position : SV_POSITION; float4 rgba : COLOR0; float2 uv : TEXCOORD0; };

			PixelInputType Bake_VertexShader( Attributes input )
			{
				PixelInputType output;

				output.position = TransformObjectToHClip( input.position );
				output.rgba     = input.rgba;
				output.uv       = input.uv;

				return( output );
			}

			float4 Silhouette_PixelShader( PixelInputType input ) : SV_TARGET
			{
				float a = _MainTex.Sample( sampler_trilinear_clamp, input.uv ).a * input.rgba.a;

				return( (a * a).xxxx );
			}
			ENDHLSL
		}

		Pass
		{
			Name "Halo"

			HLSLPROGRAM
			#pragma vertex   Bake_VertexShader
			#pragma fragment Halo_PixelShader

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			#define DIRS  12
			#define RINGS 6

			Texture2D    _MainTex;			// the silhouette
			SamplerState sampler_linear_clamp;

			float4 _Map;					// xy scale, zw offset: this texture's uv to the silhouette's
			float4 _Radius;					// xy = the halo's width in silhouette uv, z = softness

			struct Attributes     { float3 position : POSITION;    float2 uv : TEXCOORD0; };
			struct PixelInputType { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

			PixelInputType Bake_VertexShader( Attributes input )
			{
				PixelInputType output;

				output.position = TransformObjectToHClip( input.position );
				output.uv       = (input.uv * _Map.xy) + _Map.zw;

				return( output );
			}

			float Silhouette( float2 uv )
			{
				return( _MainTex.SampleLevel( sampler_linear_clamp, uv, 0 ).r );
			}

			float4 Halo_PixelShader( PixelInputType input ) : SV_TARGET
			{
				float centre = Silhouette( input.uv );
				float glow   = 0.0f;

				[unroll]
				for( int ring=1; ring<=RINGS; ring++ )
				{
					float  t      = ring / (float)RINGS;
					float  weight = 1.0f - (_Radius.z * t);
					float2 radius = _Radius.xy * t;

					[unroll]
					for( int d=0; d<DIRS; d++ )
					{
						float  a   = (d * (6.2831853f / DIRS)) + (ring * 0.26f);		// stagger the rings
						float2 dir = float2( cos( a ), sin( a ) );

						glow = max( glow, Silhouette( input.uv + (dir * radius) ) * weight );
					}
				}

				return( (glow * (1.0f - centre)).xxxx );
			}
			ENDHLSL
		}
	}
}
