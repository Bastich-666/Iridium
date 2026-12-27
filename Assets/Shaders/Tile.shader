// --------------------------------------------------------------------------------------------------------------
// A level's tile layers (their TilemapRenderers), with the heat distortion of the layers that have it.
//
// Two materials (Assets/Materials/Tiles): alpha layers write depth, which the objects' shadows are cast onto
// (the original's reverse Z draw), and additive layers leave it alone. The heat distortion is the original
// sprite heat.ps, moving the sample about in the tile sheet; its values are set on each layer's renderer
// (Level_Tile_Layer). The light of nearby blasts and the scorch marks are applied here too.
// --------------------------------------------------------------------------------------------------------------

Shader "Iridium/Tile"
{
	Properties
	{
		_MainTex   ( "Texture", 2D ) = "black" {}
		_SrcBlend  ( "Src Blend", Float ) = 5
		_DstBlend  ( "Dst Blend", Float ) = 10
		_SrcBlendA ( "Src Blend Alpha", Float ) = 5
		_DstBlendA ( "Dst Blend Alpha", Float ) = 10
		_ZTest     ( "Z Test", Float ) = 4
		_ZWrite    ( "Z Write", Float ) = 1
		_Heat      ( "Heat distortion", Float ) = 0
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Pass
		{
			Name "Tile"
			Tags { "LightMode" = "Universal2D" }

			Blend  [_SrcBlend] [_DstBlend], [_SrcBlendA] [_DstBlendA]
			ZTest  [_ZTest]
			ZWrite [_ZWrite]
			Cull   Off

			HLSLPROGRAM
			#pragma vertex   Tile_VertexShader
			#pragma fragment Tile_PixelShader

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			float  _DstBlend;
			float4 _OutputSize;			// x, y = output size in pixels

			float  _Heat;				// 1 = this layer distorts
			float4 _HeatMap;			// xy scale, zw offset from Tilemap units to the original's section pixels
			float4 _HeatFreq;			// freq1.xy, freq2.xy
			float4 _HeatSpeedAmp;		// speed1, speed2, amp1, amp2
			float  _HeatSize;
			float  _HeatTime;

			// Enhancement: the light of nearby explosions (Effect_Looks.Flash)
			#define BLASTS 8
			float4 _Blasts[ BLASTS ];	// x, y = screen pixels, z = radius in pixels, w = strength
			int    _BlastCount;

			// Enhancement: scorch marks on the tile layers (Effect_Scorch)
			#define SCORCHES 32
			float4 _Scorches[ SCORCHES ];		// world x, y, z, radius
			float4 _ScorchStates[ SCORCHES ];	// x = strength, y = ember
			int    _ScorchCount;

			Texture2D    _MainTex;
			SamplerState sampler_trilinear_clamp;

			struct Attributes
			{
				float3 position : POSITION;
				float4 rgba     : COLOR;
				float2 uv       : TEXCOORD0;
			};

			struct PixelInputType
			{
				float4 position : SV_POSITION;
				float4 rgba     : COLOR0;
				float2 uv       : TEXCOORD0;
				float2 section  : TEXCOORD1;	// heat: the original's vertex position
				float2 pixel    : TEXCOORD2;	// screen pixels, top left origin
				float3 wpos     : TEXCOORD3;
			};

			// ==================================================================================================
			PixelInputType Tile_VertexShader( Attributes input )
			{
				PixelInputType output;

				float3 world = TransformObjectToWorld( input.position );

				output.position = TransformWorldToHClip( world );
				output.wpos     = world;
				output.rgba     = input.rgba;
				output.uv       = input.uv;
				output.section  = (input.position.xy * _HeatMap.xy) + _HeatMap.zw;

				float2 ndc = output.position.xy / output.position.w;

				ndc.y *= _ProjectionParams.x;

				float2 j = ndc * (_OutputSize.xy * 0.5f);

				output.pixel = float2( j.x + (_OutputSize.x * 0.5f), (_OutputSize.y * 0.5f) - j.y );

				return( output );
			}

			// ==================================================================================================
			// sprite heat.ps. It worked in texture coordinates with v down.
			float2 Heated( float2 uv, float2 section )
			{
				float2 v1 = _HeatFreq.xy, v2 = _HeatFreq.zw, v3 = _HeatSpeedAmp.xy, v4 = _HeatSpeedAmp.zw;
				float  time = _HeatTime;
				float2 dis1, dis2, blend;

				dis1.x = sin( ((v3.x * time) * v1.x) + ((section.y - 0.5f) * v1.y) ) * v4.x;
				dis1.y = sin( ((v3.x * time) * v1.x) + ((section.x - 0.5f) * v1.y) ) * v4.x;

				dis2.x = sin( ((v3.y * time) * v2.x) + ((section.y - 0.5f) * v2.y) ) * v4.y;
				dis2.y = sin( ((v3.y * time) * v2.x) + ((section.x - 0.5f) * v2.y) ) * v4.y;

				blend = (dis1 + dis2) * _HeatSize;

				return( float2( uv.x + blend.x, uv.y - blend.y ) );
			}

			// ==================================================================================================
			// Scorch marks: rock only, at the depth of what blew up
			float Hash( float2 p )
			{
				return( frac( sin( dot( p, float2( 127.1f, 311.7f ) ) ) * 43758.5453f ) );
			}

			// Smooth random blotches, 0..1, with no direction to them
			float Blotch( float2 p )
			{
				float2 i = floor( p ), f = frac( p );

				f = f * f * (3.0f - (2.0f * f));

				return( lerp( lerp( Hash( i ),                          Hash( i + float2( 1.0f, 0.0f ) ), f.x ),
				              lerp( Hash( i + float2( 0.0f, 1.0f ) ),   Hash( i + float2( 1.0f, 1.0f ) ), f.x ), f.y ) );
			}

			float4 Scorched( float4 colour, float3 wpos )
			{
				float soot = 0.0f, ember = 0.0f;

				for( int i=0; i<_ScorchCount; i++ )
				{
					float2 d = wpos.xy - _Scorches[ i ].xy;
					float  r = length( d ) / _Scorches[ i ].w;

					if( (r >= 1.4f) || (abs( wpos.z - _Scorches[ i ].z ) > 0.25f) )
						continue;

					// A ragged edge, different for each mark
					float a    = atan2( d.y, d.x );
					float seed = _Scorches[ i ].x * 7.3f;

					r *= 1.0f + (0.18f * sin( (a * 5.0f) + seed )) + (0.12f * sin( (a * 11.0f) - (seed * 2.0f) )) + (0.45f * (Blotch( (d * 9.0f) + seed ) - 0.5f));

					float f = 1.0f - smoothstep( 0.35f, 1.0f, r );

					soot  = max( soot,  f * _ScorchStates[ i ].x );
					ember = max( ember, f * f * _ScorchStates[ i ].y );
				}

				// The glow follows the rock's own light and shade
				float3 glow = float3( 1.0f, 0.4f, 0.09f ) * (((colour.rgb * 1.6f) + 0.05f) * ember);

				colour.rgb *= 1.0f - (0.78f * soot);
				colour.rgb += glow;

				return( colour );
			}

			// ==================================================================================================
			// A warm light round each blast, by the colour already there
			float4 Blast_Lit( float4 colour, float2 p )
			{
				float light = 0.0f;

				for( int i=0; i<_BlastCount; i++ )
				{
					float d = length( p - _Blasts[ i ].xy ) / _Blasts[ i ].z;
					float f = saturate( 1.0f - (d * d) );

					light += _Blasts[ i ].w * f * f;
				}

				colour.rgb += ((colour.rgb * 2.2f) + 0.06f) * float3( 1.0f, 0.55f, 0.22f ) * (min( light, 1.0f ) * 0.37f);

				return( colour );
			}

			// ==================================================================================================
			float4 Tile_PixelShader( PixelInputType input ) : SV_TARGET
			{
				float2 uv = input.uv;

				if( _Heat != 0.0f )
					uv = Heated( uv, input.section );

				float4 colour = _MainTex.Sample( sampler_trilinear_clamp, uv ) * input.rgba;

				clip( colour.a <= 0.0f ? -1 : 1 );

				// Additive layers are light: nothing scorches or lights them
				if( _DstBlend != 1.0f )
					colour = Blast_Lit( Scorched( colour, input.wpos ), input.pixel );

				return( colour );
			}
			ENDHLSL
		}
	}
}
