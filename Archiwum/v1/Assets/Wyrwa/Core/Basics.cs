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
        public const int MaxPlayers = 10;          // room for 5 vs 5

        // Body
        public const float HalfW = 0.42f, Height = 1.7f, StepUp = 0.5f;

        // Movement
        public const float Run = 10.5f, AccGround = 95f, AccAir = 58f, Friction = 85f, AirDrag = 14f;
        public const float GravUp = 42f, GravDown = 54f, MaxFall = 24f, FastFall = 34f;
        public const float Jump = 17.2f, AirJump = 16f, WallJumpX = 12.5f, WallJumpY = 15.5f, WallSlide = 5f;
        public const int AirJumps = 1;
        public const float Coyote = 0.09f, JumpBuffer = 0.12f;
        public const float PadBoost = 33f;

        // Hero ability 1: drill dash
        public const float DrillTime = 0.30f, DrillSpeed = 27f, DrillCooldown = 4f, DrillRadius = 1.3f, DrillDamage = 20f;
        // Hero ability 2: foam wall
        public const float FoamCooldown = 6f, FoamReach = 2.7f, FoamRadius = 0.72f;

        public const float MaxHp = 100f, SpawnShield = 1.5f, RespawnTime = 3f;
        public const float HeroSelectTime = 15f, DropInTime = 3f, EndTime = 9f;
        public const float SelfDamage = 0.4f, CreditTime = 6f;
        public const float MedkitHeal = 50f;
    }

    public enum Rarity : byte { Common, Rare, Epic, Legendary }

    public struct WeaponDef
    {
        public string name; public Rarity rarity;
        public float cooldown, speed, gravity, blast, damage, knock; public int shots; // shots 0 = unlimited
    }

    /// <summary>One weapon for now: the bazooka. Crates hand out rarer versions with limited shots.</summary>
    public static class Weapons
    {
        public static readonly WeaponDef[] All =
        {
            new WeaponDef{ name="Bazooka",            rarity=Rarity.Common,    cooldown=0.72f, speed=27, gravity=10, blast=1.95f, damage=30, knock=17, shots=0 },
            new WeaponDef{ name="Bazooka rzadka",     rarity=Rarity.Rare,      cooldown=0.62f, speed=30, gravity=9,  blast=2.5f, damage=34, knock=18, shots=10 },
            new WeaponDef{ name="Bazooka epicka",     rarity=Rarity.Epic,      cooldown=0.55f, speed=33, gravity=8,  blast=2.9f, damage=40, knock=20, shots=8 },
            new WeaponDef{ name="Bazooka legendarna", rarity=Rarity.Legendary, cooldown=0.80f, speed=36, gravity=6,  blast=4.0f, damage=55, knock=25, shots=5 },
        };
    }

    public struct HeroDef { public string name, title, drill, foam; }
    public static class Heroes
    {
        public static readonly HeroDef[] All =
        {
            new HeroDef{ name="Koper", title="Saper z temperamentem", drill="Wiertło", foam="Piana" },
        };
    }

    [Flags]
    public enum Btn : byte { None = 0, Jump = 1, Fire = 2, Drill = 4, Foam = 8, Down = 16 }

    public struct PlayerInput
    {
        public uint seq; public sbyte move; public float aim; public Btn buttons;
        public bool Has(Btn b) => (buttons & b) != 0;
    }

    public struct PlayerState
    {
        public bool used, bot, alive;
        public byte team, hero;
        public V2 pos, vel;                 // pos = feet centre
        public float aim, hp;
        public sbyte facing, wall;          // wall: -1 left, 1 right
        public bool grounded;
        public byte airJumps;
        public float coyote, jumpBuffer, drill, drillCd, foamCd, fireCd, shield, respawn, stun;
        public V2 drillDir;
        public byte weapon, shots;
        public Btn prev;
        public uint lastSeq;
        public short kills, deaths;
        public int lastHitBy; public float lastHitTime;

        public V2 Center => new V2(pos.x, pos.y + Tune.Height * 0.5f);
        public bool Drilling => drill > 0;
    }
}
