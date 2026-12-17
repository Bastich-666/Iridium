// --------------------------------------------------------------------------------------------------------------
// Port of the JEng5 sprite shaders (data/shaders/sprite*.vs / sprite*.ps) and their render states.
//
// One shader holds every variant. _VShader picks the vertex shader (Spr_VShaders) and _PShader the pixel shader
// (Spr_PShaders), as Sprite_Shader::Set_Vertex_Shader / Set_Pixel_Shader do. The constants follow the C++
// Pixel_Params / Vertex_Params structs and are captured per draw.
//
//   Spr_VShaders: 0 sprite.vs, 1 sprite blur h.vs, 2 sprite blur v.vs
//   Spr_PShaders: 0 sprite.ps, 1 lightmap, 2 colour, 3 blur, 4 blur more, 5 distort, 6 heat, 7 sine v,
//                 8 non zero, 9 liquid, 10 shockwave   ("sprite sine.ps" is never loaded by JEng)
//
// Vertex data comes from a structured buffer (Sprite_VType: pos3, uv2, rgba4) and is expanded to
// triangles here with the JEng index pattern (0,1,2, 0,2,3 per quad).
//
// Passes = blend * 3 + zmode
//   blend: 0 opaque (Turn_Off_Alpha_Blending), 1 alpha, 2 addition, 3 subtraction
//   zmode: 0 off (Turn_ZBuffer_Off), 1 on (Less, write), 2 reverse (GreaterEqual, write)
//
// Coordinates: all effect maths runs in the original D3D spaces, so it matches the HLSL line for line:
//   - texture coordinates have v = 0 at the top of the image. Unity textures have v = 0 at the bottom, so v is
//     mirrored only when a texture is sampled (Sample_Texture / Sample_Lightmap).
//   - pixel positions (SV_POSITION in the C++) have y = 0 at the top of the target. Rendering into a Unity render
//     target stores the image bottom up, so JPos() converts SV_Position back.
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
	float2   _ScreenSize;			// Swap chain size (the ortho matrix is always the swap chain's)
	float2   _TargetSize;			// Size of the render target being drawn into (JEng buffer or a glow buffer)
	float2   _UVOffset;
	int      _Sampler;

	int      _VShader;
	int      _PShader;

	// Pixel_Params
	float4   _Clip;					// x1, y1, x2, y2
	float4   _Colour;
	float    _MinAlpha;
	float    _JTime;
	float4   _PosSize;				// pos.xy, size.xy
	float4   _V12;					// v1.xy, v2.xy
	float4   _V34;					// v3.xy, v4.xy
	int      _Flags;
	int      _Data;

	Texture2D _MainTex;				// t0
	Texture2D _Lightmap;			// t1 (lightmap or mask)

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
		float4 vpos     : TEXCOORD1;
		float4 spos     : TEXCOORD2;
	};

	static const uint quad_index[ 6 ] = { 0, 1, 2, 0, 2, 3 };

	float4 World_Pos( uint v )
	{
		float4 p = float4( _Verts[ v ].position, 1.0f );

		return( mul( _World, p ) );
	}

	// ==========================================================================================================
	// Vertex shader (sprite.vs, sprite blur h.vs and sprite blur v.vs share it: the blur shaders only add the
	// eight neighbour texture coordinates, which are tex + a constant, so they are worked out in the pixel shader)
	// ==========================================================================================================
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

		// output.spos = output.position (before any Unity flips)
		output.spos = pos;
		output.vpos = float4( input.position, 1.0f );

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
		output.tex      = input.tex + _UVOffset;		// Original (v down) texture coordinates
		output.rgba     = input.rgba;

		return( output );
	}

	// ==========================================================================================================
	// Helpers
	// ==========================================================================================================
	float4 Sample_Texture( float2 uv )
	{
		uv.y = 1.0f - uv.y;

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

	// Slot 1 sampler is always linear wrap (m_sample_state[1] = m_linear_wrap)
	float4 Sample_Lightmap( float2 uv )
	{
		uv.y = 1.0f - uv.y;

		return( _Lightmap.Sample( sampler_trilinear_repeat, uv ) );
	}

	// SV_POSITION as the C++ sees it (pixels, y = 0 at the top of the target)
	float2 JPos( float4 position )
	{
		return( float2( position.x, _TargetSize.y - position.y ) );
	}

	void Clip_Rect( float2 p )
	{
		if( _Clip.x >= 0 )
		{
			clip( p.x < _Clip.x ? -1 : 1 );
			clip( p.x > _Clip.z ? -1 : 1 );
			clip( p.y < _Clip.y ? -1 : 1 );
			clip( p.y > _Clip.w ? -1 : 1 );
		}
	}

	// Blur vertex shader neighbour coordinates (texel size from Vertex_Params size). With the normal vertex
	// shader the C++ blur pixel shaders would read undefined inputs; here they all sample the centre.
	float2 Blur_Step()
	{
		if( _VShader == 1 )  return( float2( 1.0f / _PosSize.z, 0.0f ) );
		if( _VShader == 2 )  return( float2( 0.0f, 1.0f / _PosSize.w ) );

		return( float2( 0.0f, 0.0f ) );
	}

	// ==========================================================================================================
	// sprite.ps
	// ==========================================================================================================
	float4 PS_Normal( PixelInputType input )
	{
		float4 textureColor;

		textureColor  = Sample_Texture( input.tex );
		textureColor *= input.rgba;
		textureColor *= _Colour;

		clip( textureColor.w <= _MinAlpha ? -1 : 1 );

		return textureColor;
	}

	// ==========================================================================================================
	// sprite lightmap.ps
	// ==========================================================================================================
	float4 PS_Lightmap( PixelInputType input )
	{
		float4 texture_colour;
		float4 lightmap_colour;

		texture_colour  = Sample_Texture( input.tex );
		texture_colour *= input.rgba;
		texture_colour *= _Colour;

		float2 spos_uv  = input.spos.xy / input.spos.w;
		       spos_uv *= float2(0.5f, -0.5f);
		       spos_uv += float2(0.5f, 0.5f);

		lightmap_colour = Sample_Lightmap( spos_uv );

		texture_colour *= lightmap_colour;

		clip( texture_colour.w <= _MinAlpha ? -1 : 1 );

		return texture_colour;
	}

	// ==========================================================================================================
	// sprite colour.ps
	// ==========================================================================================================
	float4 PS_Colour( PixelInputType input )
	{
		float4 textureColor;
		float  alpha;
		float2 p = JPos( input.position );

		textureColor = Sample_Texture( input.tex );
		alpha        = textureColor.w;

		clip( alpha <= _MinAlpha ? -1 : 1 );

		// Clip if source RGB is to faint
		float val = (textureColor.r + textureColor.g + textureColor.b) / 3.0f;

		clip( val < 0.1f ? -1 : 1 );

		val -= 0.1f;
		val /= 0.9f;

		// Fade in according to range
		float dx = (p.x / _PosSize.z) - _PosSize.x;
		float dy = (p.y / _PosSize.w) - _PosSize.y;
		float r  = sqrt( dx*dx + dy*dy );

		clip( r > 0.5f ? -1 : 1 );

		r = 1.0f - (r * 2.0f);

		textureColor = val * (_Colour * r);

		// Force original alpha
		textureColor.w = alpha;

		textureColor = saturate( textureColor );

		return textureColor;
	}

	// ==========================================================================================================
	// sprite blur.ps / sprite blur more.ps (nine taps from the blur vertex shaders)
	// ==========================================================================================================
	float4 Blur_Taps( float2 tex, float weight0, float weight1, float weight2, float weight3, float weight4 )
	{
		float2 s = Blur_Step();
		float4 colour = float4( 0,0,0,0 );

		colour += Sample_Texture( tex + (s * -4.0f) ) * weight4;
		colour += Sample_Texture( tex + (s * -3.0f) ) * weight3;
		colour += Sample_Texture( tex + (s * -2.0f) ) * weight2;
		colour += Sample_Texture( tex + (s * -1.0f) ) * weight1;
		colour += Sample_Texture( tex + (s *  0.0f) ) * weight0;
		colour += Sample_Texture( tex + (s *  1.0f) ) * weight1;
		colour += Sample_Texture( tex + (s *  2.0f) ) * weight2;
		colour += Sample_Texture( tex + (s *  3.0f) ) * weight3;
		colour += Sample_Texture( tex + (s *  4.0f) ) * weight4;

		return( colour );
	}

	float4 PS_Blur( PixelInputType input )
	{
		float  weight0, weight1, weight2, weight3, weight4;
		float  normalization;
		float4 colour;

		weight0 = 1.0f;
		weight1 = 0.9f;
		weight2 = 0.55f;
		weight3 = 0.18f;
		weight4 = 0.1f;

		normalization = (weight0 + 2.0f * (weight1 + weight2 + weight3 + weight4));

		weight0 = weight0 / normalization;
		weight1 = weight1 / normalization;
		weight2 = weight2 / normalization;
		weight3 = weight3 / normalization;
		weight4 = weight4 / normalization;

		colour = Blur_Taps( input.tex, weight0, weight1, weight2, weight3, weight4 );

		colour.a = 1.0f;

		return colour;
	}

	float4 PS_Blur_More( PixelInputType input )
	{
		float  weight0, weight1, weight2, weight3, weight4;
		float4 colour;

		// normalization = 1.0f, so the weights add up to 2.25
		weight0 = 0.05f;
		weight1 = 0.1f;
		weight2 = 0.1f;
		weight3 = 0.3f;
		weight4 = 0.6f;

		colour = Blur_Taps( input.tex, weight0, weight1, weight2, weight3, weight4 );

		colour.a = 1.0f;

		colour = saturate( colour );

		return colour;
	}

	// ==========================================================================================================
	// sprite distort.ps
	// ==========================================================================================================
	float4 PS_Distort( PixelInputType input )
	{
		float4 textureColor;

		Clip_Rect( JPos( input.position ) );

		float2 tmp, aux, blend;
		float2 v1 = _V12.xy, v2 = _V12.zw, v3 = _V34.xy;
		float2 size = _PosSize.zw;
		float  time = _JTime;

		aux   = input.tex;

		tmp.x = (sin(( sin(aux.x * v1.x) + sin(aux.y * v2.x) ) + (time * v3.x)) * size.x);
		tmp.y = (sin(( sin(aux.y * v1.y) + sin(tmp.x * v2.y) ) + (time * v3.y)) * size.y);

		blend.x = (sin(time*3.7)+1)/2;
		blend.y = (sin((time+7)*5.3)+1)/2;

		aux += tmp * blend;

		textureColor  = Sample_Texture( aux );
		textureColor *= input.rgba;
		textureColor *= _Colour;

		clip( textureColor.w <= _MinAlpha ? -1 : 1 );

		return textureColor;
	}

	// ==========================================================================================================
	// sprite heat.ps (no _Colour multiply in the original)
	// ==========================================================================================================
	float4 PS_Heat( PixelInputType input )
	{
		float4 textureColor;

		Clip_Rect( JPos( input.position ) );

		float2 dis1, dis2, aux, blend;
		float2 v1 = _V12.xy, v2 = _V12.zw, v3 = _V34.xy, v4 = _V34.zw;
		float2 size = _PosSize.zw;
		float  time = _JTime;

		aux = input.tex;

		dis1.x = sin( ((v3.x * time) * v1.x) + ((input.vpos.y - 0.5f) * v1.y) ) * v4.x;
		dis1.y = sin( ((v3.x * time) * v1.x) + ((input.vpos.x - 0.5f) * v1.y) ) * v4.x;

		dis2.x = sin( ((v3.y * time) * v2.x) + ((input.vpos.y - 0.5f) * v2.y) ) * v4.y;
		dis2.y = sin( ((v3.y * time) * v2.x) + ((input.vpos.x - 0.5f) * v2.y) ) * v4.y;

		blend = (dis1 + dis2) * size;

		aux += blend;

		textureColor  = Sample_Texture( aux );
		textureColor *= input.rgba;

		clip( textureColor.w <= _MinAlpha ? -1 : 1 );

		return textureColor;
	}

	// ==========================================================================================================
	// sprite sine v.ps
	// ==========================================================================================================
	float4 PS_Sine_V( PixelInputType input )
	{
		float4 textureColor;
		float2 p    = JPos( input.position );
		float  time = _JTime;

		Clip_Rect( p );

		float2 aux = input.tex;

		aux.y += (sin((p.x * 0.007) + (time * 8.0)) * 0.1);
		aux.y += (sin((p.x * 0.010) + (time * 7.0)) * 0.03);
		aux.y += (sin((p.x * 0.003) + (time * 9.0)) * 0.08);

		textureColor  = Sample_Texture( aux );
		textureColor *= input.rgba;

		clip( textureColor.w <= _MinAlpha ? -1 : 1 );

		float val = textureColor.b;

		if( val < 0.3 )
		{
			val /= 0.3;
			val = 1.0 - val;

			float2 scl = float2( p.x / 512.0, p.y / 192.0 );

			textureColor.r = val * (0.5 + (0.5 * sin( (3.0 * time) + (7.0 * scl.x) ) ) );
			textureColor.g = val * (0.5 + (0.5 * sin( (7.0 * time) + (9.0 * (scl.x + scl.y)) ) ) );
			textureColor.b = val * (0.5 + (0.5 * sin( (5.0 * time) + (6.0 * scl.y) ) ) );
		}

		return textureColor;
	}

	// ==========================================================================================================
	// sprite non zero.ps
	// ORIGINAL BUG: this shader still declares the old constant buffer (bool rect_clip, x1, y1, x2, y2,
	// bool alpha_clip, min_alpha, time). Over the current Pixel_Params, alpha_clip reads colour.g and min_alpha
	// reads colour.b.
	// ==========================================================================================================
	float4 PS_Non_Zero( PixelInputType input )
	{
		float4 textureColor;

		textureColor  = Sample_Texture( input.tex );
		textureColor *= input.rgba;

		if( asuint( _Colour.g ) != 0 )
		{
			clip( textureColor.w <= _Colour.b ? -1 : 1 );
		}

		return textureColor;
	}

	// ==========================================================================================================
	// sprite liquid.ps
	// ==========================================================================================================
	float4 PS_Liquid( PixelInputType input )
	{
		float2 uv, aux, off;
		float4 mask_colour, end_colour, texture_colour;
		float2 p    = JPos( input.position );
		float2 v1   = _V12.xy;
		float  time = _JTime;

		uv.x = p.x / _PosSize.z;
		uv.y = p.y / _PosSize.w;

		aux = uv;

		off.x = sin( (time * 1.0) + (aux.y * 16.0) ) +
		        sin( (time * 1.3) + (aux.x * 32.0) ) +
		        aux.x * aux.x;

		off.y = sin( (time * 1.0) + (aux.x * 16.0) ) +
		        sin( (time * 0.6) + (aux.y * 32.0) ) +
		        aux.y * aux.y;

		if( _Flags == 0 )
		{
			off *= v1;
			aux += off;

			texture_colour  = Sample_Texture( aux );
			texture_colour *= input.rgba;
			texture_colour *= _Colour;
		}
		else
		{
			mask_colour = Sample_Lightmap( input.tex );

			if( mask_colour.w < 0.05 )
				clip( -1 );

			off *= (v1 * mask_colour.w);
			aux += off;

			texture_colour  = Sample_Texture( aux );
			texture_colour *= input.rgba;
			texture_colour *= _Colour;

			end_colour = mask_colour;

			texture_colour = lerp( texture_colour, end_colour, mask_colour.w );
		}

		texture_colour.w = 1.0;

		if( _MinAlpha > 0.0 )
			clip( texture_colour.w <= _MinAlpha ? -1 : 1 );

		texture_colour = clamp( texture_colour, 0.0, 1.0 );

		return texture_colour;
	}

	// ==========================================================================================================
	// sprite shockwave.ps
	// ==========================================================================================================
	float4 PS_Shockwave( PixelInputType input )
	{
		float  radius, thickness_ratio, shockwave;
		float2 uv, disp_dir, offset;
		float4 texture_colour;
		float2 p    = JPos( input.position );
		float2 pos  = _PosSize.xy;
		float2 v1   = _V12.xy, v2 = _V12.zw;
		float  time = _JTime;

		uv.x = p.x / _PosSize.z;
		uv.y = p.y / _PosSize.w;

		radius          = v1.x * (time * time * time);
		thickness_ratio = 1.0;

		offset    = pos - input.tex;
		offset.y *= v2.x;

		shockwave  = smoothstep( radius,                              radius - v1.y, length( offset ) );
		// ORIGINAL BUG: thickness_ratio is 1, so both edges of this smoothstep are equal (divide by zero warning)
		shockwave *= smoothstep( ( radius - v1.y ) * thickness_ratio, radius - v1.y, length( offset ) );
		shockwave *= 1.0 - time;

		disp_dir = normalize( pos - input.tex );
		offset   = 0.005 * disp_dir * shockwave;

		uv += offset;

		texture_colour   = Sample_Texture( uv );
		texture_colour.w = 1.0;

		return texture_colour;
	}

	// ==========================================================================================================
	float4 Sprite_PixelShader( PixelInputType input ) : SV_TARGET
	{
		[branch] switch( _PShader )
		{
			case 1:  return( PS_Lightmap ( input ) );
			case 2:  return( PS_Colour   ( input ) );
			case 3:  return( PS_Blur     ( input ) );
			case 4:  return( PS_Blur_More( input ) );
			case 5:  return( PS_Distort  ( input ) );
			case 6:  return( PS_Heat     ( input ) );
			case 7:  return( PS_Sine_V   ( input ) );
			case 8:  return( PS_Non_Zero ( input ) );
			case 9:  return( PS_Liquid   ( input ) );
			case 10: return( PS_Shockwave( input ) );
			default: return( PS_Normal   ( input ) );
		}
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
