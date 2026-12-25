// --------------------------------------------------------------------------------------------------------------
// Iridium sprite shader (refactor Phase 2): the JEng5 sprite shaders on ordinary Unity renderers.
//
// One pass. The render state comes from material properties, so the backend keeps one material per JEng
// blend and Z mode:
//   blend: opaque (Turn_Off_Alpha_Blending), alpha, addition, subtraction
//   Z:     off, on (JEng Less, write), reverse (JEng GreaterEqual, write)
//
// The pixel shaders are the original HLSL (data/shaders/sprite*.ps), unchanged from the port. _VShader picks
// the vertex shader (Spr_VShaders: 0 sprite.vs, 1 blur h, 2 blur v) and _PShader the pixel shader
// (Spr_PShaders: 0 normal, 1 lightmap, 2 colour, 3 blur, 4 blur more, 5 distort, 6 heat, 7 sine v,
// 8 non zero, 9 liquid, 10 shockwave; refactor: 11 outline).
//
// Coordinates: the renderer's transform holds the JEng world matrix (pixels of the swap chain, origin at
// the centre, y up) under a parent that scales JEng space to Unity units (the screen is 16 x 9 units).
// The vertex shader also passes on
//   jpos - pixel position as the C++ pixel shaders saw SV_POSITION (top left origin)
//   vpos - the raw vertex position (heat; for a Tilemap, mapped to the C++ section's vertex space by _TileMap)
//   spos - the JEng clip space position (lightmap)
//
// Depth: the JEng depth (world z) is written as clip z = 1 - depth. The camera clears depth to
// the far value, which is then JEng depth 0, as after App::Render_Game's Clear_Depth_Stencil( 0.0f ). The
// Z tests are flipped to match (JEng Less = Greater here, GreaterEqual = LEqual). On reversed Z platforms
// Unity flips both back, so D3D ends up with the original values and tests.
//
// Back faces are removed by the backend when it builds the mesh (JEng culls clockwise backs), so Cull Off.
// --------------------------------------------------------------------------------------------------------------

Shader "Iridium/Sprite"
{
	Properties
	{
		_MainTex   ( "Texture", 2D ) = "black" {}
		_SrcBlend  ( "Src Blend", Float ) = 5
		_DstBlend  ( "Dst Blend", Float ) = 10
		_SrcBlendA ( "Src Blend Alpha", Float ) = 5
		_DstBlendA ( "Dst Blend Alpha", Float ) = 10
		_BlendOp   ( "Blend Op", Float ) = 0
		_BlendOpA  ( "Blend Op Alpha", Float ) = 0
		_ZTest     ( "Z Test", Float ) = 8
		_ZWrite    ( "Z Write", Float ) = 0
		_World     ( "Game world draw", Float ) = 0
		_ShadowDepth ( "Shadow depth", Float ) = 0
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

		Pass
		{
			Name "Sprite"
			Tags { "LightMode" = "Universal2D" }

			Blend   [_SrcBlend] [_DstBlend], [_SrcBlendA] [_DstBlendA]
			BlendOp [_BlendOp], [_BlendOpA]
			ZTest   [_ZTest]
			ZWrite  [_ZWrite]
			Cull    Off

			HLSLPROGRAM
			#pragma vertex   Sprite_VertexShader
			#pragma fragment Sprite_PixelShader

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			int      _Sampler;
			int      _VShader;
			int      _PShader;
			float2   _UVOffset;
			float4   _JSpace;				// x, y = Unity units per JEng pixel, z, w = swap chain size in pixels
			float3   _JOrigin;				// Unity position of the JEng space origin (screen centre; z the screen's depth)
			float    _World;				// 1 = drawn in the game world (Phase 5): real depth, C++ pixel position from
										// where the camera sees the vertex
			float    _ShadowDepth;			// game world shadow draws: their JEng depth; 0 for every other draw
			float4   _TileMap;				// Tilemap draws: xy scale, zw offset from Tilemap local units to the C++ section's
										// vertex space (pixels); x = 0 for every other draw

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

			struct Attributes
			{
				float3 position : POSITION;
				float4 rgba     : COLOR;
				float2 tex      : TEXCOORD0;
			};

			struct PixelInputType
			{
				float4 position : SV_POSITION;
				float2 tex      : TEXCOORD0;
				float4 rgba     : COLOR0;
				float4 vpos     : TEXCOORD1;
				float4 spos     : TEXCOORD2;
				float2 jpos     : TEXCOORD3;
				float3 wpos     : TEXCOORD4;
				float  tile     : TEXCOORD5;		// 1 = a Tilemap draw
			};

			// Enhancement: the light of nearby explosions (Effect_Looks.Flash), game world draws only
			#define BLASTS 8
			float4 _Blasts[ BLASTS ];		// x, y = screen pixels as jpos, z = radius in pixels, w = strength
			int    _BlastCount;
			float  _DstBlend;

			// Enhancement: scorch marks on the tile layers (Effect_Scorch)
			#define SCORCHES 32
			float4 _Scorches[ SCORCHES ];		// world x, y, z, radius
			float4 _ScorchStates[ SCORCHES ];	// x = strength, y = ember
			int    _ScorchCount;

			// ==================================================================================================
			PixelInputType Sprite_VertexShader( Attributes input )
			{
				PixelInputType output;

				float3 world = TransformObjectToWorld( input.position );

				output.position = TransformWorldToHClip( world );
				output.wpos     = world;
				output.tile     = (_TileMap.x != 0.0f) ? 1.0f : 0.0f;

				float2 j;

				if( _World != 0.0f )
				{
					// Game world: the camera's own depth; JEng space from where the camera sees the vertex
					float2 ndc = output.position.xy / output.position.w;

					ndc.y *= _ProjectionParams.x;

					j = ndc * (_JSpace.zw * 0.5f);

					// A shadow falls only on what has written depth (tile layers, assembly bodies), wherever that
					// stands in the world: it is drawn just in front of the far plane, in the order of its JEng
					// depth, and its test passes where something nearer is in the depth buffer
					if( _ShadowDepth > 0.0f )
					{
						float far = _ShadowDepth * 0.0001f;

						#if UNITY_REVERSED_Z
							output.position.z = far * output.position.w;
						#else
							output.position.z = (1.0f - far) * output.position.w;
						#endif
					}
				}
				else
				{
					// JEng depth (world z about the screen root, which does not scale z)
					float z = 1.0f - (world.z - _JOrigin.z);

					#if UNITY_REVERSED_Z
						z = 1.0f - z;
					#else
						z = lerp( UNITY_NEAR_CLIP_VALUE, 1.0f, z );
					#endif

					output.position.z = z * output.position.w;

					// JEng space (pixels, centred, y up)
					j = (world.xy - _JOrigin.xy) / _JSpace.xy;
				}

				// The pixel position the C++ pixel shaders saw
				output.jpos = float2( j.x + (_JSpace.z * 0.5f), (_JSpace.w * 0.5f) - j.y );
				output.spos = float4( j.x * (2.0f / _JSpace.z), j.y * (2.0f / _JSpace.w), (_World != 0.0f) ? 0.0f : (world.z - _JOrigin.z), 1.0f );
				output.vpos = float4( input.position, 1.0f );

				output.tex  = input.tex + _UVOffset;		// Original (v down) texture coordinates

				// Tilemap: the sprite UVs are v up, and the heat shader reads the section's vertex positions
				if( _TileMap.x != 0.0f )
				{
					output.vpos = float4( (input.position.xy * _TileMap.xy) + _TileMap.zw, input.position.z, 1.0f );
					output.tex  = float2( input.tex.x, 1.0f - input.tex.y ) + _UVOffset;
				}
				output.rgba = input.rgba;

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

	// SV_POSITION as the C++ sees it: pixels of the swap chain sized buffer, y = 0 at the top. Worked out in
	// the vertex shader from the JEng space position, so the camera viewport and render target do not matter.
	float2 JPos( PixelInputType input )
	{
		return( input.jpos );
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
		float2 p = JPos( input );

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

		Clip_Rect( JPos( input ) );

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

		Clip_Rect( JPos( input ) );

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
		float2 p    = JPos( input );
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
		float2 p    = JPos( input );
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
	// Refactor: tile layer glow outline (JEng_Window.Glow_Outline), after Thrusters 2's Sprites/Outline Glow.
	// The texture is the glow buffer holding the layer's silhouette. A soft halo just outside it (rings of
	// samples, _V12.xy = radius in UV, _V12.z = softness), in _Colour, faded in within half a screen of _PosSize.xy
	// (the player, 0-1 of the screen) as the original glow's SPS_Colour did. Drawn additively.
	// ==========================================================================================================
	#define OUTLINE_DIRS  12
	#define OUTLINE_RINGS 6		// Thrusters 2 uses 3; more rings keep the wider halo smooth

	float4 PS_Outline( PixelInputType input )
	{
		float2 p = JPos( input );

		// Fade in according to range
		float dx = (p.x / _PosSize.z) - _PosSize.x;
		float dy = (p.y / _PosSize.w) - _PosSize.y;
		float r  = sqrt( dx*dx + dy*dy );

		clip( r > 0.5f ? -1 : 1 );

		r = 1.0f - (r * 2.0f);

		float centre = Sample_Texture( input.tex ).a;
		float glow   = 0.0f;

		[unroll]
		for( int ring=1; ring<=OUTLINE_RINGS; ring++ )
		{
			float  t      = ring / (float)OUTLINE_RINGS;
			float  weight = 1.0f - (_V12.z * t);
			float2 radius = _V12.xy * t;

			[unroll]
			for( int d=0; d<OUTLINE_DIRS; d++ )
			{
				float  a   = (d * (6.2831853f / OUTLINE_DIRS)) + (ring * 0.26f);		// stagger the rings
				float2 dir = float2( cos( a ), sin( a ) );

				glow = max( glow, Sample_Texture( input.tex + (dir * radius) ).a * weight );
			}
		}

		// Only outside the layer's own pixels
		float alpha = glow * (1.0f - centre) * r;

		return( float4( _Colour.rgb * alpha, alpha ) );
	}

	// ==========================================================================================================
	// sprite shockwave.ps
	// ==========================================================================================================
	float4 PS_Shockwave( PixelInputType input )
	{
		float  radius, thickness_ratio, shockwave;
		float2 uv, disp_dir, offset;
		float4 texture_colour;
		float2 p    = JPos( input );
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
	// Enhancement: a warm light round each blast, after Thrusters 2's BlastLight. It lights what is solid (the
	// rock, ships, buildings), by the colour already there; additive draws (glows, shots, fire) are left alone.
	// ==========================================================================================================
	float4 Blast_Lit( float4 colour, float2 p )
	{
		if( (_World == 0.0f) || (_DstBlend == 1.0f) )
			return( colour );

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

	// ==========================================================================================================
	// Enhancement: scorch marks. Rock only (Tilemap draws in the world), at the depth of what blew up.
	// ==========================================================================================================
	// Smooth random blotches, 0..1, with no direction to them
	float Hash( float2 p )
	{
		return( frac( sin( dot( p, float2( 127.1f, 311.7f ) ) ) * 43758.5453f ) );
	}

	float Blotch( float2 p )
	{
		float2 i = floor( p ), f = frac( p );

		f = f * f * (3.0f - (2.0f * f));

		return( lerp( lerp( Hash( i ),                    Hash( i + float2( 1.0f, 0.0f ) ), f.x ),
		              lerp( Hash( i + float2( 0.0f, 1.0f ) ), Hash( i + float2( 1.0f, 1.0f ) ), f.x ), f.y ) );
	}

	float4 Scorched( float4 colour, PixelInputType input )
	{
		if( (_World == 0.0f) || (input.tile == 0.0f) || (_DstBlend == 1.0f) )
			return( colour );

		float soot = 0.0f, ember = 0.0f;

		for( int i=0; i<_ScorchCount; i++ )
		{
			float2 d = input.wpos.xy - _Scorches[ i ].xy;
			float  r = length( d ) / _Scorches[ i ].w;

			if( (r >= 1.4f) || (abs( input.wpos.z - _Scorches[ i ].z ) > 0.25f) )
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

	// ==========================================================================================================
	float4 Sprite_PixelShader( PixelInputType input ) : SV_TARGET
	{
		[branch] switch( _PShader )
		{
			case 1:  return( Blast_Lit( Scorched( PS_Lightmap( input ), input ), input.jpos ) );
			case 2:  return( PS_Colour   ( input ) );
			case 3:  return( PS_Blur     ( input ) );
			case 4:  return( PS_Blur_More( input ) );
			case 5:  return( PS_Distort  ( input ) );
			case 6:  return( Blast_Lit( Scorched( PS_Heat( input ), input ), input.jpos ) );
			case 7:  return( PS_Sine_V   ( input ) );
			case 8:  return( PS_Non_Zero ( input ) );
			case 9:  return( PS_Liquid   ( input ) );
			case 10: return( PS_Shockwave( input ) );
			case 11: return( PS_Outline  ( input ) );
			default: return( Blast_Lit( Scorched( PS_Normal( input ), input ), input.jpos ) );
		}
	}

			ENDHLSL
		}
	}
}
