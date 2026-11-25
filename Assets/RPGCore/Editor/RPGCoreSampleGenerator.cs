#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGCore.EditorTools
{
    /// <summary>
    /// Unity Editor utilities under Tools/RPG Core:
    /// 1. Generate clean-room sample ScriptableObjects (Races, Classes, Archetypes, Effects, Spells, SkillTree, RuneSets)
    /// 2. Import 21-column MasterSpellSettings CSV into SpellDefinitionSO assets
    /// 3. Create a ready-to-play 2D Sandbox Demo Scene
    /// </summary>
    public static class RPGCoreSampleGenerator
    {
        private const string SampleRoot = "Assets/RPGCore/GeneratedSamples";
        private const string ImportedSpellsRoot = "Assets/RPGCore/ImportedSpells";

        [MenuItem("Tools/RPG Core/1. Generate Sample ScriptableObjects")]
        public static void GenerateSampleAssets()
        {
            EnsureFolder(SampleRoot);
            EnsureFolder(SampleRoot + "/Character");
            EnsureFolder(SampleRoot + "/StackEffects");
            EnsureFolder(SampleRoot + "/Spells");
            EnsureFolder(SampleRoot + "/SkillTree");
            EnsureFolder(SampleRoot + "/RuneSets");

            // 1. Stack Effects
            StackEffectDefinitionSO bleed = CreateOrLoad<StackEffectDefinitionSO>(SampleRoot + "/StackEffects/Effect_Bleeding.asset");
            bleed.EffectType = StackEffectType.Bleeding;
            bleed.DisplayName = "Bleeding";
            bleed.IsDebuff = true;
            bleed.StackLimit = 10;
            bleed.DefaultDuration = 6f;
            bleed.TickInterval = 1f;
            bleed.TickBaseDamagePerStack = 3.5f;
            bleed.TickDamageType = DamageType.Strike;
            EditorUtility.SetDirty(bleed);

            StackEffectDefinitionSO burn = CreateOrLoad<StackEffectDefinitionSO>(SampleRoot + "/StackEffects/Effect_Burning.asset");
            burn.EffectType = StackEffectType.Burning;
            burn.DisplayName = "Burning";
            burn.IsDebuff = true;
            burn.StackLimit = 10;
            burn.DefaultDuration = 5f;
            burn.TickInterval = 1f;
            burn.TickBaseDamagePerStack = 4.5f;
            burn.TickDamageType = DamageType.Fire;
            EditorUtility.SetDirty(burn);

            StackEffectDefinitionSO chill = CreateOrLoad<StackEffectDefinitionSO>(SampleRoot + "/StackEffects/Effect_Chill.asset");
            chill.EffectType = StackEffectType.Chill;
            chill.DisplayName = "Chill";
            chill.IsDebuff = true;
            chill.StackLimit = 5;
            chill.DefaultDuration = 5f;
            chill.PerStackModifiers = new List<StatModifierEntry>
            {
                new StatModifierEntry(StatType.MoveSpeed, -0.08f, StatModMode.PercentAdd)
            };
            EditorUtility.SetDirty(chill);

            StackEffectDefinitionSO versatile = CreateOrLoad<StackEffectDefinitionSO>(SampleRoot + "/StackEffects/Effect_VersatileWarrior.asset");
            versatile.EffectType = StackEffectType.VersatileWarrior;
            versatile.DisplayName = "Versatile Warrior";
            versatile.IsDebuff = false;
            versatile.StackLimit = 3;
            versatile.DefaultDuration = 8f;
            versatile.PerStackModifiers = new List<StatModifierEntry>
            {
                new StatModifierEntry(StatType.PhysicalPower, 12f, StatModMode.Flat),
                new StatModifierEntry(StatType.MagicPower, 12f, StatModMode.Flat)
            };
            EditorUtility.SetDirty(versatile);

            // 2. Spells
            SpellDefinitionSO spFlurry = CreateOrLoad<SpellDefinitionSO>(SampleRoot + "/Spells/Spell_CrimsonFlurry.asset");
            spFlurry.SpellId = "CrimsonFlurry";
            spFlurry.DisplayName = "Crimson Flurry";
            spFlurry.Element = "Physical";
            spFlurry.Description = "Fast multi-strike dealing Strike damage and applying 2 Bleeding.";
            spFlurry.StaminaCost = 18f;
            spFlurry.Cooldown = 4f;
            spFlurry.BaseDamage = 26f;
            spFlurry.DamageType = DamageType.Strike;
            spFlurry.AppliesEffect = bleed;
            spFlurry.ApplyStackCount = 2;
            EditorUtility.SetDirty(spFlurry);

            SpellDefinitionSO spCinder = CreateOrLoad<SpellDefinitionSO>(SampleRoot + "/Spells/Spell_CinderBurst.asset");
            spCinder.SpellId = "CinderBurst";
            spCinder.DisplayName = "Cinder Burst";
            spCinder.Element = "Fire";
            spCinder.Description = "Explosive Fire wave applying 2 Burning and consuming Bleeding (+8% dmg/stack).";
            spCinder.ConcentrationCost = 16f;
            spCinder.Cooldown = 5f;
            spCinder.BaseDamage = 30f;
            spCinder.DamageType = DamageType.Fire;
            spCinder.AppliesEffect = burn;
            spCinder.ApplyStackCount = 2;
            spCinder.ConsumesEffect = StackEffectType.Bleeding;
            spCinder.MaxConsumeStacks = 10;
            spCinder.BonusDamagePctPerConsumedStack = 0.08f;
            EditorUtility.SetDirty(spCinder);

            SpellDefinitionSO spFrost = CreateOrLoad<SpellDefinitionSO>(SampleRoot + "/Spells/Spell_FrostShackle.asset");
            spFrost.SpellId = "FrostShackle";
            spFrost.DisplayName = "Frost Shackle";
            spFrost.Element = "Ice";
            spFrost.Description = "Ice nova with 2 charges, heavy Stun build-up, and 2 Chill.";
            spFrost.ConcentrationCost = 12f;
            spFrost.Cooldown = 6f;
            spFrost.Charges = 2;
            spFrost.ChargeRecharge = 6f;
            spFrost.BaseDamage = 22f;
            spFrost.DamageType = DamageType.Ice;
            spFrost.BaseStunBuildUp = 40f;
            spFrost.AppliesEffect = chill;
            spFrost.ApplyStackCount = 2;
            EditorUtility.SetDirty(spFrost);

            // 3. Races, Classes, Archetypes & Catalog
            RaceDefinitionSO rHuman = CreateOrLoad<RaceDefinitionSO>(SampleRoot + "/Character/Race_Human.asset");
            rHuman.Race = RaceId.Human;
            rHuman.DisplayName = "Human";
            rHuman.AttributeBonuses = new List<AttributeBonusEntry>
            {
                new AttributeBonusEntry(AttributeType.Adventure, 2),
                new AttributeBonusEntry(AttributeType.Charisma, 2)
            };
            rHuman.StartingSpells = new List<SpellDefinitionSO> { spFlurry };
            EditorUtility.SetDirty(rHuman);

            RaceDefinitionSO rElf = CreateOrLoad<RaceDefinitionSO>(SampleRoot + "/Character/Race_Elf.asset");
            rElf.Race = RaceId.Elf;
            rElf.DisplayName = "Elf";
            rElf.AttributeBonuses = new List<AttributeBonusEntry>
            {
                new AttributeBonusEntry(AttributeType.Agility, 3),
                new AttributeBonusEntry(AttributeType.Intelligence, 2)
            };
            rElf.StartingSpells = new List<SpellDefinitionSO> { spFrost };
            EditorUtility.SetDirty(rElf);

            ClassDefinitionSO cBrawler = CreateOrLoad<ClassDefinitionSO>(SampleRoot + "/Character/Class_Brawler.asset");
            cBrawler.Class = ClassId.Brawler;
            cBrawler.DisplayName = "Brawler";
            cBrawler.AttributeBonuses = new List<AttributeBonusEntry>
            {
                new AttributeBonusEntry(AttributeType.Strength, 3),
                new AttributeBonusEntry(AttributeType.Agility, 2)
            };
            EditorUtility.SetDirty(cBrawler);

            ClassDefinitionSO cMagician = CreateOrLoad<ClassDefinitionSO>(SampleRoot + "/Character/Class_Magician.asset");
            cMagician.Class = ClassId.Magician;
            cMagician.DisplayName = "Magician";
            cMagician.AttributeBonuses = new List<AttributeBonusEntry>
            {
                new AttributeBonusEntry(AttributeType.Intelligence, 4),
                new AttributeBonusEntry(AttributeType.Memory, 2)
            };
            cMagician.StartingSpells = new List<SpellDefinitionSO> { spCinder };
            EditorUtility.SetDirty(cMagician);

            ArchetypeDefinitionSO archWild = CreateOrLoad<ArchetypeDefinitionSO>(SampleRoot + "/Character/Archetype_Wildstrider.asset");
            archWild.ArchetypeId = "Wildstrider";
            archWild.DisplayName = "Wildstrider";
            archWild.Race = RaceId.Human;
            archWild.Class = ClassId.Brawler;
            archWild.StartingPassiveName = "Relentless Tempo";
            archWild.PassiveModifiers = new List<StatModifierEntry>
            {
                new StatModifierEntry(StatType.AttackSpeed, 0.10f, StatModMode.Flat)
            };
            EditorUtility.SetDirty(archWild);

            CharacterCatalogSO catalog = CreateOrLoad<CharacterCatalogSO>(SampleRoot + "/Character/CharacterCatalog.asset");
            catalog.Races = new List<RaceDefinitionSO> { rHuman, rElf };
            catalog.Classes = new List<ClassDefinitionSO> { cBrawler, cMagician };
            catalog.Archetypes = new List<ArchetypeDefinitionSO> { archWild };
            EditorUtility.SetDirty(catalog);

            // 4. Skill Tree Nodes (including MutuallyExclusiveWith)
            SkillTreeNodeSO nRoot = CreateOrLoad<SkillTreeNodeSO>(SampleRoot + "/SkillTree/Node_01_Foundation.asset");
            nRoot.NodeId = "Node_Foundation";
            nRoot.DisplayName = "Combat Foundation";
            nRoot.IsStartingNode = true;
            nRoot.StartUnlocked = true;
            nRoot.MaximumPoints = 3;
            nRoot.StatImprovementsPerRank = new List<StatModifierEntry>
            {
                new StatModifierEntry(StatType.PhysicalPower, 10f, StatModMode.Flat),
                new StatModifierEntry(StatType.MagicPower, 10f, StatModMode.Flat)
            };
            EditorUtility.SetDirty(nRoot);

            SkillTreeNodeSO nPyro = CreateOrLoad<SkillTreeNodeSO>(SampleRoot + "/SkillTree/Node_02A_PyroPath.asset");
            nPyro.NodeId = "Node_PyroPath";
            nPyro.DisplayName = "Path of Ash";
            nPyro.Description = "+25% Fire Damage. Mutually exclusive with Path of Frost.";
            nPyro.MaximumPoints = 1;
            nPyro.Prerequisites = new List<SkillTreeNodeSO> { nRoot };
            nPyro.AssociatedSpellId = "CinderBurst";
            nPyro.SpellDamageBonusPerRank = 0.25f;
            nPyro.StatImprovementsPerRank = new List<StatModifierEntry>
            {
                new StatModifierEntry(StatType.FireDamage, 0.25f, StatModMode.Flat)
            };

            SkillTreeNodeSO nFrost = CreateOrLoad<SkillTreeNodeSO>(SampleRoot + "/SkillTree/Node_02B_FrostPath.asset");
            nFrost.NodeId = "Node_FrostPath";
            nFrost.DisplayName = "Path of Frost";
            nFrost.Description = "+25% Ice Damage. Mutually exclusive with Path of Ash.";
            nFrost.MaximumPoints = 1;
            nFrost.Prerequisites = new List<SkillTreeNodeSO> { nRoot };
            nFrost.AssociatedSpellId = "FrostShackle";
            nFrost.SpellCooldownReductionPerRank = 0.20f;
            nFrost.StatImprovementsPerRank = new List<StatModifierEntry>
            {
                new StatModifierEntry(StatType.IceDamage, 0.25f, StatModMode.Flat)
            };

            nPyro.MutuallyExclusiveWith = new List<SkillTreeNodeSO> { nFrost };
            nFrost.MutuallyExclusiveWith = new List<SkillTreeNodeSO> { nPyro };
            EditorUtility.SetDirty(nPyro);
            EditorUtility.SetDirty(nFrost);

            // 5. Rune Set
            RuneSetDefinitionSO pyreSet = CreateOrLoad<RuneSetDefinitionSO>(SampleRoot + "/RuneSets/RuneSet_Pyreweaver.asset");
            pyreSet.SetId = "Pyreweaver";
            pyreSet.DisplayName = "Pyreweaver";
            pyreSet.BonusTiers = new List<RuneSetBonusTier>();
            RuneSetBonusTier t3 = new RuneSetBonusTier();
            t3.RequiredPieces = 3;
            t3.BonusTitle = "3-Piece: Ember Surge";
            t3.Description = "+20% Fire Damage & +10% Crit Chance";
            t3.Modifiers.Add(new StatModifierEntry(StatType.FireDamage, 0.20f, StatModMode.Flat));
            t3.Modifiers.Add(new StatModifierEntry(StatType.CritChance, 0.10f, StatModMode.Flat));
            pyreSet.BonusTiers.Add(t3);
            EditorUtility.SetDirty(pyreSet);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RPG Core] Generated sample ScriptableObjects under " + SampleRoot);
        }

        [MenuItem("Tools/RPG Core/2. Import MasterSpellSettings CSV...")]
        public static void ImportSpellsCsvMenu()
        {
            string defaultDir = Path.Combine(Application.dataPath, "RPGCore/SampleData");
            string filePath = EditorUtility.OpenFilePanel("Select MasterSpellSettings CSV (21 Columns)", defaultDir, "csv");
            if (string.IsNullOrEmpty(filePath))
            {
                return;
            }

            int imported = ImportSpellsFromCsvFile(filePath, ImportedSpellsRoot);
            EditorUtility.DisplayDialog("RPG Core CSV Importer",
                string.Format("Successfully imported/updated {0} SpellDefinitionSO assets into:\n{1}", imported, ImportedSpellsRoot),
                "OK");
        }

        public static int ImportSpellsFromCsvFile(string filePath, string outputAssetFolder)
        {
            if (!File.Exists(filePath))
            {
                return 0;
            }

            EnsureFolder(outputAssetFolder);
            string csvText = File.ReadAllText(filePath);
            List<Dictionary<string, string>> rows = CsvParser.ParseWithHeaders(csvText);
            int count = 0;

            for (int i = 0; i < rows.Count; i++)
            {
                Dictionary<string, string> row = rows[i];
                string spellId = GetCol(row, "Spell");
                if (string.IsNullOrEmpty(spellId))
                {
                    continue;
                }

                string safeFile = SanitizeFileName(spellId);
                string assetPath = string.Format("{0}/Spell_{1}.asset", outputAssetFolder, safeFile);
                SpellDefinitionSO asset = CreateOrLoad<SpellDefinitionSO>(assetPath);

                asset.SpellId = spellId;
                string displayName = GetCol(row, "Display Name");
                asset.DisplayName = string.IsNullOrEmpty(displayName) ? spellId : displayName;
                asset.Element = GetCol(row, "Element");
                asset.Description = GetCol(row, "Description");
                asset.ModifiersText = GetCol(row, "Modifiers");
                asset.EffectsText = GetCol(row, "Effects");

                asset.StaminaCost = ParseFloat(GetCol(row, "Stamina Cost"), 0f);
                asset.ConcentrationCost = ParseFloat(GetCol(row, "Concentration Cost"), 0f);
                asset.HealthCostPercent = ParseFloat(GetCol(row, "Health Cost %"), 0f);
                asset.Cooldown = ParseFloat(GetCol(row, "Cooldown"), 0f);
                asset.CastRadius = ParseFloat(GetCol(row, "Cast Radius"), 0f);
                asset.CastTime = ParseFloat(GetCol(row, "Cast Time"), 0f);
                asset.CastRestriction = ParseEnum(GetCol(row, "Cast Restriction"), CastRestriction.EnemyOnly);

                string ff = GetCol(row, "Friendly Fire");
                asset.FriendlyFire = string.Equals(ff, "true", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(ff, "All", StringComparison.OrdinalIgnoreCase);

                asset.SpellTags = new List<string>();
                string tagsRaw = GetCol(row, "Spell Tags");
                if (!string.IsNullOrEmpty(tagsRaw))
                {
                    string[] split = tagsRaw.Split(',');
                    for (int t = 0; t < split.Length; t++)
                    {
                        string trimmed = split[t].Trim();
                        if (!string.IsNullOrEmpty(trimmed))
                        {
                            asset.SpellTags.Add(trimmed);
                        }
                    }
                }

                asset.BaseDamage = ParseFloat(GetCol(row, "Base Damage"), 0f);
                asset.DamageType = ParseEnum(GetCol(row, "Damage Type"), DamageType.Strike);
                asset.SpellRadius = ParseFloat(GetCol(row, "Spell Radius"), 0f);
                asset.Charges = Mathf.Max(1, ParseInt(GetCol(row, "Charges"), 1));
                asset.ChargeRecharge = ParseFloat(GetCol(row, "Charge Recharge"), 0f);
                asset.ChargeTime = ParseFloat(GetCol(row, "Charge Time"), 0f);

                EditorUtility.SetDirty(asset);
                count++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return count;
        }

        [MenuItem("Tools/RPG Core/3. Create Playable Demo Scene")]
        public static void CreatePlayableDemoScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 1f);
            camObj.transform.position = new Vector3(-2.5f, 0f, -10f);

            GameObject demoObj = new GameObject("RPGCore_SandboxDemo");
            demoObj.AddComponent<RPGCoreSandboxDemo>();

            string scenePath = "Assets/RPGCore/RPGCore_DemoScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log("[RPG Core] Created Playable Demo Scene at " + scenePath + ". Press Play to test!");
        }

        private static T CreateOrLoad<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
            {
                return existing;
            }
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static string GetCol(Dictionary<string, string> row, string key)
        {
            string val;
            if (row.TryGetValue(key, out val) && val != null)
            {
                return val.Trim();
            }
            return string.Empty;
        }

        private static float ParseFloat(string s, float fallback)
        {
            float v;
            if (!string.IsNullOrEmpty(s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                return v;
            }
            return fallback;
        }

        private static int ParseInt(string s, int fallback)
        {
            int v;
            if (!string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
            {
                return v;
            }
            return fallback;
        }

        private static T ParseEnum<T>(string s, T fallback) where T : struct
        {
            if (string.IsNullOrEmpty(s))
            {
                return fallback;
            }
            try
            {
                return (T)Enum.Parse(typeof(T), s, true);
            }
            catch
            {
                return fallback;
            }
        }

        private static string SanitizeFileName(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string cleaned = raw;
            for (int i = 0; i < invalid.Length; i++)
            {
                cleaned = cleaned.Replace(invalid[i], '_');
            }
            return cleaned.Replace(' ', '_');
        }
    }
}
#endif
