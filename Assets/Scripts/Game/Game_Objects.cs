// --------------------------------------------------------------------------------------------------------------
// Game_Objects (refactor Phase 5 step 3): the game's object list, a service App owns and runs (App.m_objects).
// It was App's m_active with Update_Objects, Find_Object, Add_Object and Clear_Objects (C++ App.cpp).
//
// The list is the C++ one: a linked list through Object.m_next in the order the objects joined it, the player
// first (Set_Player). App ticks it in that order (Tick) until the swap to Update() (Phase 5 step 5), and the
// draw passes walk it from m_first. An object flagged m_remove leaves the list on its tick and is given back
// (Objects.Release).
// --------------------------------------------------------------------------------------------------------------

namespace Iridium
{
	public class Game_Objects
	{
		public Object m_first;				// the head of the list: the player

		// ----------------------------------------------------------------------------------------------------------
		// The player heads the list (App's constructor)
		public void Set_Player( Object player )
		{
			m_first = player;
		}

		// ----------------------------------------------------------------------------------------------------------
		// Update / Remove from the active list (C++ App::Update_Objects)
		public void Tick( float tscale )
		{
			Object l, o;

			l = null;
			o = m_first;

			while( o != null )
			{
				o.Tick( tscale );

				if( App.app.m_level.m_current == null )
					break;

				if( o.m_remove )
				{
					if( l == null )
					{
						m_first  = o.m_next;
						o.m_next = null;
						Objects.Release( o );		// delete o
						o = m_first;
					}
					else
					{
						l.m_next = o.m_next;
						o.m_next = null;
						Objects.Release( o );		// delete o
						o = l.m_next;
					}
				}
				else
				{
					l = o;
					o = o.m_next;
				}
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// C++ App::Find_Object
		public Object Find( uint id )
		{
			Object o;

			o = m_first;

			while( o != null )
			{
				if( o.m_id == id )
				{
					return( o );
				}

				o = o.m_next;
			}

			return( null );
		}

		// ----------------------------------------------------------------------------------------------------------
		// At the end of the list (C++ App::Add_Object)
		public void Add( Object o )
		{
			if( o.m_next != null )
			{
				App.Error( true, "Error!!! Adding object with next pointer already set!!!\n" );
			}

			if( m_first == null )
			{
				m_first = o;
			}
			else
			{
				Object h = m_first;

				while( h.m_next != null )
				{
					h = h.m_next;
				}

				h.m_next = o;
			}
		}

		// ----------------------------------------------------------------------------------------------------------
		// Every object but the player (C++ App::Clear_Objects)
		public void Clear()
		{
			Object h, n;

			// Not first entry as thats the player
			h = m_first.m_next;

			// All other objects
			while( h != null )
			{
				n = h.m_next;
				h.m_next = null;
				Objects.Release( h );		// delete h
				h = n;
			}

			// Clear players next pointer
			m_first.m_next = null;

			// Refactor Phase 4c: and the objects the level made that never joined the list (see Objects)
			Objects.Release_All_But( m_first );
		}
	}
}
