// --------------------------------------------------------------------------------------------------------------
// Something placed in a level prefab (refactor Phase 3e): what was a TMX map object. Enemies (Level_Spawn and its
// kinds) and the level markers (Level_Coll, Level_Checkpoint, Level_Exit) derive from it.
//
// Units are the TMX map's pixels (64 per tile, y down), so the game's maths stays as it was. The object sits under
// a "Spawns" transform of its object layer whose scale maps pixels onto the Tilemaps, and its local position is
// (x, -y) in pixels of its handle: the TMX position (the object's top left) plus Handle_Offset, the middle of its
// sprite for an enemy drawn there. Exact both ways. Polygon and path points are kept as offsets from the object, the values the
// .tmx file holds; the game adds the position to them the way the TMX parser did (Build_Poly), so the result is
// bit for bit the same.
//
// Rotation and size stay as fields (a transform rotation would not give the radians back exactly); the gizmo
// shows them.
// --------------------------------------------------------------------------------------------------------------

using UnityEngine;

namespace Iridium
{
	public abstract class Level_Placed : MonoBehaviour
	{
		public uint      m_id;				// the TMX object id (tasks, checkpoints and delay links refer to it)
		public Vector2   m_size;				// pixels
		public float     m_rot;				// as the TMX parser gave it
		public float     m_scale = 1.0f;		// "scale" property
		public uint      m_drop_credits;		// "credits" property
		public Vector2[] m_points;			// polygon points, offsets from the object in pixels (y down); paths use their spline

		[System.NonSerialized] public bool m_live;		// in the level copy, with its enemy on it (Objects)

		// ----------------------------------------------------------------------------------------------------------
		// Where the Scene view's handle stands, from the TMX position (pixels, y down). It depends on the size and
		// rotation, so set those before Set_Pixel_Pos.
		public virtual v2d Handle_Offset()
		{
			return( new v2d( 0.0f, 0.0f ) );
		}

		// What a float handle cannot hold of the TMX position (under a thousandth of a pixel), so that it reads back
		// bit for bit
		[SerializeField, HideInInspector]
		Vector2 m_handle_rest;

		// The TMX object position (pixels, y down)
		public v2d Pixel_Pos()
		{
			Vector3 p = transform.localPosition;
			v2d     o = Handle_Offset();

			// Rounded to float before the remainder goes on (Mono may hold the difference more precisely)
			float x = (float)(p.x - o.x);
			float y = (float)(-p.y - o.y);

			return( new v2d( (float)(x + m_handle_rest.x), (float)(y + m_handle_rest.y) ) );
		}

		public void Set_Pixel_Pos( float x, float y )
		{
			v2d o = Handle_Offset();

			transform.localPosition = new Vector3( x + o.x, -(y + o.y), 0.0f );

			m_handle_rest = new Vector2();

			v2d back = Pixel_Pos();

			m_handle_rest = new Vector2( x - back.x, y - back.y );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The polygon's points as offsets (pixels, y down); paths override this to read their spline
		public virtual int Point_Count()
		{
			return( (m_points != null) ? m_points.Length : 0 );
		}

		public virtual Vector2 Point( int i )
		{
			return( m_points[ i ] );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The polygon as the TMX parser built it: each point is its offset plus the object position (Build_Poly)
		public Poly Make_Poly()
		{
			Poly poly = new Poly();
			int  n    = Point_Count();

			if( n > 0 )
			{
				v2d pos = Pixel_Pos();

				poly.Setup( (uint)n );

				for( int i=0; i<n; i++ )
				{
					Vector2 o = Point( i );
					v3d     v = new v3d( o.x, 0.0f, o.y );

					v.x += pos.x;
					v.z += pos.y;

					poly.Set_Point( (uint)i, v );
				}
			}

			return( poly );
		}

		// ----------------------------------------------------------------------------------------------------------
		// TMX_Object_Ex::Get_Centre: the mean of the polygon points, or the position if there are none
		public static v2d Get_Centre( Poly poly, v2d pos )
		{
			if( poly.m_count > 0 )
			{
				uint i;
				v2d  c;
				v3d  d;

				for( i=0, c=new v2d(0,0); i<poly.m_count; i++ )
				{
					d  = poly.Get_Point( i );
					c += new v2d( d.x, d.z );
				}

				c /= (float)poly.m_count;

				return( c );
			}

			return( pos );
		}

#if UNITY_EDITOR
		// ----------------------------------------------------------------------------------------------------------
		// A token of a packed settings string (CFile::Get_String as the setup code called it); "" if there is none
		public static uint Token( string s, int index, uint size, out string buf )
		{
			return( CFile.Get_String( s, (uint)s.Length, index, out buf, size, CF_Mode.CFM_Standard ) );
		}
#endif

		// ----------------------------------------------------------------------------------------------------------
		protected virtual Color Gizmo_Colour()
		{
			return( new Color( 1.0f, 0.6f, 0.1f, 0.8f ) );
		}

		void OnDrawGizmos()
		{
			// The enemy itself is here now
			if( m_live )
				return;

#if UNITY_EDITOR
			// Refactor Phase 5 step 4: an enemy with a preview frame is drawn as that frame, without the box
			// (Enemy_Preview.Draw is editor only)
			Level_Spawn spawn = this as Level_Spawn;

			if( (spawn != null) && Enemy_Preview.Draw( spawn ) )
				return;
#endif

			Gizmos.color  = Gizmo_Colour();
			Gizmos.matrix = transform.parent != null ? transform.parent.localToWorldMatrix : Matrix4x4.identity;

			v2d     tl = Pixel_Pos();
			Vector3 p  = new Vector3( tl.x, -tl.y, 0.0f );
			int     n  = Point_Count();

			if( this is Level_Path_Spawn )
			{
				// Refactor Phase 5: Bezier Solution draws a path's curve (the one the ships fly)
			}
			else if( n > 1 )
			{
				for( int i=0; i<n - 1; i++ )
				{
					Vector2 a = Point( i ), b = Point( i + 1 );

					Gizmos.DrawLine( p + new Vector3( a.x, -a.y, 0.0f ), p + new Vector3( b.x, -b.y, 0.0f ) );
				}
			}
			else
			{
				Vector3 c = p + new Vector3( m_size.x * 0.5f, -m_size.y * 0.5f, 0.0f );

				Gizmos.DrawWireCube( c, new Vector3( Mathf.Max( m_size.x, 16.0f ), Mathf.Max( m_size.y, 16.0f ), 0.0f ) );
			}
		}
	}
}
