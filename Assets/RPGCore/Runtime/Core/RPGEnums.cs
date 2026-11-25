using System;

namespace RPGCore
{
    public enum RaceId
    {
        Human,
        Elf,
        Dwarf,
        Minotaur,
        Golem,
        Centaur,
        Troll,
        Fairy,
        Griffon
    }

    public enum ClassId
    {
        Brawler,
        Bulwark,
        Magician,
        Shadow,
        Shaman,
        Builder
    }

    public enum PersonaType
    {
        Heroic,
        Stoic,
        Joker,
        Scholar
    }

    public enum ColorChannel
    {
        Red = 0,
        Green = 1,
        Blue = 2,
        Cyan = 3,
        Magenta = 4,
        Yellow = 5,
        Black = 6,
        White = 7
    }

    public enum AttributeType
    {
        Memory = 0,
        Charisma = 1,
        Adventure = 2,
        Physique = 3,
        Intelligence = 4,
        Agility = 5,
        Strength = 6,
        Energy = 7
    }

    public enum StatType
    {
        // Resources
        MaxHealth,
        HealthRegen,
        MaxStamina,
        StaminaRegen,
        MaxConcentration,
        ConcentrationRegen,

        // General Combat
        PhysicalPower,
        MagicPower,
        AttackSpeed,
        SpellHaste,
        MoveSpeed,
        CritChance,
        CritDamage,
        HealingPower,
        GuardEfficiency,
        StunPower,
        MaxStunThreshold,

        // Typed Damage Multipliers (stored as decimal: 0.15 = +15%)
        StrikeDamage,
        ThrustDamage,
        BluntDamage,
        FireDamage,
        IceDamage,
        ElectricDamage,
        DecayDamage,
        EtherDamage,

        // Armor & Resistance
        Armor,
        StrikeArmor,
        ThrustArmor,
        BluntArmor,
        Resistance,
        FireResistance,
        IceResistance,
        ElectricResistance,
        DecayResistance,
        EtherResistance,

        // Penetration (%) & Flat Piercing
        ArmorPenetration,
        ResistancePenetration,
        StrikePiercing,
        ThrustPiercing,
        BluntPiercing,
        FirePiercing,
        IcePiercing,
        ElectricPiercing,
        DecayPiercing,
        EtherPiercing,

        // Conditional Damage & Crit Bonuses (stored as decimal: 0.20 = +20%)
        DamageVsBleeding,
        DamageVsPoison,
        DamageVsBurning,
        DamageVsChilled,
        DamageVsStunned,
        DamageVsLowHealth40,
        DamageVsFullHealth,
        CritChanceVsBleeding,
        CritChanceVsPoison,
        CritChanceVsBurning,
        CritChanceVsChilled,
        CritChanceVsStunned
    }

    public enum DamageType
    {
        Strike,
        Thrust,
        Blunt,
        Fire,
        Ice,
        Electric,
        Decay,
        Ether,
        Heal,
        Stun
    }

    public enum StackEffectType
    {
        None,
        Bleeding,
        Burning,
        Chill,
        Poison,
        Shock,
        Rage,
        Alacrity,
        Kindled,
        Frostbound,
        Inoculation,
        VersatileWarrior,
        DoubleStrike,
        TemporalEcho,
        Vulnerable
    }

    public enum CastRestriction
    {
        None,
        EnemyOnly,
        AllyOnly,
        SelfOnly
    }

    public enum RuneRarity
    {
        Normal = 0,
        Uncommon = 1,
        Rare = 2,
        Heroic = 3,
        Mythical = 4,
        Ancient = 5
    }

    public enum RuneSlotType
    {
        Slot1_Crown = 0,
        Slot2_Heart = 1,
        Slot3_Edge = 2,
        Slot4_Aegis = 3,
        Slot5_Stride = 4,
        Slot6_Sigil = 5
    }

    public enum WeaponStance
    {
        Melee,
        Ranged
    }

    public enum FacingDirection8
    {
        South = 0,
        SouthEast = 1,
        East = 2,
        NorthEast = 3,
        North = 4,
        NorthWest = 5,
        West = 6,
        SouthWest = 7
    }

    public enum PlayerAnimState
    {
        Idle,
        RunStart,
        RunLoop,
        RunStop,
        Attack1,
        Attack2,
        Attack3,
        RangedAttack,
        ParryHold,
        ParryCounter,
        WeaponSwap,
        Cast,
        Stun,
        Die
    }

    public enum BufferedActionType
    {
        None,
        Attack,
        Spell,
        Parry,
        WeaponSwap
    }

    public enum EnemyRole
    {
        Swarm,
        StandardMelee,
        StandardRanged,
        EliteMelee,
        EliteRanged,
        Boss
    }

    public static class RPGEnumHelpers
    {
        public static bool IsPhysical(DamageType type)
        {
            return type == DamageType.Strike || type == DamageType.Thrust || type == DamageType.Blunt;
        }

        public static bool IsMagic(DamageType type)
        {
            return type == DamageType.Fire ||
                   type == DamageType.Ice ||
                   type == DamageType.Electric ||
                   type == DamageType.Decay ||
                   type == DamageType.Ether;
        }

        public static string GetDirectionSuffix(FacingDirection8 dir)
        {
            switch (dir)
            {
                case FacingDirection8.North: return "N";
                case FacingDirection8.NorthEast: return "NE";
                case FacingDirection8.East: return "E";
                case FacingDirection8.SouthEast: return "SE";
                case FacingDirection8.South: return "S";
                case FacingDirection8.SouthWest: return "SW";
                case FacingDirection8.West: return "W";
                case FacingDirection8.NorthWest: return "NW";
                default: return "S";
            }
        }

        public static FacingDirection8 VectorToDirection8(float x, float y)
        {
            if (Math.Abs(x) < 0.001f && Math.Abs(y) < 0.001f)
            {
                return FacingDirection8.South;
            }

            double angleDeg = Math.Atan2(y, x) * (180.0 / Math.PI);
            if (angleDeg < 0.0)
            {
                angleDeg += 360.0;
            }

            // Divide circle into 8 sectors of 45 degrees centered on E (0), NE (45), N (90)...
            int sector = (int)Math.Floor((angleDeg + 22.5) / 45.0) % 8;
            switch (sector)
            {
                case 0: return FacingDirection8.East;
                case 1: return FacingDirection8.NorthEast;
                case 2: return FacingDirection8.North;
                case 3: return FacingDirection8.NorthWest;
                case 4: return FacingDirection8.West;
                case 5: return FacingDirection8.SouthWest;
                case 6: return FacingDirection8.South;
                case 7: return FacingDirection8.SouthEast;
                default: return FacingDirection8.South;
            }
        }
    }
}
