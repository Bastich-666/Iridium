// --------------------------------------------------------------------------------------------------------------
// Enhancement (James, 2026-12-23): chunks that tumble out of the bigger blasts, glowing hot at first and cooling
// to dark rock and metal as they fade.
//
// One pooled mesh of jagged little polygons in the game world, drawn over the fireballs. Look only: nothing in
// the game reads them, they hit nothing, and their randomness is Unity's, not the game's.
// --------------------------------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Iridium
{
	public static class Effect_Debris
	{
		// The smallest explosion that throws chunks, in screen widths (James, 2026-12-24): a bigger enemy or an object of
		// that size. Rocket and missile hits (0.05, homing 0.08, enemy rockets up to 0.1) and small craft are under it
		public const float MIN_BLAST = 0.149f;

		// The narrowest object that throws them (James, 2026-12-25: medium or larger), in screen widths. Small
		// structures and assembly parts have explosions big enough to pass MIN_BLAST
		public const float MIN_OBJECT = 0.099f;

		const int   MAX_CHUNKS = 160;		// full: the oldest goes
		const int   CORNERS    = 5;
		const float DRAG       = 1.1f;		// speed lost, per second
		const float COOL       = 0.45f;		// the part of its life a chunk glows for
		const float FADE       = 0.3f;		// the last part of its life it fades over

		struct Chunk
		{
			public Vector3 pos, vel;		// world units
			public float   angle, spin, size, age, life;
			public float   shade;			// how light its cold colour is
			public Vector4 shape_a;			// the corners' distances from the middle
			public float   shape_b;
		}

		static readonly Color HOT  = new Color( 1.0f, 0.62f, 0.18f );
		static readonly Color COLD = new Color( 0.30f, 0.26f, 0.23f );

		static Chunk[]       s_chunks = new Chunk[ MAX_CHUNKS ];
		static int           s_count;
		static Mesh          s_mesh;
		static MeshRenderer  s_renderer;
		static Material      s_material;
		static List<Vector3> s_verts   = new List<Vector3>();
		static List<Color>   s_colours = new List<Color>();
		static List<int>     s_tris    = new List<int>();

		public static void Clear()
		{
			s_count = 0;

			if( s_renderer != null )
				s_renderer.enabled = false;
		}

		// pos: where it blew up, vec: how that was moving (a frame), scale: its game depth, size: the blast's size
		// in screen widths
		public static void Burst( v2d pos, v2d vec, float scale, float size )
		{
			if( !Game_World.Active() )
				return;

			v2d     osp   = App.app.Get_OSP( pos, scale ) + new v2d(0.5f,0.5f);
			float   k     = Game_World.Depth_K( scale ) * Game_World.OVER;
			float   unit  = Game_World.Units() / k;			// a screen width there
			Vector3 at    = Game_World.From_Screen( osp, k );
			Vector3 carry = new Vector3( vec.x, -vec.y, 0.0f ) * (30.0f * unit);		// half of what it had, a second
			int     count = Mathf.Clamp( Mathf.RoundToInt( size * 90.0f ), 3, 14 );

			for( int c=0; c<count; c++ )
			{
				int slot = s_count;

				if( s_count < MAX_CHUNKS )
					s_count++;
				else
				{
					slot = 0;

					for( int i=1; i<MAX_CHUNKS; i++ )
					{
						if( (s_chunks[ i ].age / s_chunks[ i ].life) > (s_chunks[ slot ].age / s_chunks[ slot ].life) )
							slot = i;
					}
				}

				float a     = Random.value * Mathf.PI * 2.0f;
				float speed = Random.Range( 0.12f, 0.46f ) * unit;

				s_chunks[ slot ] = new Chunk
				{
					pos     = at,
					vel     = (new Vector3( Mathf.Cos( a ), Mathf.Sin( a ), 0.0f ) * speed) + carry,
					angle   = Random.value * Mathf.PI * 2.0f,
					spin    = Random.Range( -9.0f, 9.0f ),
					size    = Random.Range( 0.005f, 0.012f ) * unit,
					life    = Random.Range( 0.7f, 1.6f ),
					shade   = Random.Range( 0.7f, 1.35f ),
					shape_a = new Vector4( Random.Range( 0.5f, 1.4f ), Random.Range( 0.4f, 1.0f ), Random.Range( 0.6f, 1.3f ), Random.Range( 0.4f, 1.0f ) ),
					shape_b = Random.Range( 0.5f, 1.2f ),
				};
			}
		}

		// Once a frame: moves the chunks (not while paused) and rebuilds the mesh, at its place in the world's draws
		public static void Tick( float seconds, bool shown, Transform parent, Draw_Order.Place place )
		{
			for( int i=s_count-1; i>=0; i-- )
			{
				s_chunks[ i ].age   += seconds;
				s_chunks[ i ].pos   += s_chunks[ i ].vel * seconds;
				s_chunks[ i ].vel   *= Mathf.Max( 0.0f, 1.0f - (DRAG * seconds) );
				s_chunks[ i ].angle += s_chunks[ i ].spin * seconds;

				if( s_chunks[ i ].age >= s_chunks[ i ].life )
					s_chunks[ i ] = s_chunks[ --s_count ];
			}

			if( !shown || (s_count == 0) || !Make( parent ) )
			{
				if( s_renderer != null )
					s_renderer.enabled = false;

				return;
			}

			s_verts.Clear();
			s_colours.Clear();
			s_tris.Clear();

			for( int i=0; i<s_count; i++ )
			{
				Chunk h     = s_chunks[ i ];
				float t     = h.age / h.life;
				Color body  = Color.Lerp( HOT, COLD * h.shade, Mathf.Clamp01( t / COOL ) );
				int   first = s_verts.Count;

				body.a = Mathf.Clamp01( (1.0f - t) / FADE );

				for( int c=0; c<CORNERS; c++ )
				{
					float a = h.angle + ((c * Mathf.PI * 2.0f) / CORNERS);
					float r = h.size * ((c < 4) ? h.shape_a[ c ] : h.shape_b);

					s_verts.Add( h.pos + new Vector3( Mathf.Cos( a ) * r, Mathf.Sin( a ) * r, 0.0f ) );

					// One side catches the light, so it can be seen to turn
					Color face = (c < 2) ? (body * 1.7f) : body;

					face.a = body.a;
					s_colours.Add( face );
				}

				for( int c=1; c<CORNERS-1; c++ )
				{
					s_tris.Add( first );
					s_tris.Add( first + c + 1 );
					s_tris.Add( first + c );
				}
			}

			s_mesh.Clear();
			s_mesh.SetVertices( s_verts );
			s_mesh.SetColors( s_colours );
			s_mesh.SetUVs( 0, new Vector2[ s_verts.Count ] );
			s_mesh.SetTriangles( s_tris, 0 );
			s_mesh.RecalculateBounds();

			s_renderer.sortingLayerID = place.Layer_ID;
			s_renderer.sortingOrder   = place.order;
			s_renderer.enabled        = true;
		}

		static bool Make( Transform parent )
		{
			if( s_renderer != null )
				return( true );

			// The smoke's shader (Sprites/Default) with its own plain white texture
			Material smoke = GameData.Get().m_smoke_puff;

			if( smoke == null )
				return( false );

			s_material           = new Material( smoke.shader );
			s_material.name      = "Iridium Debris";
			s_material.hideFlags = HideFlags.DontSave;

			s_material.mainTexture = Texture2D.whiteTexture;

			GameObject go = new GameObject( "Debris" );

			go.hideFlags = HideFlags.DontSave;
			go.transform.SetParent( parent, false );

			if( Game_World.World_Layer() >= 0 )
				go.layer = Game_World.World_Layer();

			s_mesh           = new Mesh();
			s_mesh.name      = "Iridium Debris";
			s_mesh.hideFlags = HideFlags.DontSave;
			s_mesh.MarkDynamic();

			go.AddComponent<MeshFilter>().sharedMesh = s_mesh;

			s_renderer                      = go.AddComponent<MeshRenderer>();
			s_renderer.sharedMaterial       = s_material;
			s_renderer.shadowCastingMode    = ShadowCastingMode.Off;
			s_renderer.receiveShadows       = false;
			s_renderer.lightProbeUsage      = LightProbeUsage.Off;
			s_renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

			return( true );
		}
	}
}
