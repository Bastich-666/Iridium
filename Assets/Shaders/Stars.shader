// --------------------------------------------------------------------------------------------------------------
// The level background's star layers (Star_Field): the texture added to the picture, point sampled.
// --------------------------------------------------------------------------------------------------------------

Shader "Iridium/Stars"
{
	Properties
	{
		_MainTex ( "Texture", 2D ) = "black" {}
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Pass
		{
			Tags { "LightMode" = "Universal2D" }

			Blend  SrcAlpha One, One One
			ZTest  Always
			ZWrite Off
			Cull   Off

			HLSLPROGRAM
			#pragma vertex   Vertex
			#pragma fragment Fragment

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			Texture2D    _MainTex;
			SamplerState sampler_point_repeat;

			struct Attributes
			{
				float3 position : POSITION;
				float2 uv       : TEXCOORD0;
			};

			struct Varyings
			{
				float4 position : SV_POSITION;
				float2 uv       : TEXCOORD0;
			};

			Varyings Vertex( Attributes input )
			{
				Varyings o;

				o.position = TransformObjectToHClip( input.position );
				o.uv       = input.uv;

				return( o );
			}

			float4 Fragment( Varyings input ) : SV_TARGET
			{
				return( _MainTex.Sample( sampler_point_repeat, input.uv ) );
			}
			ENDHLSL
		}
	}
}
