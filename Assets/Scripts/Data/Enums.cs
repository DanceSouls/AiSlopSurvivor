using System;

namespace Slopocalypse
{
    /// <summary>Enemy traits used by weapon bonuses and passives.</summary>
    [Flags]
    public enum EnemyTag
    {
        None = 0,
        Mechanical = 1 << 0,
        Armored = 1 << 1,
        Small = 1 << 2,
        Flying = 1 << 3,
        Boss = 1 << 4,
        Elite = 1 << 5,
        Hallucination = 1 << 6,
        Summoner = 1 << 7,
        SixFingers = 1 << 8,
    }

    /// <summary>How a weapon attacks (GDD 6.4).</summary>
    public enum AttackKind
    {
        Projectile, // shoots projectiles at the nearest enemy
        Melee,      // thrust (arc = 0) or sweep toward the nearest enemy
        Lob,        // thrown object landing on the target (grenade, molotov)
        Aura,       // permanent zone around the player (ticks every cooldown)
        Pulse,      // instant blast around the player when an enemy is in range
        Cone,       // continuous cone (flamethrower)
    }

    /// <summary>Unique passives of Rare+ weapons (GDD 6.4).</summary>
    public enum WeaponPassive
    {
        None,
        AxeCleave,          // a crit also hurts enemies behind the target
        SniperPierceBonus,  // +10 % damage per enemy already pierced
        BurnSpread,         // burn spreads to nearby enemies
        CritStun,           // a crit stuns 1 s
        CaptchaImmobilize,  // every hit immobilizes 0.5 s
        EraseProjectiles,   // removes enemy projectiles in the swing
        ReflectProjectiles, // frying pan: "bong", removes enemy projectiles in the swing
        BlockSummons,       // enemies in the aura can't summon
        DataVacuum,         // pulls enemies and coins, extra damage at the center
        KillHaste,          // each kill: +attack speed for 3 s
        KatanaWave,         // every 5 hits, a slicing wave
        SubMunitions,       // small explosions after impact
        ExecuteLowHp,       // erases enemies under 10 % HP (not bosses)
        EmpDisable,         // stuns mechanical enemies 2 s
        LudditeShockwave,   // each kill triggers a shockwave
        PromptModes,        // fire mode depends on the last Token tier spent
    }

    /// <summary>Item passives (GDD 7.2).</summary>
    public enum ItemPassive
    {
        None,
        FarmHarvest,
        FirstAidKit,
        AlleyCat,
        Firewall,
        AntiPromptShield,
        FaradayCage,
        PiercingAmmo,
        ExtendedMag,
        InvertedWatermark,
        TurretBoost,
        BackupGenerator,
        RebelDrone,
        LoyaltyCard,
        StolenGpu,
        InfectedUsb,
        HumanityCertificate,
        CtrlZ,
        AltF4,
    }

    /// <summary>Structures placed at the start of each wave (GDD 7.1).</summary>
    public enum StructureKind { None, CaptchaMine, BearTrap, SandbagWall, Turret }

    /// <summary>What hurt the player (some items react to it).</summary>
    public enum HitSource { Contact, Projectile, TextProjectile, Hazard }

    /// <summary>How a character is unlocked (GDD 14).</summary>
    public enum UnlockCondition { None, ReachWave, PromptCount, WaveWithoutTokens, TotalKills, ScraperKills }

    public enum EliteKind { None, Armored, Fast, Summoner }

    public enum Mutation { None, ExplodeOnDeath, SplitOnDeath, BurstFire }
}
