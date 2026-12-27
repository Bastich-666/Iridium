// --------------------------------------------------------------------------------------------------------------
// The front end's pictures (Screen_Pictures): a texture, or part of one, times a colour, on a quad. The blend comes
// from material properties, so there is one material for alpha and one for additive (Assets/Materials/Screen).
// With _Distort set it is the title logo's wobble (the original sprite distort.ps).
//
// _UVRect is the part of the texture shown, as the game gives it: offset (xy) and size (zw), v down. A negative
// size mirrors.
// --------------------------------------------------------------------------------------------------------------

Shader "Iridium/Screen"
{
	Properties
	{
		_MainTex   ( "Texture", 2D ) = "black" {}
		_SrcBlend  ( "Src Blend", Float ) = 5
		_DstBlend  ( "Dst Blend", Float ) = 10
		_SrcBlendA ( "Src Blend Alpha", Float ) = 5
		_DstBlendA ( "Dst Blend Alpha", Float ) = 10
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Pass
		{
			Tags { "LightMode" = "Universal2D" }

			Blend  [_SrcBlend] [_DstBlend], [_SrcBlendA] [_DstBlendA]
			ZTest  Always
			ZWrite Off
			Cull   Off

			HLSLPROGRAM
			#pragma vertex   Vertex
			#pragma fragment Fragment

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			Texture2D    _MainTex;
			SamplerState sampler_trilinear_repeat;
			SamplerState sampler_trilinear_clamp;

			// Set per renderer
			float4 _UVRect;
			float4 _Colour;
			float  _Clamp;				// clamp the texture, else it repeats
			float  _Distort;
			float4 _DistortSize;		// xy
			float4 _V12;				// v1.xy, v2.xy
			float4 _V3;					// v3.xy
			float  _LogoTime;

			struct Attributes
			{
				float3 position : POSITION;
				float2 uv       : TEXCOORD0;
			};

			struct Varyings
			{
				float4 position : SV_POSITION;
				float2 uv       : TEXCOORD0;		// v down
			};

			Varyings Vertex( Attributes input )
			{
				Varyings output;

				output.position = TransformObjectToHClip( input.position );
				output.uv       = _UVRect.xy + (float2( input.uv.x, 1.0 - input.uv.y ) * _UVRect.zw);

				return( output );
			}

			float4 Fragment( Varyings input ) : SV_TARGET
			{
				float2 uv = input.uv;

				if( _Distort > 0.0 )
				{
					float2 tmp, blend;
					float2 v1 = _V12.xy, v2 = _V12.zw, v3 = _V3.xy;
					float2 size = _DistortSize.xy;
					float  time = _LogoTime;

					tmp.x = (sin(( sin(uv.x * v1.x) + sin(uv.y * v2.x) ) + (time * v3.x)) * size.x);
					tmp.y = (sin(( sin(uv.y * v1.y) + sin(tmp.x * v2.y) ) + (time * v3.y)) * size.y);

					blend.x = (sin(time*3.7)+1)/2;
					blend.y = (sin((time+7)*5.3)+1)/2;

					uv += tmp * blend;
				}

				float2 at = float2( uv.x, 1.0 - uv.y );

				float4 colour = (_Clamp > 0.0) ? _MainTex.Sample( sampler_trilinear_clamp,  at )
				                               : _MainTex.Sample( sampler_trilinear_repeat, at );

				colour *= _Colour;

				clip( colour.a <= 0.0 ? -1 : 1 );

				return( colour );
			}

			ENDHLSL
		}
	}
}
