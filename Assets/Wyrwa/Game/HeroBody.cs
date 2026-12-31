using System;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>What a hero looks like: one subclass each. HeroView is the devil.</summary>
    public abstract class HeroBody : MonoBehaviour
    {
        [NonSerialized] public byte hero; [NonSerialized] public int side;
        /// <summary>True in the frame in which a foot touches the ground while running.</summary>
        [NonSerialized] public bool stepped;
        /// <summary>The mouth of the gun, the face, and the place of the light he carries (his chest, his goggles, his board).</summary>
        public abstract Vector3 Muzzle { get; }
        public virtual Vector3 MouthPos => transform.position + new Vector3(0, 1.35f, 0);
        public virtual Vector3 LampPos => MouthPos;
        /// <summary>The colour and strength (1 is the devil's embers) of the light he throws on a dark tunnel. Blue and red mean teams, violet means Doom.</summary>
        public virtual Color LampColor => new Color32(0xFF, 0x8A, 0x45, 255);
        public virtual float LampPower => 1;

        /// <summary>side: 0 for the team of the player at this screen (blue), 1 for the other one (red).</summary>
        protected abstract void Build(int side);
        public abstract void Pose(in PlayerState p, float dt, bool celebrate);
        public virtual void Hurt() { }
        public virtual void Shoot() { }
        /// <summary>Throws something with the free hand.</summary>
        public virtual void Cast() { }
        /// <summary>Has just hit the ground hard.</summary>
        public virtual void Slammed() { }

        public static HeroBody Create(byte hero, int side, Transform parent)
        {
            var g = new GameObject("Hero"); g.transform.SetParent(parent, false); HeroBody h;
            switch (hero)
            {
                case var n when Heroes.All[n].rules is AquaRules: h = g.AddComponent<AquaView>(); break;
                case Spindle.Number: h = g.AddComponent<SpindleView>(); break;
                case var n when Heroes.All[n].rules is GrokRules: h = g.AddComponent<GrokView>(); break;
                case var n when Heroes.All[n].rules is FrostRules: h = g.AddComponent<FrostView>(); break;
                case var n when Heroes.All[n].rules is AgentRules: h = g.AddComponent<AgentView>(); break;
                case var n when Heroes.All[n].rules is SmithRules: h = g.AddComponent<KowalView>(); break;
                // heroes: bodies
                default: h = g.AddComponent<HeroView>(); break;
            }
            h.hero = hero; h.side = side; h.Build(side); return h;
        }
    }

    /// <summary>What a hero brings into the picture besides himself: his things in the world, his effects and his sounds. MatchView makes one object of each kind per match.</summary>
    public abstract class HeroStage
    {
        public static HeroStage[] All() => new HeroStage[]
        {
            new AquaStage(),
            new SpindleStage(),
            new GrokStage(),
            new FrostStage(),
            new DevilStage(),
            new AgentStage(),
            new SmithStage(),
            new HoardStage(),
            new CrateStage(),      // not a hero: what crates give to any of them
            // heroes: stages
        };
        protected MatchView view; protected Session s; protected Effects fx;
        public void Enter(MatchView v, Session session, Effects effects) { view = v; s = session; fx = effects; Begin(); }
        /// <summary>Only for Rumble: the pads (Couch.cs) have stages of their own, without a picture.</summary>
        public void Know(Session session) => s = session;
        protected virtual void Begin() { }
        /// <summary>Every frame, after the heroes have been posed.</summary>
        public virtual void Tick(float dt) { }
        /// <summary>Every event of the game, before anybody else sees it. True: it has been dealt with.</summary>
        public virtual bool Event(in GameEvent e, Sfx sfx) => false;
        /// <summary>With two pads: who feels what. shake(player, deep, high, seconds).</summary>
        public virtual void Rumble(in GameEvent e, Action<int, float, float, float> shake) { }
    }
}
