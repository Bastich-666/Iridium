// Effects upgrade: the blast ripple, from Thrusters 2's "Sprites/Shock Ripple". A ring of bent air races out from
// the centre of the quad and dies away: pushed outward just ahead of the ring, pulled inward behind it, with a
// slight colour split at the front. The picture behind it is the 2D renderer's Camera Sorting Layer Texture
// (captured after Default), so it is drawn on the Ripple sorting layer. Effect_Ripple sets _Progress (0..1).
Shader "Iridium/Shock Ripple"
{
	Properties
	{
		_Progress ("Progress", Range(0, 1)) = 0
		_Strength ("Strength (screen fraction)", Range(0, 0.1)) = 0.035
		_Width ("Ring Width (fraction of radius)", Range(0.02, 0.5)) = 0.14
		_Chroma ("Colour Split", Range(0, 1)) = 0.35
	}

	SubShader
	{
		Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

		Blend SrcAlpha OneMinusSrcAlpha
		Cull Off
		ZWrite Off

		Pass
		{
			HLSLPROGRAM
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			#pragma vertex RippleVertex
			#pragma fragment RippleFragment

			struct Attributes
			{
				float3 positionOS : POSITION;
				float2 uv         : TEXCOORD0;
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float2 uv         : TEXCOORD0;
				float4 screenPos  : TEXCOORD1;
			};

			TEXTURE2D(_CameraSortingLayerTexture);
			SAMPLER(sampler_CameraSortingLayerTexture);

			float _Progress;
			float _Strength;
			float _Width;
			float _Chroma;

			Varyings RippleVertex(Attributes input)
			{
				Varyings o = (Varyings)0;
				o.positionCS = TransformObjectToHClip(input.positionOS);
				o.screenPos  = ComputeScreenPos(o.positionCS);
				o.uv         = input.uv;
				return o;
			}

			half4 RippleFragment(Varyings input) : SV_Target
			{
				float  k     = saturate(_Progress);

				float2 d     = input.uv * 2.0 - 1.0;                 // -1..1 across the quad
				float  l     = length(d);

				// Fast out, easing off; thin at first, broadening as it spreads
				float  e     = 1.0 - (1.0 - k) * (1.0 - k);
				float  ring  = lerp(0.05, 0.88, e);
				float  width = _Width * lerp(0.6, 1.4, k);

				// Lens profile: x < 0 behind the ring, > 0 ahead of it
				float  x     = (l - ring) / width;
				float  band  = exp(-x * x);
				if (band < 0.01)
					discard;

				float  fade  = (1.0 - k) * (1.0 - k) * (1.0 - smoothstep(0.85, 1.0, l));
				float  bend  = x * band * 1.6 * fade * _Strength;
				float2 dir   = (l > 0.0001) ? d / l : float2(0, 0);

				// Same distance in pixels both ways (screen UVs are stretched to the aspect)
				float2 uv    = input.screenPos.xy / input.screenPos.w;
				dir.x       *= _ScreenParams.y / _ScreenParams.x;
				float2 off   = dir * bend;
				float2 split = dir * abs(bend) * _Chroma;

				half3 c;
				c.r = SAMPLE_TEXTURE2D(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, uv - off - split).r;
				c.g = SAMPLE_TEXTURE2D(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, uv - off        ).g;
				c.b = SAMPLE_TEXTURE2D(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, uv - off + split).b;

				return half4(c, saturate(band * 3.0) * saturate(fade * 20.0));
			}
			ENDHLSL
		}
	}
}
