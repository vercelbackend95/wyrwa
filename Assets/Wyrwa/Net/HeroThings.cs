using System.IO;

namespace Wyrwa
{
    /// <summary>
    /// How the things that a hero leaves in the world (mines, waves, a flying hook) reach the screen. World keeps them on the host, Snapshot carries them
    /// to the guests, and Session hands them to the screen. World, Snapshot and Session are partial: each hero adds his own list to them in his own file.
    /// </summary>
    public abstract class HeroThings
    {
        public static readonly HeroThings[] All =
        {
            new AquaThings(),
            new SpindleThings(),
            new GrokThings(),
            new FrostThings(),
            new DevilThings(),
            new FlagThings(),       // not a hero's: the flags of CaptureTheFlag travel the same way
            new AgentThings(),
            new SmithThings(),
            new HoardThings(),      // the vault behind him
            // heroes: things. Host and guests go through this list in the same order
        };
        /// <summary>For one receiver. Leave out what that team must not know.</summary>
        public abstract void Write(BinaryWriter w, World g, int team);
        public abstract void Read(BinaryReader r, Snapshot s);
        /// <summary>Host: fills the list in Session. back is how many seconds the picture is behind the world.</summary>
        public abstract void Show(World g, Session s, float back);
        /// <summary>Guest: the same between two snapshots, k from 0 to 1 (a little more when the next one is late), lead in seconds after b.</summary>
        public abstract void Show(Snapshot a, Snapshot b, float k, float lead, Session s);
    }
}
