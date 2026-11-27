using KW.Core.Config;
using KW.Core.Economy;
using KW.Core.World;

namespace KW.Core
{
    /// <summary>One running works: the pebble field, its slide simulation and the economy. No Unity types.</summary>
    public sealed class GameSession
    {
        public readonly EconomyConfig Config;
        public readonly PebbleField Field;
        public readonly SlideSimulation Slide;
        public readonly EconomyRules Economy;
        public GameState State => Economy.S;
        public readonly long StartTotal;

        public GameSession(EconomyConfig config, WorldSettings world, GameState state = null)
        {
            Config = config;
            world.PebblesPerMeter = config.pebblesPerMeter;
            world.Repose = config.reposeHeight;
            Field = WorldGenerator.Generate(world, out Slide);
            StartTotal = Field.Total;
            Economy = new EconomyRules(config, state ?? new GameState());
        }

        /// <summary>One scoop at (x, z) with the current shovel. Returns pebbles put into the bag.</summary>
        public int Scoop(float x, float z)
        {
            int room = Economy.Room;
            if (room <= 0) return 0;
            int want = System.Math.Min(room, Economy.Shovel.perScoop);
            int got = Digging.Dig(Field, Slide, x, z, Economy.DigRadius, want);
            return Economy.AddToBag(got);
        }

        /// <summary>Share of the mountain that has been carried away, 0..1.</summary>
        public double Removed => StartTotal <= 0 ? 0 : 1.0 - Field.Total / (double)StartTotal;
    }
}
