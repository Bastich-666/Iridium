// --------------------------------------------------------------------------------------------------------------
// Port of the JEng5 base sprite shader (data/shaders/sprite.vs + sprite.ps) and its render states.
//
// Vertex data comes from a structured buffer (Sprite_VType: pos3, uv2, rgba4) and is expanded to
// triangles here with the JEng index pattern (0,1,2, 0,2,3 per quad).
//
// Passes = blend * 3 + zmode
//   blend: 0 opaque (Turn_Off_Alpha_Blending), 1 alpha, 2 addition, 3 subtraction
//   zmode: 0 off (Turn_ZBuffer_Off), 1 on (Less, write), 2 reverse (GreaterEqual, write)
//
// Culling: D3D_SwapChain::Set_Raster_State( back=true ) culls back faces with clockwise fronts.
// That is done in the vertex shader on the untransformed (y up) positions so it does not depend on
// Unity's render target flipping. The ShaderLab state is Cull Off.
//
// Depth: the C++ ortho matrix maps z = depth (0-1). On reversed Z platforms Unity flips ZTest and
// the clear value, so z is written as 1 - depth there to keep the same ordering.
// --------------------------------------------------------------------------------------------------------------

Shader "Iridium/JEngSprite"
{
	Properties
	{
		_MainTex ("Texture", 2D) = "black" {}
	}

	HLSLINCLUDE

	#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

	struct Sprite_VType
	{
		float3 position;
		float2 tex;
		float4 rgba;
	};

	StructuredBuffer<Sprite_VType> _Verts;
	int      _BaseVertex;
	float4x4 _World;
	float2   _ScreenSize;
	float2   _UVOffset;
	float4   _Colour;
	float    _MinAlpha;
	int      _Sampler;

	Texture2D _MainTex;

	// Spr_Mode with and without S_Filter (Sampler Manager.cpp: MIN_MAG_MIP_POINT / MIN_MAG_MIP_LINEAR)
	SamplerState sampler_point_repeat;
	SamplerState sampler_point_clamp;
	SamplerState sampler_point_mirror;
	SamplerState sampler_trilinear_repeat;
	SamplerState sampler_trilinear_clamp;
	SamplerState sampler_trilinear_mirror;

	struct PixelInputType
	{
		float4 position : SV_POSITION;
		float2 tex      : TEXCOORD0;
		float4 rgba     : COLOR0;
	};

	static const uint quad_index[ 6 ] = { 0, 1, 2, 0, 2, 3 };

	float4 World_Pos( uint v )
	{
		float4 p = float4( _Verts[ v ].position, 1.0f );

		return( mul( _World, p ) );
	}

	PixelInputType Sprite_VertexShader( uint vid : SV_VertexID )
	{
		PixelInputType output;

		uint quad   = vid / 6;
		uint corner = vid % 6;
		uint tri    = corner / 3;
		uint bv     = (uint)_BaseVertex + (quad * 4);

		Sprite_VType input = _Verts[ bv + quad_index[ corner ] ];

		float4 wp = mul( _World, float4( input.position, 1.0f ) );

		// Back face cull (front = clockwise on screen = negative signed area with y up)
		float4 a = World_Pos( bv + quad_index[ tri * 3 + 0 ] );
		float4 b = World_Pos( bv + quad_index[ tri * 3 + 1 ] );
		float4 c = World_Pos( bv + quad_index[ tri * 3 + 2 ] );

		float area = ((b.x - a.x) * (c.y - a.y)) - ((b.y - a.y) * (c.x - a.x));

		// Orthographic LH (width, height, 0, 1)
		float4 pos;

		pos.x = wp.x * (2.0f / _ScreenSize.x);
		pos.y = wp.y * (2.0f / _ScreenSize.y);
		pos.z = wp.z;
		pos.w = 1.0f;

		#if UNITY_REVERSED_Z
			pos.z = 1.0f - pos.z;
		#endif

		// Always rendering into a render texture
		#if UNITY_UV_STARTS_AT_TOP
			pos.y = -pos.y;
		#endif

		if( area >= 0.0f )
			pos = float4( 0.0f, 0.0f, -10.0f, 1.0f );

		output.position = pos;
		output.tex      = input.tex + _UVOffset;

		// JEng (D3D) texture coordinates have v = 0 at the top row of the image, Unity textures have
		// v = 0 at the bottom row, so mirror v once here. This keeps cell maths, mirror flags and wrap
		// modes identical to the original.
		output.tex.y    = 1.0f - output.tex.y;
		output.rgba     = input.rgba;

		return( output );
	}

	float4 Sample_Texture( float2 uv )
	{
		[branch] switch( _Sampler )
		{
			case 0:  return( _MainTex.Sample( sampler_point_repeat,     uv ) );
			case 1:  return( _MainTex.Sample( sampler_point_clamp,      uv ) );
			case 2:  return( _MainTex.Sample( sampler_point_mirror,     uv ) );
			case 3:  return( _MainTex.Sample( sampler_trilinear_repeat, uv ) );
			case 4:  return( _MainTex.Sample( sampler_trilinear_clamp,  uv ) );
			default: return( _MainTex.Sample( sampler_trilinear_mirror, uv ) );
		}
	}

	float4 Sprite_PixelShader( PixelInputType input ) : SV_TARGET
	{
		float4 textureColor;

		textureColor  = Sample_Texture( input.tex );
		textureColor *= input.rgba;
		textureColor *= _Colour;

		clip( textureColor.w <= _MinAlpha ? -1 : 1 );

		return textureColor;
	}

	ENDHLSL

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Cull Off

		// ---------------------------------------------------------------- Opaque
		Pass { Name "Opaque_ZOff"      Blend Off  ZTest Always  ZWrite Off
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Opaque_ZOn"       Blend Off  ZTest Less    ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Opaque_ZReverse"  Blend Off  ZTest GEqual  ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }

		// ---------------------------------------------------------------- Alpha
		Pass { Name "Alpha_ZOff"       Blend SrcAlpha OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha  BlendOp Add, Add  ZTest Always  ZWrite Off
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Alpha_ZOn"        Blend SrcAlpha OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha  BlendOp Add, Add  ZTest Less    ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Alpha_ZReverse"   Blend SrcAlpha OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha  BlendOp Add, Add  ZTest GEqual  ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }

		// ---------------------------------------------------------------- Addition
		Pass { Name "Add_ZOff"         Blend SrcAlpha One, One One  BlendOp Add, Add  ZTest Always  ZWrite Off
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Add_ZOn"          Blend SrcAlpha One, One One  BlendOp Add, Add  ZTest Less    ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Add_ZReverse"     Blend SrcAlpha One, One One  BlendOp Add, Add  ZTest GEqual  ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }

		// ---------------------------------------------------------------- Subtraction
		Pass { Name "Sub_ZOff"         Blend SrcAlpha One, One One  BlendOp RevSub, Sub  ZTest Always  ZWrite Off
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Sub_ZOn"          Blend SrcAlpha One, One One  BlendOp RevSub, Sub  ZTest Less    ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
		Pass { Name "Sub_ZReverse"     Blend SrcAlpha One, One One  BlendOp RevSub, Sub  ZTest GEqual  ZWrite On
			HLSLPROGRAM
			#pragma target 4.5
			#pragma vertex Sprite_VertexShader
			#pragma fragment Sprite_PixelShader
			ENDHLSL }
	}
}
