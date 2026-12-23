// --------------------------------------------------------------------------------------------------------------
// Path_Preview (refactor Phase 5, James 2026-12-20): where the ships of a path, formation or assembly are at a time,
// for the Scene view preview (Enemy_Preview draws them, Editor/PathTimeOverlay.cs has the time slider).
//
// They fly the game's own curve (Path_Curve.From_Spawn's), stepped as the game steps them:
//   - Paths and formations: NME_Path.Setup_Children and Tick. Every batch, a lap taking the path's duration.
//   - Assemblies: NME_Asm.Tick and NME_Asm_Part / NME_Asm_Object.Update_Hierarchy at full engine power. A part that
//     faces its heading takes it from its movement since the last frame, so the last few frames before the time are
//     stepped; the first starts from a last position of 0,0, as the game does, which is the heading an assembly
//     that does not move (speed 0) keeps.
//
// The time is seconds since the path set off: its delay, and what it waits for or stops at, are left out. Change the
// movement in those classes and it has to change here.
//
// Builds leave it out (UNITY_EDITOR).
// --------------------------------------------------------------------------------------------------------------

#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using static Iridium.MiscMath;

namespace Iridium
{
	// A ship of a path (m_craft) or a sprite of an assembly (m_object); m_pos in game units (screen widths)
	public struct Path_Ship
	{
		public Craft_Type     m_craft;			// null: no variant for it (the place in the batch is kept)
		public Asm_Object_Def m_object;
		public v2d            m_pos;
		public float          m_rot;
	}

	public static class Path_Preview
	{
		const float FPS         = 60.0f;		// the game's time scale: a speed is per 1/60 second
		const int   WARM_FRAMES = 8;			// enough for a heading to pass down the parts

		// A part of an assembly between frames (NME_Asm_Part's outputs)
		class Part
		{
			public v2d   m_pos;
			public float m_rot;
		}

		// ----------------------------------------------------------------------------------------------------------
		// The path the ships fly; pos_h: level pixels per game unit
		public static Path_Curve Curve( Level_Path_Spawn s, float pos_h )
		{
			s.Path_Points( out UnityEngine.Vector3[] pos, out UnityEngine.Vector3[] pre, out UnityEngine.Vector3[] fol );

			return( new Path_Curve( pos, pre, fol, s.Path_Loops(), s.Pixel_Pos(), pos_h, Reversed( s ) ) );
		}

		static bool Reversed( Level_Path_Spawn s )
		{
			return( ((s is Spawn_Path p) && p.m_reverse) || ((s is Spawn_Formation f) && f.m_reverse) || ((s is Spawn_Assembly a) && a.m_reverse) );
		}

		// Seconds from one end of the path to the other, 0 if its ships do not move
		public static float Lap( Level_Path_Spawn s )
		{
			if( s is Spawn_Path p )         return( p.m_duration );
			if( s is Spawn_Formation f )    return( f.m_duration );

			float speed = UnityEngine.Mathf.Abs( Speed( (Spawn_Assembly)s ) );

			return( (speed > 0.0f) ? (1.0f / (speed * FPS)) : 0.0f );
		}

		// ----------------------------------------------------------------------------------------------------------
		// The ships at a time, in the order the game draws them
		public static void Ships( Level_Path_Spawn s, float pos_h, float seconds, List<Path_Ship> ships )
		{
			ships.Clear();

			Path_Curve curve = Curve( s, pos_h );

			if( curve.Samples() < 2 )
				return;

			if( s is Spawn_Path p )
				Path_Ships( p, curve, seconds, ships );
			else if( s is Spawn_Formation f )
				Formation_Ships( f, curve, seconds, ships );
			else if( s is Spawn_Assembly a )
				Assembly_Ships( a, curve, seconds, ships );
		}

		static void Path_Ships( Spawn_Path s, Path_Curve curve, float seconds, List<Path_Ship> ships )
		{
			float size = (s.m_craft_variant != null) ? s.m_craft_variant.m_type.m_size : 0.0f;

			for( uint b=0; b<s.m_batch_count; b++ )
				for( uint c=0; c<s.m_batch_size; c++ )
				{
					float spos = (b * (1.0f / s.m_batch_count)) + ((curve.m_length > 0.0f) ? (c * s.m_child_gap * size / curve.m_length) : 0.0f);

					Walker( s.m_craft_variant, curve, Fraction( seconds, s.m_duration ), spos, new v2d( 0.0f, 0.0f ), ships );
				}
		}

		static void Formation_Ships( Spawn_Formation s, Path_Curve curve, float seconds, List<Path_Ship> ships )
		{
			NME_Formation fm    = Find_Formation( s.m_formation );
			Craft_Type[]  craft = GameData.Get().m_craft_variants;

			if( (fm == null) || (fm.m_data == null) || (craft == null) )
				return;

			for( uint b=0; b<s.m_batch_count; b++ )
				for( int c=0; (c < fm.m_size) && (c < fm.m_data.Length); c++ )
				{
					NME_Form   form = fm.m_data[ c ];
					Craft_Type type = ((form.m_type_index >= 0) && (form.m_type_index < craft.Length)) ? craft[ form.m_type_index ] : null;
					float      spos = (b * (1.0f / s.m_batch_count)) + (form.m_offset_s * curve.m_unit);

					Walker( type, curve, Fraction( seconds, s.m_duration ), spos, form.m_offset_xz, ships );
				}
		}

		// How far round its lap the path's timer is (it starts again at the end)
		static float Fraction( float seconds, float duration )
		{
			return( (duration > 0.0f) ? UnityEngine.Mathf.Repeat( seconds / duration, 1.0f ) : 0.0f );
		}

		// NME_Path.Tick for one walker
		static void Walker( Craft_Type craft, Path_Curve curve, float pct, float spos, v2d offset, List<Path_Ship> ships )
		{
			Path_Ship ship   = new Path_Ship();
			float     off    = pct - spos;
			v2d       target = new v2d( 0.0f, 0.0f );

			if( off >= 1.0f )    off -= 1.0f;
			if( off <  0.0f )    off += 1.0f;

			curve.Get_Position_Linear( off, ref ship.m_pos );
			curve.Get_Position_Linear( off + curve.m_unit, ref target );

			v2d vec = ship.m_pos - target;

			ship.m_craft = craft;
			ship.m_rot   = Calc_Angle( vec.x, vec.y ) - D90;

			offset.Rotate( -ship.m_rot );
			ship.m_pos += offset;

			ships.Add( ship );
		}

		// The formation table's entry (NME_Formations.Find, from the asset)
		static NME_Formation Find_Formation( string name )
		{
			FormationTable table = GameData.Get().m_formations;

			if( (table == null) || (table.m_formations == null) || (name == null) )
				return( null );

			foreach( NME_Formation fm in table.m_formations )
				if( (fm != null) && (fm.m_name != null) && (string.CompareOrdinal( fm.m_name, name ) == 0) )
					return( fm );

			return( null );
		}

		// ----------------------------------------------------------------------------------------------------------
		// An assembly's speed along its path, a fraction of it per frame: its parent assembly's if it has one (the
		// game gives a child its parent's position and speed every frame)
		static float Speed( Spawn_Assembly s )
		{
			for( int depth=0; s.m_has_parent && (depth < 8); depth++ )
			{
				Level_Map      map    = s.GetComponentInParent<Level_Map>( true );
				Spawn_Assembly parent = null;

				if( map != null )
					foreach( Spawn_Assembly a in map.GetComponentsInChildren<Spawn_Assembly>( true ) )
						if( a.m_id == s.m_parent_id )
						{
							parent = a;
							break;
						}

				if( parent == null )
					break;

				s = parent;
			}

			return( s.m_has_speed ? s.m_speed : 0.001f );
		}

		static void Assembly_Ships( Spawn_Assembly s, Path_Curve curve, float seconds, List<Path_Ship> ships )
		{
			Asm_Def d = GameData.Get().Find_Assembly( s.Asm_Name() );

			if( (d == null) || (d.m_root == null) )
				return;

			Dictionary<Asm_Part_Def, Part> parts = new Dictionary<Asm_Part_Def, Part>();

			float speed = Speed( s );
			int   last  = UnityEngine.Mathf.FloorToInt( UnityEngine.Mathf.Max( seconds, 0.0f ) * FPS );
			int   first = UnityEngine.Mathf.Max( last - WARM_FRAMES, 0 );

			for( int frame=first; frame<=last; frame++ )
				Step( d.m_root, null, s.m_zoom, curve, UnityEngine.Mathf.Repeat( frame * speed, 1.0f ), frame, parts, (frame == last) ? ships : null );

			// NME_Asm.Sort: drawn by scale, with the same sort from the same order, so equal scales fall as in the game
			Path_Ship[] sorted = ships.ToArray();

			Array.Sort( sorted, 0, sorted.Length, s_by_scale );
			ships.Clear();
			ships.AddRange( sorted );
		}

		class By_Scale : IComparer<Path_Ship>
		{
			public int Compare( Path_Ship a, Path_Ship b ) { return( a.m_object.m_scale.CompareTo( b.m_object.m_scale ) ); }
		}

		static readonly By_Scale s_by_scale = new By_Scale();

		// NME_Asm_Part.Update_Hierarchy for one frame, then its sub-parts; ships: null before the last frame
		static void Step( Asm_Part_Def d, Part parent, float zoom, Path_Curve curve, float spos, int frame, Dictionary<Asm_Part_Def, Part> parts, List<Path_Ship> ships )
		{
			v2d offset = new v2d( d.m_offset.x, d.m_offset.y ) * zoom;

			if( !parts.TryGetValue( d, out Part p ) )
			{
				p = new Part { m_pos = new v2d( 0.0f, 0.0f ), m_rot = d.m_spin * frame };
				parts[ d ] = p;
			}

			v2d   lpos   = p.m_pos;
			float spline = d.m_has_spline ? (d.m_spline * zoom * curve.m_unit) : float.MaxValue;

			p.m_rot += d.m_spin;

			// Along the path, or with its parent (the files also give a huge offset for that)
			if( spline < 1000000.0f )
			{
				curve.Get_Position_Linear( spos - spline, ref p.m_pos );

				offset.Rotate( -d.m_angle * Deg2Rad );
				p.m_pos += offset;
			}
			else
			{
				p.m_rot = d.m_angle * Deg2Rad + ((parent != null) ? parent.m_rot : 0.0f);

				offset.Rotate( -p.m_rot );
				p.m_pos = offset + ((parent != null) ? parent.m_pos : new v2d( 0.0f, 0.0f ));
			}

			v2d vec = p.m_pos - lpos;

			if( d.m_facing && (vec.Magnitude2() > 0.0f) )
				p.m_rot = Calc_Angle( vec.x, vec.y ) + D90;

			if( ships != null )
				foreach( UnityEngine.Component c in d.m_children )
					if( c is Asm_Object_Def o )
						ships.Add( Object_Ship( o, p, zoom, frame ) );

			foreach( UnityEngine.Component c in d.m_children )
				if( c is Asm_Part_Def sub )
					Step( sub, p, zoom, curve, spos, frame, parts, ships );
		}

		// NME_Asm_Object.Update_Hierarchy (NME_Asm.Tick runs it twice a frame, so an object turns twice its spin)
		static Path_Ship Object_Ship( Asm_Object_Def o, Part p, float zoom, int frame )
		{
			Path_Ship ship = new Path_Ship();
			v2d       l    = new v2d( o.m_offset.x, o.m_offset.y ) * (zoom * o.m_scale);

			ship.m_object = o;
			ship.m_rot    = (o.m_relative ? p.m_rot : 0.0f) + (o.m_angle * Deg2Rad) + (o.m_spin * o.m_scale * 2.0f * (frame + 1));

			l.Rotate( -ship.m_rot );
			ship.m_pos = p.m_pos + l;

			return( ship );
		}
	}
}

#endif
