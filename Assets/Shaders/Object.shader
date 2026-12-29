// --------------------------------------------------------------------------------------------------------------
// The shader of an object's own SpriteRenderers (Object_Picture): texture times colour, lit by nearby blasts. The
// sections of an assembly with scorch marks (_Hull, set per renderer by Effect_Scorch) show those too.
//
// One pass; the render state comes from material properties, so there is one material per blend mode and use
// (Assets/Materials/Objects). A shadow material sets _ShadowDepth: the shadow is put just in front of the far
// plane and tested against what has written depth (tile layers, assembly bodies), once per pixel, so it falls
// only on solid things and overlapping shadows do not darken twice.
// --------------------------------------------------------------------------------------------------------------

Shader "Iridium/Object"
{
	Properties
	{
		_MainTex     ( "Texture", 2D ) = "white" {}
		_SrcBlend    ( "Src Blend", Float ) = 5
		_DstBlend    ( "Dst Blend", Float ) = 10
		_SrcBlendA   ( "Src Blend Alpha", Float ) = 5
		_DstBlendA   ( "Dst Blend Alpha", Float ) = 10
		_ZTest       ( "Z Test", Float ) = 8
		_ZWrite      ( "Z Write", Float ) = 0
		_MinAlpha    ( "Discard at or below alpha", Float ) = 0
		_Clamp       ( "Clamp the texture (else it repeats)", Float ) = 0
		_ShadowDepth ( "Shadow depth (0 = not a shadow)", Float ) = 0
		_UVTransform ( "Texture coordinate scale (xy) and offset (zw)", Vector ) = (1, 1, 0, 0)
		_Hull        ( "Scorch mark owner (0 = none)", Float ) = 0
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Pass
		{
			Tags { "LightMode" = "Universal2D" }

			Blend  [_SrcBlend] [_DstBlend], [_SrcBlendA] [_DstBlendA]
			ZTest  [_ZTest]
			ZWrite [_ZWrite]
			Cull   Off

			HLSLPROGRAM
			#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
			#include "Scorch.hlsl"

			#pragma vertex   Vertex
			#pragma fragment Fragment
			#pragma multi_compile_instancing

			CBUFFER_START( UnityPerMaterial )
				float _DstBlend;
				float _MinAlpha;
				float _ShadowDepth;
				float _Clamp;
				float4 _UVTransform;		// set per renderer for a scrolled texture (Object_Picture)
				float _Hull;				// set per renderer: which assembly's scorch marks it shows
			CBUFFER_END

			Texture2D    _MainTex;
			SamplerState sampler_trilinear_repeat;
			SamplerState sampler_trilinear_clamp;

			// Set for every sprite draw (Game_Cameras, Effect_Looks)
			float4 _OutputSize;			// x, y = output size in pixels

			#define BLASTS 8
			float4 _Blasts[ BLASTS ];	// x, y = screen pixels, z = radius in pixels, w = strength
			int    _BlastCount;

			// Scorch marks on the assemblies, where they are now (Effect_Scorch)
			#define HULL_SCORCHES 32
			float4 _HullScorches[ HULL_SCORCHES ];		// world x, y, seed, radius
			float4 _HullStates[ HULL_SCORCHES ];		// strength, ember, turn, owner
			int    _HullScorchCount;

			struct Attributes
			{
				float3 position : POSITION;
				float4 colour   : COLOR;
				float2 uv       : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
				float4 position : SV_POSITION;
				float4 colour   : COLOR;
				float2 uv       : TEXCOORD0;
				float2 pixel    : TEXCOORD1;	// screen pixels, origin top left
				float2 world    : TEXCOORD2;
			};

			Varyings Vertex( Attributes input )
			{
				UNITY_SETUP_INSTANCE_ID( input );
				SetUpSpriteInstanceProperties();

				Varyings o;

				float3 position = UnityFlipSprite( input.position, unity_SpriteProps.xy );

				o.position = TransformObjectToHClip( position );
				o.world    = TransformObjectToWorld( position ).xy;
				o.colour   = input.colour * unity_SpriteColor;
				o.uv       = (input.uv * _UVTransform.xy) + _UVTransform.zw;

				float2 ndc = o.position.xy / o.position.w;

				ndc.y *= _ProjectionParams.x;

				float2 j = ndc * (_OutputSize.xy * 0.5f);

				o.pixel = float2( j.x + (_OutputSize.x * 0.5f), (_OutputSize.y * 0.5f) - j.y );

				if( _ShadowDepth > 0.0f )
				{
					float far = _ShadowDepth * 0.0001f;

					// The same depth, to the last bit, for every shadow: with z = far * w, sprites a hair apart in
					// depth round differently, and one shadow passes the test against another and darkens it
					o.position.xy /= o.position.w;
					o.position.w   = 1.0f;

					#if UNITY_REVERSED_Z
						o.position.z = far;
					#else
						o.position.z = 1.0f - far;
					#endif
				}

				return( o );
			}

			// The marks of this assembly, turned as it has turned since each was made
			float4 Hull_Scorched( float4 colour, float2 world )
			{
				float soot = 0.0f, ember = 0.0f;

				for( int i=0; i<_HullScorchCount; i++ )
				{
					if( abs( _HullStates[ i ].w - _Hull ) > 0.5f )
						continue;

					float2 d = world - _HullScorches[ i ].xy;
					float  s, c;

					sincos( -_HullStates[ i ].z, s, c );
					d = float2( (c * d.x) - (s * d.y), (s * d.x) + (c * d.y) );

					float f = Scorch_Shade( d, _HullScorches[ i ].w, _HullScorches[ i ].z );

					soot  = max( soot,  f * _HullStates[ i ].x );
					ember = max( ember, f * f * _HullStates[ i ].y );
				}

				return( Scorch_Apply( colour, soot, ember ) );
			}

			float4 Fragment( Varyings input ) : SV_TARGET
			{
				float4 texel  = (_Clamp > 0.5f) ? _MainTex.Sample( sampler_trilinear_clamp,  input.uv )
				                                : _MainTex.Sample( sampler_trilinear_repeat, input.uv );
				float4 colour = texel * input.colour;

				clip( colour.a <= _MinAlpha ? -1 : 1 );

				if( _Hull > 0.5f )
					colour = Hull_Scorched( colour, input.world );

				// The light of nearby explosions, on what is solid (not on additive draws), as in Iridium/Tile
				if( _DstBlend != 1.0f )
				{
					float light = 0.0f;

					for( int i=0; i<_BlastCount; i++ )
					{
						float d = length( input.pixel - _Blasts[ i ].xy ) / _Blasts[ i ].z;
						float f = saturate( 1.0f - (d * d) );

						light += _Blasts[ i ].w * f * f;
					}

					colour.rgb += ((colour.rgb * 2.2f) + 0.06f) * float3( 1.0f, 0.55f, 0.22f ) * (min( light, 1.0f ) * 0.37f);
				}

				return( colour );
			}
			ENDHLSL
		}
	}
}
