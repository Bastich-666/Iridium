// --------------------------------------------------------------------------------------------------------------
// Port of Object.h / Object.cpp
//
// Original: Iridium (c) J.S.Roberts 2016 - 2019
// Description: System abstract bass object class
// --------------------------------------------------------------------------------------------------------------

using static Iridium.AppDefs;
using static Iridium.MiscMath;
using static Iridium.SpriteDefs;
using static Iridium.OType;
using static Iridium.GFX_Types;
using static Iridium.BType;

namespace Iridium
{
	// ==============================================================================================================
	public class Anim
	{
		public Sprite m_gfx;
		public bool   m_update;
		public int    m_frame;
		public float  m_rate;
		public uint   m_exclude;
		public Timer  m_timer = new Timer();
		public Anim   m_next;

		public Anim()
		{
			m_gfx     = null;
			m_update  = true;
			m_frame   = 0;
			m_rate    = 0.0f;
			m_exclude = 1;

			m_timer.Reset();

			m_next    = null;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play( Sprite gfx, float rate, int frame = 0, bool update = true, uint exclude = 0 )
		{
			m_gfx     = gfx;
			m_update  = update;
			m_exclude = exclude + 1;

			Play( rate, frame );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Play( float rate, int frame = 0 )
		{
			m_rate  = rate;
			m_frame = frame;

			m_timer.Reset();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Update( float tscale )
		{
			if( m_rate > 0.0f )
			{
				if( m_gfx != null )
				{
					if( m_update )
					{
						if( m_timer.Expired() )
						{
							m_timer.Set_Seconds( m_rate );

							int nf = m_gfx.Get_Num_Cells() - (int)m_exclude;

							if( nf > 0 )
							{
								m_frame++;

								while( m_frame >= nf )
								{
									m_frame -= nf;
								}
							}
							else
							{
								m_frame = 0;
							}
						}
					}

					return( true );
				}
			}

			return( false );
		}
	}

	// ==============================================================================================================
	// Base object class
	//
	// A Unity component since refactor Phase 4c, made and given back by Objects. Since Phase 5 step 5 an object in
	// the game's list updates itself (Update > Step > Tick) on the shared Game_Clock.
	// ==============================================================================================================
	public class Object : UnityEngine.MonoBehaviour
	{
		// The game's objects compare by reference, as the C++ pointers did. (Unity's == would also take an
		// object whose component has been given back for null, and costs more.)
		public static bool operator ==( Object a, Object b )    { return( ReferenceEquals( a, b ) ); }
		public static bool operator !=( Object a, Object b )    { return( !ReferenceEquals( a, b ) ); }
		public override bool Equals( object o )                 { return( ReferenceEquals( this, o ) ); }
		public override int  GetHashCode()                      { return( System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode( this ) ); }

		public string   m_name;
		public uint     m_id;
		public OType    m_type;
		public Sprite   m_gfx;
		public RGBA     m_colour;
		public int      m_icell, m_cell;
		public v2d      m_isize, m_size;
		public v2d      m_ipos, m_pos, m_osp;
		public float    m_irot, m_rot;
		public float    m_iscale, m_scale;
		public bool     m_remove;
		public bool     m_clipped;
		public Timer    m_timer = new Timer();
		public Anim     m_anims;
		public Object   m_parent;
		public Object[] m_inform = new Object[ MAX_Inform ];
		public Object   m_next;
		public uint     m_drop_credits;
		public bool     m_disable;
		public bool     m_critical;			// If this is destroyed it can potentually split an assembly (pre calc lookup)

		// In the game's list (Game_Objects), so it updates itself; the last Game_Clock frame it stepped in
		[System.NonSerialized] public bool m_listed;
		[System.NonSerialized] public int  m_ticked;

		void Update()
		{
			Step();
		}

		// One frame of the object, once, if the game's clock is running. An object that flagged itself leaves the
		// list here and is released after the objects have run (Game_Objects.Release_Removed).
		public void Step()
		{
			if( !m_listed || !Game_Clock.s_running || (m_ticked == Game_Clock.s_frame) )
				return;

			App app = App.app;

			// The level was left earlier in the frame
			if( app.m_level.m_current == null )
				return;

			m_ticked = Game_Clock.s_frame;

			Tick( Game_Clock.s_tscale );

			if( m_remove && (app.m_level.m_current != null) )
				app.m_objects.Unlink( this );
		}

		// The constructor (Object::Object and each derived class's): Objects.Make calls it once the object exists.
		// A derived class calls base.On_Make() first, so the order is the C++ constructor order.
		public virtual void On_Make()
		{
			m_name    = null;
			m_id      = 0xffffffff;
			m_type    = O_Invalid;
			m_gfx     = null;
			m_colour  = RGBA.WHITE;

			m_icell   = -1;
			m_cell    = 0;
			m_isize   =
			m_size    = new v2d(0,0);
			m_ipos    =
			m_pos     =
			m_osp     = new v2d( -1000.0f, 0.0f );
			m_irot    =
			m_rot     = 0.0f;
			m_iscale  =
			m_scale   = 1.0f;
			m_remove  = false;
			m_clipped = false;

			m_timer.Reset();

			m_anims  = null;

			m_parent = null;

			for( uint i=0; i<MAX_Inform; i++ )
				m_inform[ i ] = null;

			m_next   = null;

			m_drop_credits = 0;
			m_disable  = false;
			m_critical = false;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual bool Colide( Object o )
		{
			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Object::Update (named Tick so it is not taken for Unity's Update message)
		public virtual void Tick( float tscale )
		{
			m_osp = App.app.Get_OSP( m_pos, m_scale );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Refactor Phase 5 (transform sync): the GameObject stands in the game world (Game_World, the one place game
		// and world space meet) where the world camera sees it at the screen position it was drawn at (m_osp), at
		// the depth of its m_scale. The z rotation is m_rot (radians, anticlockwise on screen as JEng's rotate); the
		// depth does what the scale did, so the transform's scale is 1. Only the Transform is written, never a game
		// field. Objects.Sync_Transforms calls it once a frame, after the frame is drawn, while a level is in the
		// world. A family whose drawing differs can override it.
		// The renderers on the object's prefab, for the families that draw with them
		[System.NonSerialized] public Object_Picture m_picture;

		// The glow as a shot is fired (turrets, path walkers). A shot is fired in an update, before the frame is shown,
		// so it is held for that frame
		float m_flash_size;
		int   m_flash_frame = -1;

		public void Flash( float size )
		{
			m_flash_size  = size;
			m_flash_frame = Game_World.s_frame;
		}

		public void Show_Flash()
		{
			if( (m_flash_frame == Game_World.s_frame) && !ReferenceEquals( m_picture, null ) )
				m_picture.Keep( App.app.m_gfx[ GFX_Glow ], 0, m_osp, new v2d( m_flash_size, m_flash_size ), 0.0f, RGBA.RED, Anchor.Centre,
				                Blend.Add );
		}

		// An object whose picture is the same wherever it is seen shows it here, every frame it is near the screen
		// (after Sync_Transform, from Objects.Sync_Transforms)
		public virtual void Update_Look()
		{
		}

		// Nothing this object draws itself can reach the screen: its frames are centred on m_osp, none much wider
		// than its size (the margin allows for tall cells, the silo's scale and the launcher's glow)
		public bool Off_Screen()
		{
			float reach = 0.35f + (2.0f * UnityEngine.Mathf.Max( UnityEngine.Mathf.Abs( m_size.x ), UnityEngine.Mathf.Abs( m_size.y ) )
			                            * UnityEngine.Mathf.Max( 1.0f, UnityEngine.Mathf.Abs( m_scale ) ));

			return( (UnityEngine.Mathf.Abs( m_osp.x - 0.5f ) > (0.5f + reach)) || (UnityEngine.Mathf.Abs( m_osp.y - 0.5f ) > (0.5f + reach)) );
		}

		public virtual void Sync_Transform()
		{
			UnityEngine.Transform t = transform;

			t.SetLocalPositionAndRotation( Game_World.From_Screen( m_osp, Game_World.Depth_K( m_scale ) ),
			                               UnityEngine.Quaternion.Euler( 0.0f, 0.0f, m_rot * UnityEngine.Mathf.Rad2Deg ) );
			t.localScale = UnityEngine.Vector3.one;
		}

#if UNITY_EDITOR
		// Refactor Phase 5: until the objects draw themselves, a wire circle the size of the sprite shows each one in
		// the Scene view where it stands in the game world (a screen unit is Units() / k world units at its depth)
		void OnDrawGizmos()
		{
			if( !Game_World.Active() || m_remove )
				return;

			float r = 0.5f * UnityEngine.Mathf.Max( m_size.x, 0.005f ) * Game_World.Units() / Game_World.Depth_K( m_scale );

			UnityEngine.Gizmos.color = UnityEngine.Color.yellow;
			UnityEngine.Gizmos.DrawWireSphere( transform.position, r );
		}
#endif

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// Keeps the object's pictures as they are seen in view: on the ground, as part of an assembly, in the air
		// (App.Show_Game calls it for each view the object is seen in, and an assembly for its parts and what is
		// mounted on them)
		public void Show_As( Draw_Order.View view )
		{
			if( !ReferenceEquals( m_picture, null ) )
				m_picture.m_view = view;

			Show( view );
		}

		// The pictures of an object that has any to keep for where it is seen
		protected virtual void Show( Draw_Order.View view )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		// The object's game state that follows the frame's updates and collisions, and that the radar, the smoke and
		// the next updates read: what counts as off the screen, the invulnerability. App.Settle_Objects calls it
		// before the frame is shown; showing only reads
		public virtual void Settle()
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Remove( Object nme )
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public void Add_Anim( Sprite sprite, float rate, int frame = 0, bool update = true, uint exclude = 0 )
		{
			Anim anim;

			if( m_anims != null )
			{
				Anim here = m_anims;

				while( here.m_next != null )
				{
					here = here.m_next;
				}

				anim = here.m_next = new Anim();
			}
			else
			{
				anim = m_anims = new Anim();
			}

			// ORIGINAL BUG: exclude is not passed on, so the anim always uses the default exclude of 0 (+1)
			anim.Play( sprite, rate, frame, update );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual Timer Get_Timer()
		{
			return( m_timer );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Add_Explosion( uint count, v2d rate, v2d offset, v2d force, v2d sprite )
		{
			uint  i;
			v2d   v, p;
			float a;

			for( i=0; i<count; i++ )
			{
				v = new v2d(0.0f, frand( force.x, force.y) );
				v.Rotate( frand() * D360 );

				a = frand( rate.x, rate.y ) / 60.0f;
				p = m_pos + (m_size * frand( offset.x, offset.y ));

				App.app.m_explosions.Add( GFX_Explosion, GFX_Glow, a, p, sprite, v, m_scale );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Inform_All()
		{
			uint i, j;

			for( i=0; i<MAX_Inform; i++ )
			{
				if( m_inform[ i ] != null )
				{
					for( j=0; j<MAX_NME; j++ )
					{
						if( App.app.m_spawner.m_nme[j] == m_inform[ i ] )
						{
							m_inform[ i ].Remove( this );

							break;
						}
					}
				}
			}

			if( m_parent != null )
			{
				m_parent.Remove( this );
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Inform_Add( Object obj )
		{
			if( obj == this )
			{
				return;
			}

			uint i;

			for( i=0; i<MAX_Inform; i++ )
			{
				if( m_inform[ i ] == obj )
				{
					return;
				}
			}

			for( i=0; i<MAX_Inform; i++ )
			{
				if( m_inform[ i ] == null )
				{
					m_inform[ i ] = obj;
					return;
				}
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual v2d Find_Chain_Offset()
		{
			v2d    off = new v2d(0,0);
			Object obj = this;

			while( obj.m_parent != null )
			{
				obj = obj.m_parent;

				if( obj.m_parent == null )
				{
					off += obj.m_pos;
				}
				else
				{
					off += obj.m_ipos;
				}
			}

			return( off );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public bool Ground_Based()
		{
			if( m_parent == null )
				return( true );

			Object here = m_parent;

			while( here != null )
			{
				if( (here.m_type == O_NME_Asm) || (here.m_type == O_NME_Asm_Object) )
					return( false );

				here = here.m_parent;
			}

			return( true );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Locate( v2d off, float zr )
		{
			m_pos = off;
			m_rot = zr;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Kill()
		{
			Drop_Credits();
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Drop_Credits()
		{
			if( m_drop_credits > 0 )
			{
				App.app.m_awards.Add_Bonus( GFX_Bonus, B_Credit, (float)m_drop_credits, m_pos, 0.045f, new v2d(0,0) );

				m_drop_credits = 0;
			}
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual string Get_Info()
		{
			return( "\"" + (int)m_id + "\" \"Object\" \"" + m_name + "\"" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public static string Get_Type_Desc( OType type )
		{
			switch( type )
			{
				case O_Player:             return( "Player"      );
				case O_NME_Launcher:       return( "Launcher"    );
				case O_NME_Turret:         return( "Turret"      );
				case O_NME_Engine:         return( "Engine"      );
				case O_NME_Pusher:         return( "Pusher"      );
				case O_NME_Silo:           return( "Silo"        );
				case O_NME_Path_Walker:    return( "Path Walker" );
				case O_NME_Path:           return( "Path"        );
				case O_NME_Laser_Wall:     return( "Laser Wall"  );
				case O_NME_Structure:      return( "Structure"   );
				case O_NME_Mine:           return( "Mine"        );
				case O_NME_Greeble:        return( "Greeble"     );
				case O_NME_Asm_Object:     return( "Asm_Object"  );
				case O_NME_Asm:            return( "Asmembly"    );
			}

			return( "Unknown" );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Set_Name( string name )
		{
			m_name = name;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Set_Cell( int val )
		{
			if( val < 0 )
			{
				m_cell = 0;
				return;
			}

			if( m_gfx != null )
			{
				int max = m_gfx.Get_Num_Cells();

				if( val >= max )
				{
					m_cell = max-1;
					return;
				}
			}

			m_cell = val;
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Pause()
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Resume()
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual uint Get_Value()
		{
			return( 0 );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Find_Refs()
		{
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual bool Clipped()
		{
			Object o = this;

			while( o.m_parent != null )
			{
				o = o.m_parent;

				if( o.m_clipped || o.m_disable )
					return( true );
			}

			return( false );
		}

		// - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - -
		public virtual void Set_Scale( float scale )
		{
			m_scale = scale;
		}
	}
}
