// --------------------------------------------------------------------------------------------------------------
// The look of a scorch mark (Effect_Scorch), shared by the tile layers (Iridium/Tile) and the hulls of the
// assemblies (Iridium/Object): a ragged dark patch with an orange glow while it is new.
// --------------------------------------------------------------------------------------------------------------

#ifndef IRIDIUM_SCORCH_INCLUDED
#define IRIDIUM_SCORCH_INCLUDED

float Scorch_Hash( float2 p )
{
	return( frac( sin( dot( p, float2( 127.1f, 311.7f ) ) ) * 43758.5453f ) );
}

// Smooth random blotches, 0..1, with no direction to them
float Scorch_Blotch( float2 p )
{
	float2 i = floor( p ), f = frac( p );

	f = f * f * (3.0f - (2.0f * f));

	return( lerp( lerp( Scorch_Hash( i ),                          Scorch_Hash( i + float2( 1.0f, 0.0f ) ), f.x ),
	              lerp( Scorch_Hash( i + float2( 0.0f, 1.0f ) ),   Scorch_Hash( i + float2( 1.0f, 1.0f ) ), f.x ), f.y ) );
}

// How much of a mark is at d from its middle: 1 in the middle, 0 outside. The edge is ragged, differently by seed
float Scorch_Shade( float2 d, float radius, float seed )
{
	float r = length( d ) / radius;

	if( r >= 1.4f )
		return( 0.0f );

	float a = atan2( d.y, d.x );

	r *= 1.0f + (0.18f * sin( (a * 5.0f) + seed )) + (0.12f * sin( (a * 11.0f) - (seed * 2.0f) )) + (0.45f * (Scorch_Blotch( (d * 9.0f) + seed ) - 0.5f));

	return( 1.0f - smoothstep( 0.35f, 1.0f, r ) );
}

float4 Scorch_Apply( float4 colour, float soot, float ember )
{
	// The glow follows the surface's own light and shade
	float3 glow = float3( 1.0f, 0.4f, 0.09f ) * (((colour.rgb * 1.6f) + 0.05f) * ember);

	colour.rgb *= 1.0f - (0.78f * soot);
	colour.rgb += glow;

	return( colour );
}

#endif
