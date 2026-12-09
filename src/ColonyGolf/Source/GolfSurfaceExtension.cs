using System.Collections.Generic;
using Verse;

namespace ColonyGolf
{
    /// <summary>The golf surfaces a <see cref="GolfSurfaceExtension"/> can give to a terrain or thing.</summary>
    public enum GolfSurface
    {
        Fairway,
        Rough,
        Bunker,
        /// <summary>Water hazard: +1 penalty stroke, ball dropped near where it went in.</summary>
        Water,
        /// <summary>Lost ball: +1 penalty stroke, next shot replayed from where this one was played.</summary>
        LostBall,
    }

    /// <summary>
    /// v1.2: put this on any TerrainDef or ThingDef (with a small XML patch) to make it
    /// count as a golf surface. See docs/MODDERS.md for a copy-paste example.
    ///
    /// Terrain priority (GolfTerrain.LieAt):
    ///   1. Colony Golf's own painted golf terrain (tee box, fairway, rough, green, bunker, water hazard)
    ///   2. this extension on the terrain
    ///   3. vanilla water (TerrainDef.IsWater)
    ///   4. plain ground
    /// A spawned thing in the cell whose def has this extension wins over the ground: the ball
    /// is lying on top of the thing. Things are only looked at for the few cells a shot lands,
    /// rolls through or comes to rest on, never for the whole map.
    /// </summary>
    public class GolfSurfaceExtension : DefModExtension
    {
        /// <summary>Which golf surface this terrain or thing counts as.</summary>
        public GolfSurface surface = GolfSurface.Rough;
    }
}
