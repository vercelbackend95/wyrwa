using System;

namespace Wyrwa
{
    /// <summary>Small engine-free vector, so the whole simulation can run and be tested outside Unity.</summary>
    public struct V2
    {
        public float x, y;
        public V2(float x, float y) { this.x = x; this.y = y; }
        public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y);
        public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y);
        public static V2 operator *(V2 a, float s) => new V2(a.x * s, a.y * s);
        public float Len => (float)Math.Sqrt(x * x + y * y);
        public float LenSq => x * x + y * y;
        public V2 Norm { get { float l = Len; return l > 1e-5f ? new V2(x / l, y / l) : new V2(0, 0); } }
        public static float Dot(V2 a, V2 b) => a.x * b.x + a.y * b.y;
        public static V2 FromAngle(float a) => new V2((float)Math.Cos(a), (float)Math.Sin(a));
        public static V2 Lerp(V2 a, V2 b, float t) => new V2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        public float Angle => (float)Math.Atan2(y, x);
    }

    public static class M
    {
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Approach(float v, float target, float step) => v < target ? Math.Min(v + step, target) : Math.Max(v - step, target);
        public static float Smooth(float t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    }

    /// <summary>Deterministic random generator (xorshift).</summary>
    public sealed class Rng
    {
        uint s;
        public Rng(uint seed) { s = seed == 0 ? 0x9E3779B9u : seed; }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float Value => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int b) => b <= a ? a : a + (int)(Next() % (uint)(b - a));
    }

    /// <summary>All gameplay numbers in one place.</summary>
    public static class Tune
    {
        public const int TickRate = 60;
        public const float Dt = 1f / TickRate;
        public const int MaxPlayers = 11;          // room for 5 vs 5, and the smith in the last seat

        // Body
        public const float HalfW = 0.42f, Height = 1.7f, StepUp = 0.5f;

        // Movement
        public const float Run = 10.5f, AccGround = 95f, AccAir = 58f, Friction = 85f, AirDrag = 14f;
        public const float GravUp = 42f, GravDown = 54f, MaxFall = 24f, FastFall = 34f;
        public const float Jump = 17.2f, AirJump = 16f, WallJumpX = 12.5f, WallJumpY = 15.5f, WallSlide = 5f;
        public const int AirJumps = 1;
        public const float Coyote = 0.09f, JumpBuffer = 0.12f;
        public const float PadBoost = 33f;

        // The devil's three skills. First proposal, meant to be tuned by playing.
        public const float FireTime = 1.1f, FireReach = 5.5f, FireHalfAngle = 0.38f, FireDamage = 4f, FireCooldown = 6f;      // damage lands ten times a second
        public const float DoomSpeed = 26f, DoomLife = 0.9f, DoomSilence = 5f, DoomCooldown = 12f;
        public const float SlamRise = 0.55f, SlamLeap = 4.6f, SlamFall = 40f, SlamRadius = 3.4f, SlamDamage = 55f, SlamKnock = 24f, SlamCooldown = 9f;
        /// <summary>Until when nothing can hurt or silence the leaping devil: 0 never, 1 while he rises possessed, 2 until he hits the ground.</summary>
        public const int SlamSafe = 1;
        // Not used by any hero now; the screen code still names them
        public const float DrillCooldown = 4f, FoamCooldown = 6f;

        public const float MaxHp = 100f, SpawnShield = 1.5f, RespawnTime = 3f;
        public const float HeroSelectTime = 15f, DropInTime = 3f, EndTime = 9f;
        // Capture the flag: how far one can reach for it, how fast one runs with it, when a fallen one and a carried one go home by themselves, how long one waits for the next life, extra time
        public const float FlagReachX = 1.0f, FlagReachY = 1.5f, FlagRun = 0.95f, FlagReturn = 15f, FlagHold = 60f, FlagRespawn = 5f, FlagOvertime = 120f;
        public const float SelfDamage = 0.4f, CreditTime = 6f;
        // What crates hold. Armour takes one hit of at least ArmorFrom completely and is gone; weaker ones (a bullet, a drop of water, a tick of fire) go past it
        public const float MedkitHeal = 50f, ArmorFrom = 15f;
        public const float FrenzyTime = 10f, FrenzyRun = 1.35f, FrenzyAttack = 1.5f;      // seconds, how much faster he runs, how much faster his normal attack comes back
    }

    public enum Rarity : byte { Common, Rare, Epic, Legendary }

    public struct WeaponDef
    {
        public string name; public Rarity rarity;
        public float cooldown, speed, gravity, blast, damage, knock; public int shots; // shots 0 = unlimited
        /// <summary>How many people one shot can go through, for weapons that do that.</summary>
        public int pierce;
    }

    /// <summary>Every hero has an attack of his own (HeroDef.weapons) in four versions. Only the first one is in play now; the rarer ones, with limited shots, wait for something that hands them out.</summary>
    public static class Weapons
    {
        /// <summary>Rocket.weapon of the doom bolt, the only thing that still flies as a Rocket. It is not a weapon: never look it up in a list.</summary>
        public const byte Doom = 100;
        /// <summary>What a hero shoots with. PlayerState.weapon is only the rarity: 0 to 3, the same places in every list.</summary>
        public static readonly int Versions = 4;
        public static WeaponDef Of(byte hero, int rarity) => Heroes.All[hero].weapons[rarity];
        public static WeaponDef Of(in PlayerState p) => Of(p.hero, p.weapon);
    }

    public enum SkillKind : byte
    {
        None, Fire, Doom, Slam,
        Wave = 7, Ride = 8, Block = 9,
        Mine = 4, DrillBomb = 5, Spider = 6,
        Hook = 10, Rot = 11, Bite = 12,
        IceWall = 13, FrostStep = 14, Icicles = 15,
        Launcher = 16, Knife = 17, Heal = 18,
        // heroes: skills
    }
    public struct SkillDef { public SkillKind kind; public string name, text, icon; public float cooldown; }
    public struct HeroDef
    {
        public string name, title; public SkillDef[] skills;
        /// <summary>Name of his pictures in Resources/Art/Icons: art.png for the hero choice, art_face.png for the round portrait.</summary>
        public string art;
        /// <summary>His own normal attack: four versions, common to legendary, common without a limit of shots. HeroRules.Shoot fires it.</summary>
        public WeaponDef[] weapons;
        /// <summary>Picture of his own attack: UI/ikony/name.png for the hero sheet, Art/Icons/name0.png to name3.png for what he finds in crates.</summary>
        public string weaponIcon;
        /// <summary>What he does beyond running, jumping and shooting. Null for the devil, whose skills are part of World and Movement.</summary>
        public HeroRules rules;
        /// <summary>Nobody can choose him and no bot is given him: he belongs to a map.</summary>
        public bool boss;
        /// <summary>Which picture from UI/ikony stands for which cause of death in the list of eliminations.</summary>
        public (Cause cause, string icon)[] kills;
    }

    /// <summary>Every hero brings three skills of his own. Button and cooldown follow from the place in the list.</summary>
    public static class Heroes
    {
        public static readonly HeroDef[] All =
        {
            new HeroDef { name = "Diabeł", title = "Pan spod kopalni", art = "hero", weapons = DevilRules.Tridents, weaponIcon = "trident", rules = new DevilRules(), kills = new[] { (Cause.Trident, "trident"), (Cause.Fire, "fire"), (Cause.Slam, "slam") }, skills = new[]
            {
                new SkillDef { kind = SkillKind.Fire, icon = "fire", cooldown = Tune.FireCooldown, name = "Zianie ogniem", text = "Zieje ogniem tam, gdzie celujesz." },
                new SkillDef { kind = SkillKind.Doom, icon = "doom", cooldown = Tune.DoomCooldown, name = "Doom", text = "Trafiony wróg przez 5 sekund nie użyje umiejętności." },
                new SkillDef { kind = SkillKind.Slam, icon = "slam", cooldown = Tune.SlamCooldown, name = "Uderzenie z góry", text = "Opętany wzbija się nietykalny w górę i spada, rozbijając ziemię." },
            } },
            Spindle.Def,
            Aqua.Def,
            GrokRules.Def,
            FrostRules.Def,
            AgentRules.Def,
            SmithRules.Def,
            // heroes: list. The place in this list is the number sent over the network: always add at the end
        };
        public static Btn Button(int slot) => slot == 0 ? Btn.Drill : slot == 1 ? Btn.Foam : Btn.Skill3;
        public static int Slot(byte hero, SkillKind k) { var s = All[hero].skills; for (int i = 0; i < s.Length; i++) if (s[i].kind == k) return i; return -1; }
        /// <summary>All heroes in a random order, so that bots do not all play the same one.</summary>
        public static byte[] Cast(uint seed) { var r = new Rng(seed); var c = new byte[All.Length]; int n = 0; for (int i = 0; i < c.Length; i++) { if (All[i].boss) continue; int k = r.Range(0, n + 1); c[n] = c[k]; c[k] = (byte)i; n++; } Array.Resize(ref c, n); return c; }
        /// <summary>A number from outside (a saved choice, another device) as a hero one can really play.</summary>
        public static byte Playable(int n) => n >= 0 && n < All.Length && !All[n].boss ? (byte)n : (byte)0;
        public static HeroRules Rules(byte hero) => All[hero].rules;
        /// <summary>Picture for the list of eliminations, null when no hero knows this cause.</summary>
        public static string KillIcon(Cause c) { foreach (var h in All) if (h.kills != null) foreach (var k in h.kills) if (k.cause == c) return k.icon; return null; }
    }

    [Flags]
    public enum Btn : byte { None = 0, Jump = 1, Fire = 2, Drill = 4, Foam = 8, Down = 16, Skill3 = 32, Skill1 = Drill, Skill2 = Foam }

    public struct PlayerInput
    {
        public uint seq; public sbyte move; public float aim; public Btn buttons;
        public bool Has(Btn b) => (buttons & b) != 0;
    }

    /// <summary>Everything about one player. Fields that only one hero needs stand in that hero's own file.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Auto)]
    public partial struct PlayerState
    {
        public bool used, bot, alive;
        public byte team, hero;
        public V2 pos, vel;                 // pos = feet centre
        public float aim, hp;
        public sbyte facing, wall;          // wall: -1 left, 1 right
        public bool grounded;
        public byte airJumps;
        public float coyote, jumpBuffer, fireCd, shield, respawn, stun;
        public float cd1, cd2, cd3;         // skill cooldowns
        public float fire, silence;         // seconds left: breathing fire, unable to use skills
        public byte slam; public float slamTime;      // 1 leaping up, 2 plunging down
        // Held by an opponent: no running, shooting or skills. World.Hold, DragTo and Free set these
        public float bind, drag, dragSpeed;           // seconds left: stuck to one place, dragged towards dragTo
        public V2 dragTo; public sbyte dragBy; public byte grip;      // grip: number of the hero whose skill it is, so that the screen knows what to draw
        public bool Held => bind > 0 || drag > 0;
        public float slow, slowTo;                    // seconds left of running slower, and how fast that is (1 = normal). World.Slow sets these
        public bool armor; public float frenzy;       // from crates, until the end of this life: takes one strong hit; seconds left of running and attacking faster
        /// <summary>How fast his normal attack goes, 1 is normal.</summary>
        public float Haste => frenzy > 0 ? Tune.FrenzyAttack : 1;
        /// <summary>Nothing can hurt, push or silence him now: fresh from the spawn, or possessed on his way up. Host, bots and guests all ask here.</summary>
        public bool Untouchable => shield > 0 || slam != 0 && slam <= Tune.SlamSafe || (Heroes.Rules(hero)?.Safe(this) ?? false);
        /// <summary>In the middle of something that leaves no room for shooting or another skill.</summary>
        public bool Busy => Held || slam != 0 || (Heroes.Rules(hero)?.Busy(this) ?? false);
        public byte weapon, shots;
        public Btn prev;
        public uint lastSeq;
        public short kills, deaths;
        public int lastHitBy; public float lastHitTime;

        public V2 Center => new V2(pos.x, pos.y + High * 0.5f);
        public float Cd(int slot) => slot == 0 ? cd1 : slot == 1 ? cd2 : cd3;
        public void SetCd(int slot, float v) { if (slot == 0) cd1 = v; else if (slot == 1) cd2 = v; else cd3 = v; }
        /// <summary>True on the tick a skill is triggered: button just pressed, ready, and not silenced.</summary>
        public bool Uses(SkillKind k, Btn now, out int slot)
        {
            slot = Heroes.Slot(hero, k); if (slot < 0 || silence > 0 || Cd(slot) > 0 || Busy || fire > 0) return false;
            var b = Heroes.Button(slot); return (now & b) != 0 && (prev & b) == 0;
        }
    }
}
