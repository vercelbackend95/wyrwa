using System.IO;

namespace Wyrwa
{
    /// <summary>
    /// What one hero does beyond running, jumping and shooting. A new hero is one class derived from this one in his own file, one line in
    /// Heroes.All, his things in the network state (HeroThings) and his look (HeroBody, HeroStage). There is one object per hero for all matches, so it must not remember anything:
    /// what belongs to a player goes into PlayerState, what lies about in the world into World. Both are partial for this reason.
    /// </summary>
    public abstract class HeroRules
    {
        // ---------- the hero himself; asked on the host and on guests, so the answer may depend on nothing but the state ----------

        /// <summary>He is in the middle of a skill: no shooting and no other skill.</summary>
        public virtual bool Busy(in PlayerState p) => false;
        /// <summary>Nothing works on him at all.</summary>
        public virtual bool Safe(in PlayerState p) => false;
        /// <summary>Explosions do not throw him about.</summary>
        public virtual bool Firm(in PlayerState p) => false;
        /// <summary>His aim steers him, so a pad's or phone's movement stick may give the aim too.</summary>
        public virtual bool Steers(in PlayerState p) => false;
        /// <summary>This skill is switched on right now: its button glows. For skills that stay on until they are pressed again.</summary>
        public virtual bool Lit(in PlayerState p, SkillKind k) => false;
        /// <summary>Running speed, 1 is normal.</summary>
        public virtual float Run(in PlayerState p) => 1;
        /// <summary>A way of moving of his own (see how Movement does the slam). Called every tick before normal movement. True: he has been moved, leave out the rest.
        /// Guests run this too, to predict themselves. Start such a skill here with p.Uses, and set its cooldown here.</summary>
        public virtual bool Move(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt) => false;
        /// <summary>Back to nothing: at the start of a life, at its end, when somebody grabs him, and when the shared picture brings him back.</summary>
        public virtual void Clear(ref PlayerState p) { }

        // ---------- only on the host ----------

        /// <summary>He pressed the button and may use the skill. True starts the cooldown. Skills that Move starts come here too.</summary>
        public virtual bool Skill(World w, int i, SkillKind k) => false;
        /// <summary>He fires his normal attack. from: his chest, dir: where he aims, w: the version he holds (HeroDef.weapons). Cooldown and shots are counted for him.
        /// True: he has fired, with an event of his own. False: nothing happens.</summary>
        public virtual bool Shoot(World w, int i, in WeaponDef weapon, V2 from, V2 dir) => false;
        /// <summary>Every tick for every living player with this hero, after he moved. before: his state before the movement.</summary>
        public virtual void Step(World w, int i, in PlayerState before, in PlayerInput inp, float dt) { }
        /// <summary>Every tick once, for his things in the world. They live on in every phase of the match.</summary>
        public virtual void WorldStep(World w, float dt) { }
        /// <summary>True: this hit does nothing, no harm and no push. Everything else (silence, being held) still works on him.</summary>
        public virtual bool Blocks(in PlayerState p, int by, Cause cause) => false;
        public virtual void Blocked(World w, int victim, int by, float amount, Cause cause) { }
        /// <summary>An explosion anywhere, after it hurt people and tore the ground.</summary>
        public virtual void Blasted(World w, V2 at, float reach, int by, Cause cause) { }

        // ---------- network; for things in the world see HeroThings ----------

        /// <summary>His own fields in PlayerState. own: this goes to the player himself, who needs the exact values to predict his hero.</summary>
        public virtual void Write(BinaryWriter w, in PlayerState p, bool own) { }
        public virtual void Read(BinaryReader r, ref PlayerState p, bool own) { }

        // ---------- bots ----------

        /// <summary>A bot who plays this hero: may press skill buttons (Bot.Ready, Bot.Key) and change where he aims and walks.</summary>
        public virtual void Think(Bot b, World w, in PlayerState p, ref BotPlan plan) { }
        /// <summary>For bots of every hero: -1 or 1, which way to step away from a thing of this hero that p can see, 0 when there is none.</summary>
        public virtual int Danger(World w, int me, in PlayerState p, out bool low) { low = false; return 0; }
    }

    public sealed partial class World
    {
        readonly int[] wish = new int[Tune.MaxPlayers];
        /// <summary>A player picks a hero: at once while everybody is choosing, otherwise with his next life.</summary>
        public void Choose(int i, byte hero) { if (hero >= Heroes.All.Length || Heroes.All[hero].boss) return; if (phase == Phase.HeroSelect) players[i].hero = hero; else wish[i] = hero + 1; }
        void Wished(int i) { if (wish[i] == 0) return; players[i].hero = (byte)(wish[i] - 1); wish[i] = 0; }
    }

    /// <summary>What a bot is about to do in this tick.</summary>
    public struct BotPlan
    {
        public Btn buttons; public float move, aim; public bool jump;
        /// <summary>The opponent he has in mind, -1 for none, as he last saw him; whether he sees him now; how far, how long already.</summary>
        public int target; public PlayerState foe; public bool see; public float dist, react;
        /// <summary>Chance per tick to use a skill that would work now.</summary>
        public float use;
    }
}
