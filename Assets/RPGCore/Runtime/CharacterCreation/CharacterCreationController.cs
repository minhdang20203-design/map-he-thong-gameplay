using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Manages character creation state: selecting Race, Class, Persona, Name, and 8-channel colors,
    /// resolving the matching Archetype, previewing calculated stats, and applying the built profile
    /// onto a live playable CharacterStats + CharacterAppearance2D + SpellCaster.
    /// </summary>
    public class CharacterCreationController : MonoBehaviour
    {
        public CharacterCatalogSO Catalog;
        public CharacterAppearance2D PreviewAppearance;
        public CharacterProfileData CurrentProfile = new CharacterProfileData();

        public event Action<CharacterProfileData> OnProfileChanged;

        private static readonly Color[] DefaultSwatchPalette = new Color[]
        {
            new Color(0.84f, 0.22f, 0.22f, 1f), // Crimson
            new Color(0.92f, 0.52f, 0.18f, 1f), // Ember Orange
            new Color(0.95f, 0.78f, 0.25f, 1f), // Gold
            new Color(0.24f, 0.62f, 0.34f, 1f), // Forest Green
            new Color(0.20f, 0.65f, 0.74f, 1f), // Teal
            new Color(0.22f, 0.36f, 0.78f, 1f), // Royal Blue
            new Color(0.56f, 0.28f, 0.78f, 1f), // Arcane Purple
            new Color(0.92f, 0.76f, 0.64f, 1f), // Warm Skin
            new Color(0.68f, 0.48f, 0.36f, 1f), // Bronze Skin
            new Color(0.42f, 0.28f, 0.20f, 1f), // Chestnut
            new Color(0.18f, 0.14f, 0.12f, 1f), // Obsidian
            new Color(0.94f, 0.95f, 0.98f, 1f)  // Ivory White
        };

        public static Color[] GetDefaultSwatches()
        {
            return DefaultSwatchPalette;
        }

        public void SetRace(RaceId race)
        {
            CurrentProfile.Race = race;
            ResolveArchetype();
            NotifyChanged();
        }

        public void SetClass(ClassId classId)
        {
            CurrentProfile.Class = classId;
            ResolveArchetype();
            NotifyChanged();
        }

        public void SetPersona(PersonaType persona)
        {
            CurrentProfile.Persona = persona;
            NotifyChanged();
        }

        public void SetName(string characterName)
        {
            CurrentProfile.CharacterName = string.IsNullOrEmpty(characterName) ? "Adventurer" : characterName;
            NotifyChanged();
        }

        public void SetChannelColor(ColorChannel channel, Color color)
        {
            CurrentProfile.Colors.SetChannel(channel, color);
            if (PreviewAppearance != null)
            {
                PreviewAppearance.SetColors(CurrentProfile.Colors);
            }
            NotifyChanged();
        }

        public void RandomizeColors()
        {
            for (int i = 0; i < 8; i++)
            {
                int idx = UnityEngine.Random.Range(0, DefaultSwatchPalette.Length);
                CurrentProfile.Colors.SetChannel((ColorChannel)i, DefaultSwatchPalette[idx]);
            }
            if (PreviewAppearance != null)
            {
                PreviewAppearance.SetColors(CurrentProfile.Colors);
            }
            NotifyChanged();
        }

        public ArchetypeDefinitionSO ResolveArchetype()
        {
            if (Catalog != null)
            {
                ArchetypeDefinitionSO found = Catalog.FindArchetype(CurrentProfile.Race, CurrentProfile.Class);
                if (found != null)
                {
                    CurrentProfile.ArchetypeId = found.ArchetypeId;
                    return found;
                }
            }
            CurrentProfile.ArchetypeId = string.Format("{0}_{1}", CurrentProfile.Race, CurrentProfile.Class);
            return null;
        }

        public Dictionary<AttributeType, int> CalculatePreviewAttributes()
        {
            Dictionary<AttributeType, int> totals = new Dictionary<AttributeType, int>();
            for (int i = 0; i < 8; i++)
            {
                totals[(AttributeType)i] = 10;
            }

            if (Catalog != null)
            {
                RaceDefinitionSO raceDef = Catalog.FindRace(CurrentProfile.Race);
                if (raceDef != null)
                {
                    for (int i = 0; i < raceDef.AttributeBonuses.Count; i++)
                    {
                        AttributeBonusEntry entry = raceDef.AttributeBonuses[i];
                        totals[entry.Attribute] = totals[entry.Attribute] + entry.Bonus;
                    }
                }

                ClassDefinitionSO classDef = Catalog.FindClass(CurrentProfile.Class);
                if (classDef != null)
                {
                    for (int i = 0; i < classDef.AttributeBonuses.Count; i++)
                    {
                        AttributeBonusEntry entry = classDef.AttributeBonuses[i];
                        totals[entry.Attribute] = totals[entry.Attribute] + entry.Bonus;
                    }
                }
            }
            else
            {
                // Built-in fallback bonuses when no ScriptableObject Catalog is assigned
                ApplyFallbackBonuses(totals, CurrentProfile.Race, CurrentProfile.Class);
            }

            return totals;
        }

        public void ApplyProfileToCharacter(CharacterStats stats, CharacterAppearance2D appearance, SpellCaster caster)
        {
            ResolveArchetype();

            if (appearance != null)
            {
                appearance.SetColors(CurrentProfile.Colors);
            }

            if (stats != null)
            {
                Dictionary<AttributeType, int> attrs = CalculatePreviewAttributes();
                foreach (KeyValuePair<AttributeType, int> kv in attrs)
                {
                    stats.SetBaseAttribute(kv.Key, kv.Value);
                }

                stats.RemoveModifiersBySource(this);
                ArchetypeDefinitionSO arch = ResolveArchetype();
                if (arch != null && arch.PassiveModifiers != null)
                {
                    stats.AddModifiers(arch.PassiveModifiers, this);
                }
                stats.RecalculateAll();
            }

            if (caster != null && Catalog != null)
            {
                RaceDefinitionSO raceDef = Catalog.FindRace(CurrentProfile.Race);
                if (raceDef != null)
                {
                    for (int i = 0; i < raceDef.StartingSpells.Count; i++)
                    {
                        caster.LearnSpell(raceDef.StartingSpells[i]);
                    }
                }
                ClassDefinitionSO classDef = Catalog.FindClass(CurrentProfile.Class);
                if (classDef != null)
                {
                    for (int i = 0; i < classDef.StartingSpells.Count; i++)
                    {
                        caster.LearnSpell(classDef.StartingSpells[i]);
                    }
                }
            }
        }

        private static void ApplyFallbackBonuses(Dictionary<AttributeType, int> totals, RaceId race, ClassId classId)
        {
            switch (race)
            {
                case RaceId.Human:
                    totals[AttributeType.Adventure] += 2;
                    totals[AttributeType.Charisma] += 2;
                    break;
                case RaceId.Elf:
                    totals[AttributeType.Agility] += 3;
                    totals[AttributeType.Intelligence] += 2;
                    break;
                case RaceId.Dwarf:
                    totals[AttributeType.Physique] += 3;
                    totals[AttributeType.Strength] += 2;
                    break;
                case RaceId.Minotaur:
                    totals[AttributeType.Strength] += 4;
                    totals[AttributeType.Physique] += 2;
                    break;
                case RaceId.Golem:
                    totals[AttributeType.Physique] += 4;
                    totals[AttributeType.Energy] += 2;
                    break;
                default:
                    totals[AttributeType.Energy] += 2;
                    totals[AttributeType.Agility] += 2;
                    break;
            }

            switch (classId)
            {
                case ClassId.Brawler:
                    totals[AttributeType.Strength] += 3;
                    totals[AttributeType.Agility] += 2;
                    break;
                case ClassId.Bulwark:
                    totals[AttributeType.Physique] += 4;
                    totals[AttributeType.Strength] += 1;
                    break;
                case ClassId.Magician:
                    totals[AttributeType.Intelligence] += 4;
                    totals[AttributeType.Memory] += 2;
                    break;
                case ClassId.Shadow:
                    totals[AttributeType.Agility] += 4;
                    totals[AttributeType.Adventure] += 2;
                    break;
                case ClassId.Shaman:
                    totals[AttributeType.Charisma] += 3;
                    totals[AttributeType.Energy] += 3;
                    break;
                case ClassId.Builder:
                    totals[AttributeType.Memory] += 3;
                    totals[AttributeType.Physique] += 2;
                    break;
            }
        }

        private void NotifyChanged()
        {
            if (OnProfileChanged != null)
            {
                OnProfileChanged(CurrentProfile);
            }
        }
    }
}
