using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    [CreateAssetMenu(menuName = "RPG Core/Character/Race Definition", fileName = "Race_New")]
    public class RaceDefinitionSO : ScriptableObject
    {
        public RaceId Race;
        public string DisplayName = "Human";
        [TextArea(2, 4)] public string Description;
        public Sprite RaceIcon;

        [Header("Combat & Movement Profile")]
        public bool IsRanged = false;
        public float BaseMoveSpeed = 5.2f;
        public float AttackRange = 1.8f;
        public float AttackSpeed = 1.0f;
        public float ComboCooldown = 0.55f;
        public float StaminaAttackCost = 10f;

        [Header("Starting Bonuses")]
        public List<AttributeBonusEntry> AttributeBonuses = new List<AttributeBonusEntry>();
        public List<SpellDefinitionSO> StartingSpells = new List<SpellDefinitionSO>();
    }

    [CreateAssetMenu(menuName = "RPG Core/Character/Class Definition", fileName = "Class_New")]
    public class ClassDefinitionSO : ScriptableObject
    {
        public ClassId Class;
        public string DisplayName = "Brawler";
        [TextArea(2, 4)] public string Description;
        public Sprite ClassIcon;

        [Header("Starting Bonuses")]
        public List<AttributeBonusEntry> AttributeBonuses = new List<AttributeBonusEntry>();
        public List<SpellDefinitionSO> StartingSpells = new List<SpellDefinitionSO>();
    }

    [CreateAssetMenu(menuName = "RPG Core/Character/Archetype Definition", fileName = "Archetype_New")]
    public class ArchetypeDefinitionSO : ScriptableObject
    {
        public string ArchetypeId = "Wildstrider";
        public string DisplayName = "Wildstrider";
        public RaceId Race;
        public ClassId Class;
        [TextArea(2, 4)] public string Description;
        public string StartingPassiveName = "Adaptive Reflex";
        public List<StatModifierEntry> PassiveModifiers = new List<StatModifierEntry>();
    }

    [CreateAssetMenu(menuName = "RPG Core/Character/Character Catalog", fileName = "CharacterCatalog")]
    public class CharacterCatalogSO : ScriptableObject
    {
        public List<RaceDefinitionSO> Races = new List<RaceDefinitionSO>();
        public List<ClassDefinitionSO> Classes = new List<ClassDefinitionSO>();
        public List<ArchetypeDefinitionSO> Archetypes = new List<ArchetypeDefinitionSO>();

        public RaceDefinitionSO FindRace(RaceId race)
        {
            for (int i = 0; i < Races.Count; i++)
            {
                if (Races[i] != null && Races[i].Race == race)
                {
                    return Races[i];
                }
            }
            return null;
        }

        public ClassDefinitionSO FindClass(ClassId classId)
        {
            for (int i = 0; i < Classes.Count; i++)
            {
                if (Classes[i] != null && Classes[i].Class == classId)
                {
                    return Classes[i];
                }
            }
            return null;
        }

        public ArchetypeDefinitionSO FindArchetype(RaceId race, ClassId classId)
        {
            for (int i = 0; i < Archetypes.Count; i++)
            {
                if (Archetypes[i] != null && Archetypes[i].Race == race && Archetypes[i].Class == classId)
                {
                    return Archetypes[i];
                }
            }
            return null;
        }
    }

    [Serializable]
    public class CharacterProfileData
    {
        public string CharacterName = "Adventurer";
        public RaceId Race = RaceId.Human;
        public ClassId Class = ClassId.Brawler;
        public string ArchetypeId = "Default";
        public PersonaType Persona = PersonaType.Heroic;
        public AppearanceColors Colors = AppearanceColors.CreateDefault();
    }
}
