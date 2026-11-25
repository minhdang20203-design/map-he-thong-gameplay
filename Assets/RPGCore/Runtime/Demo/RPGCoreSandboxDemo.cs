using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Zero-setup interactive PlayMode sandbox showcasing all 4 RPG Core modules:
    /// Tab 1: Character Creation + live 8-Channel Color Mask shader preview (procedural test sprite included!)
    /// Tab 2: Combat 2D (8-dir movement, 3-hit combo, Perfect Parry, Weapon Swap, Token AI)
    /// Tab 3: Skills, Skill Tree (Prerequisites, MutuallyExclusiveWith, Safe Refund, Respec, Search) & Damage Lab
    /// Tab 4: 8 Attributes, Derived Stats, 6 Rune Slots, Upgrade/Salvage Essence & 3/6 Set Bonuses
    /// </summary>
    public class RPGCoreSandboxDemo : MonoBehaviour
    {
        [Header("Optional Pre-Generated Assets (Auto-populated in memory if empty)")]
        public CharacterCatalogSO CharacterCatalog;
        public List<SpellDefinitionSO> SampleSpells = new List<SpellDefinitionSO>();
        public List<SkillTreeNodeSO> SampleSkillNodes = new List<SkillTreeNodeSO>();
        public List<RuneSetDefinitionSO> SampleRuneSets = new List<RuneSetDefinitionSO>();
        public List<StackEffectDefinitionSO> SampleStackEffects = new List<StackEffectDefinitionSO>();

        private int _activeTab;
        private readonly string[] _tabNames = new string[]
        {
            "1. Tạo NV & ColorMask",
            "2. Combat 2D & Parry",
            "3. Kỹ Năng & SkillTree",
            "4. Chỉ Số & Bộ Rune"
        };

        private GameObject _playerObj;
        private GameObject _enemyObj;
        private CharacterStats _playerStats;
        private CombatUnit2D _playerUnit;
        private CharacterAppearance2D _playerAppearance;
        private CharacterCreationController _creationCtrl;
        private PlayerCombatController2D _combatCtrl;
        private SpellCaster _spellCaster;
        private SkillTreeController _skillTree;
        private RuneEquipmentManager _runeMgr;

        private CombatUnit2D _enemyUnit;
        private EnemyCombatAI2D _enemyAI;
        private SpriteRenderer _enemyRenderer;

        private int _playerGold = 300;
        private ColorChannel _selectedColorChannel = ColorChannel.Green;
        private string _skillSearchQuery = string.Empty;
        private readonly List<string> _eventLog = new List<string>();
        private Vector2 _scrollPos;

        private void Start()
        {
            EnsureRuntimeSampleData();
            BuildArenaEntities();
            AddLog("RPG Core Sandbox sẵn sàng! Dùng WASD di chuyển, J đánh Combo 3 hit, K đỡ / Perfect Parry, Q đổi vũ khí.");
        }

        private void Update()
        {
            // Visual flash on enemy during telegraphed wind-up so Perfect Parry timing is crystal clear
            if (_enemyRenderer != null && _enemyAI != null)
            {
                if (_enemyAI.CurrentState == EnemyAIState.WindUp)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
                    _enemyRenderer.color = Color.Lerp(new Color(1f, 0.35f, 0.2f, 1f), Color.yellow, pulse);
                }
                else if (_enemyUnit != null && _enemyUnit.IsStunned)
                {
                    _enemyRenderer.color = new Color(0.6f, 0.7f, 1f, 1f);
                }
                else if (_enemyUnit != null && _enemyUnit.IsDead)
                {
                    _enemyRenderer.color = new Color(0.35f, 0.35f, 0.35f, 0.6f);
                }
                else
                {
                    _enemyRenderer.color = Color.white;
                }
            }
        }

        private void EnsureRuntimeSampleData()
        {
            // Stack effects
            if (SampleStackEffects.Count == 0)
            {
                SampleStackEffects.Add(CreateRuntimeStack(StackEffectType.Bleeding, "Bleeding", true, 10, 6f, 3.5f, DamageType.Strike));
                SampleStackEffects.Add(CreateRuntimeStack(StackEffectType.Burning, "Burning", true, 10, 5f, 4.5f, DamageType.Fire));
                SampleStackEffects.Add(CreateRuntimeStack(StackEffectType.Poison, "Poison", true, 12, 7f, 2.5f, DamageType.Decay));
                SampleStackEffects.Add(CreateRuntimeStack(StackEffectType.Chill, "Chill", true, 5, 5f, 0f, DamageType.Ice));
                StackEffectDefinitionSO versatile = CreateRuntimeStack(StackEffectType.VersatileWarrior, "Versatile Warrior", false, 3, 8f, 0f, DamageType.Strike);
                versatile.PerStackModifiers.Add(new StatModifierEntry(StatType.PhysicalPower, 12f, StatModMode.Flat));
                versatile.PerStackModifiers.Add(new StatModifierEntry(StatType.MagicPower, 12f, StatModMode.Flat));
                SampleStackEffects.Add(versatile);
            }

            StackEffectDefinitionSO bleedDef = FindStack(StackEffectType.Bleeding);
            StackEffectDefinitionSO burnDef = FindStack(StackEffectType.Burning);
            StackEffectDefinitionSO poisonDef = FindStack(StackEffectType.Poison);
            StackEffectDefinitionSO chillDef = FindStack(StackEffectType.Chill);

            // Spells
            if (SampleSpells.Count == 0)
            {
                SpellDefinitionSO s1 = ScriptableObject.CreateInstance<SpellDefinitionSO>();
                s1.SpellId = "CrimsonFlurry";
                s1.DisplayName = "Crimson Flurry";
                s1.Element = "Physical";
                s1.Description = "Slash rapidly dealing Strike damage and applying 2 Bleeding.";
                s1.StaminaCost = 18f;
                s1.Cooldown = 4f;
                s1.BaseDamage = 26f;
                s1.DamageType = DamageType.Strike;
                s1.AppliesEffect = bleedDef;
                s1.ApplyStackCount = 2;
                SampleSpells.Add(s1);

                SpellDefinitionSO s2 = ScriptableObject.CreateInstance<SpellDefinitionSO>();
                s2.SpellId = "CinderBurst";
                s2.DisplayName = "Cinder Burst";
                s2.Element = "Fire";
                s2.Description = "Unleashes Fire damage, applies 2 Burning, and consumes Bleeding for +8% dmg/stack.";
                s2.ConcentrationCost = 16f;
                s2.Cooldown = 5f;
                s2.BaseDamage = 30f;
                s2.DamageType = DamageType.Fire;
                s2.AppliesEffect = burnDef;
                s2.ApplyStackCount = 2;
                s2.ConsumesEffect = StackEffectType.Bleeding;
                s2.MaxConsumeStacks = 10;
                s2.BonusDamagePctPerConsumedStack = 0.08f;
                SampleSpells.Add(s2);

                SpellDefinitionSO s3 = ScriptableObject.CreateInstance<SpellDefinitionSO>();
                s3.SpellId = "FrostShackle";
                s3.DisplayName = "Frost Shackle";
                s3.Element = "Ice";
                s3.Description = "Deals Ice damage, heavy Stun build-up, and applies 2 Chill (2 Charges).";
                s3.ConcentrationCost = 12f;
                s3.Cooldown = 6f;
                s3.Charges = 2;
                s3.ChargeRecharge = 6f;
                s3.BaseDamage = 22f;
                s3.DamageType = DamageType.Ice;
                s3.BaseStunBuildUp = 40f;
                s3.AppliesEffect = chillDef;
                s3.ApplyStackCount = 2;
                SampleSpells.Add(s3);

                SpellDefinitionSO s4 = ScriptableObject.CreateInstance<SpellDefinitionSO>();
                s4.SpellId = "VenomDetonate";
                s4.DisplayName = "Venom Detonate";
                s4.Element = "Decay";
                s4.Description = "Applies 3 Poison or heals self if needed.";
                s4.StaminaCost = 10f;
                s4.ConcentrationCost = 10f;
                s4.Cooldown = 4f;
                s4.BaseDamage = 24f;
                s4.DamageType = DamageType.Decay;
                s4.AppliesEffect = poisonDef;
                s4.ApplyStackCount = 3;
                SampleSpells.Add(s4);
            }

            // Skill Tree Nodes (with Prerequisites + MutuallyExclusiveWith branch pair)
            if (SampleSkillNodes.Count == 0)
            {
                SkillTreeNodeSO root = ScriptableObject.CreateInstance<SkillTreeNodeSO>();
                root.NodeId = "Node_Foundation";
                root.DisplayName = "Combat Foundation";
                root.Description = "+10 Physical & Magic Power per rank.";
                root.IsStartingNode = true;
                root.StartUnlocked = true;
                root.MaximumPoints = 3;
                root.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.PhysicalPower, 10f, StatModMode.Flat));
                root.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.MagicPower, 10f, StatModMode.Flat));

                SkillTreeNodeSO branchPyro = ScriptableObject.CreateInstance<SkillTreeNodeSO>();
                branchPyro.NodeId = "Node_PyroPath";
                branchPyro.DisplayName = "Path of Ash (Exclusive A)";
                branchPyro.Description = "+25% Fire Damage, +15% Crit vs Burning. Locks Path of Frost!";
                branchPyro.MaximumPoints = 1;
                branchPyro.Prerequisites.Add(root);
                branchPyro.AssociatedSpellId = "CinderBurst";
                branchPyro.SpellUpgradeName = "Scorching Burst";
                branchPyro.SpellDamageBonusPerRank = 0.25f;
                branchPyro.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.FireDamage, 0.25f, StatModMode.Flat));
                branchPyro.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.CritChanceVsBurning, 0.15f, StatModMode.Flat));

                SkillTreeNodeSO branchFrost = ScriptableObject.CreateInstance<SkillTreeNodeSO>();
                branchFrost.NodeId = "Node_FrostPath";
                branchFrost.DisplayName = "Path of Frost (Exclusive B)";
                branchFrost.Description = "+25% Ice Damage, +20% Damage vs Chilled. Locks Path of Ash!";
                branchFrost.MaximumPoints = 1;
                branchFrost.Prerequisites.Add(root);
                branchFrost.AssociatedSpellId = "FrostShackle";
                branchFrost.SpellUpgradeName = "Glacial Lock";
                branchFrost.SpellCooldownReductionPerRank = 0.20f;
                branchFrost.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.IceDamage, 0.25f, StatModMode.Flat));
                branchFrost.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.DamageVsChilled, 0.20f, StatModMode.Flat));

                branchPyro.MutuallyExclusiveWith.Add(branchFrost);
                branchFrost.MutuallyExclusiveWith.Add(branchPyro);

                SkillTreeNodeSO executioner = ScriptableObject.CreateInstance<SkillTreeNodeSO>();
                executioner.NodeId = "Node_Executioner";
                executioner.DisplayName = "Executioner Instinct";
                executioner.Description = "+30% Damage vs targets below 40% HP & +20% Damage vs Bleeding.";
                executioner.MaximumPoints = 2;
                executioner.Prerequisites.Add(root);
                executioner.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.DamageVsLowHealth40, 0.15f, StatModMode.Flat));
                executioner.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.DamageVsBleeding, 0.10f, StatModMode.Flat));

                SkillTreeNodeSO capstone = ScriptableObject.CreateInstance<SkillTreeNodeSO>();
                capstone.NodeId = "Node_Capstone";
                capstone.DisplayName = "Grandmaster Edge";
                capstone.Description = "Requires 3 total points. +15% Crit Chance & +25% Armor Penetration.";
                capstone.MaximumPoints = 1;
                capstone.AdditionalBranchPointsRequired = 3;
                capstone.Prerequisites.Add(executioner);
                capstone.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.CritChance, 0.15f, StatModMode.Flat));
                capstone.StatImprovementsPerRank.Add(new StatModifierEntry(StatType.ArmorPenetration, 0.25f, StatModMode.Flat));

                SampleSkillNodes.Add(root);
                SampleSkillNodes.Add(branchPyro);
                SampleSkillNodes.Add(branchFrost);
                SampleSkillNodes.Add(executioner);
                SampleSkillNodes.Add(capstone);
            }

            // Rune Sets (3-piece & 6-piece bonuses)
            if (SampleRuneSets.Count == 0)
            {
                RuneSetDefinitionSO pyre = ScriptableObject.CreateInstance<RuneSetDefinitionSO>();
                pyre.SetId = "Pyreweaver";
                pyre.DisplayName = "Pyreweaver";
                pyre.Description = "Fire & Crit focused set.";
                RuneSetBonusTier pyre3 = new RuneSetBonusTier();
                pyre3.RequiredPieces = 3;
                pyre3.BonusTitle = "3-Piece: Ember Surge";
                pyre3.Description = "+20% Fire Damage & +10% Crit Chance";
                pyre3.Modifiers.Add(new StatModifierEntry(StatType.FireDamage, 0.20f, StatModMode.Flat));
                pyre3.Modifiers.Add(new StatModifierEntry(StatType.CritChance, 0.10f, StatModMode.Flat));
                RuneSetBonusTier pyre6 = new RuneSetBonusTier();
                pyre6.RequiredPieces = 6;
                pyre6.BonusTitle = "6-Piece: Solar Nova";
                pyre6.Description = "+40% Damage vs Burning & +30% Crit Damage";
                pyre6.Modifiers.Add(new StatModifierEntry(StatType.DamageVsBurning, 0.40f, StatModMode.Flat));
                pyre6.Modifiers.Add(new StatModifierEntry(StatType.CritDamage, 0.30f, StatModMode.Flat));
                pyre.BonusTiers.Add(pyre3);
                pyre.BonusTiers.Add(pyre6);
                SampleRuneSets.Add(pyre);

                RuneSetDefinitionSO iron = ScriptableObject.CreateInstance<RuneSetDefinitionSO>();
                iron.SetId = "Ironheart";
                iron.DisplayName = "Ironheart";
                iron.Description = "Defense & Guard focused set.";
                RuneSetBonusTier iron3 = new RuneSetBonusTier();
                iron3.RequiredPieces = 3;
                iron3.BonusTitle = "3-Piece: Bulwark Stance";
                iron3.Description = "+35 Armor & +15% Guard Efficiency";
                iron3.Modifiers.Add(new StatModifierEntry(StatType.Armor, 35f, StatModMode.Flat));
                iron3.Modifiers.Add(new StatModifierEntry(StatType.GuardEfficiency, 0.15f, StatModMode.Flat));
                iron.BonusTiers.Add(iron3);
                SampleRuneSets.Add(iron);
            }
        }

        private void BuildArenaEntities()
        {
            if (CombatTokenDirector.Instance == null)
            {
                GameObject dirObj = new GameObject("CombatTokenDirector");
                dirObj.AddComponent<CombatTokenDirector>();
            }

            // Build procedural 32x32 pixel knight sprite + matching 8-channel Color Mask texture!
            Texture2D diffuseTex;
            Texture2D maskTex;
            CreateProceduralColorMaskTestTextures(out diffuseTex, out maskTex);
            Sprite knightSprite = Sprite.Create(diffuseTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 16f);

            // Spawn Player
            _playerObj = new GameObject("Player_Hero");
            _playerObj.transform.position = new Vector3(-2.0f, 0f, 0f);
            SpriteRenderer playerSr = _playerObj.AddComponent<SpriteRenderer>();
            playerSr.sprite = knightSprite;

            Shader cmShader = Shader.Find("RPGCore/URP2D ColorMask 8-Channel Lit");
            if (cmShader != null)
            {
                playerSr.sharedMaterial = new Material(cmShader);
            }

            _playerStats = _playerObj.AddComponent<CharacterStats>();
            _playerUnit = _playerObj.AddComponent<CombatUnit2D>();
            _playerUnit.UnitName = "Hero";
            _playerUnit.IsPlayerTeam = true;

            _playerAppearance = _playerObj.AddComponent<CharacterAppearance2D>();
            _playerAppearance.TargetRenderers = new SpriteRenderer[] { playerSr };
            _playerAppearance.OverrideColorMaskTexture = maskTex;
            _playerAppearance.SetColors(AppearanceColors.CreateDefault());

            _spellCaster = _playerObj.AddComponent<SpellCaster>();
            for (int i = 0; i < SampleSpells.Count; i++)
            {
                _spellCaster.LearnSpell(SampleSpells[i]);
            }
            _spellCaster.OnSpellExecuted += delegate(SpellDefinitionSO sp, CombatUnit2D tgt, DamageResult res)
            {
                AddLog(string.Format("[SPELL] {0} -> {1:0.0} {2}{3}",
                    sp.DisplayName, res.FinalAmount, res.Type, res.WasCrit ? " [CRIT!]" : string.Empty));
            };

            _skillTree = _playerObj.AddComponent<SkillTreeController>();
            _skillTree.AllNodes = new List<SkillTreeNodeSO>(SampleSkillNodes);
            _skillTree.AvailableSkillPoints = 6;
            _skillTree.RebuildLookup();

            _runeMgr = _playerObj.AddComponent<RuneEquipmentManager>();
            _runeMgr.RegisteredSets = new List<RuneSetDefinitionSO>(SampleRuneSets);
            _runeMgr.Bind(_playerStats);
            PopulateSampleRuneBag();

            _combatCtrl = _playerObj.AddComponent<PlayerCombatController2D>();
            _combatCtrl.VersatileWarriorEffect = FindStack(StackEffectType.VersatileWarrior);
            _combatCtrl.OnCombatLog += AddLog;

            _creationCtrl = _playerObj.AddComponent<CharacterCreationController>();
            _creationCtrl.Catalog = CharacterCatalog;
            _creationCtrl.PreviewAppearance = _playerAppearance;
            _creationCtrl.ApplyProfileToCharacter(_playerStats, _playerAppearance, _spellCaster);

            _playerUnit.OnDamagePopup += delegate(DamagePopupData pop)
            {
                if (!string.IsNullOrEmpty(pop.LabelOverride))
                {
                    AddLog(string.Format("[HERO] {0}", pop.LabelOverride));
                }
            };

            // Spawn Training Enemy
            _enemyObj = new GameObject("Enemy_TrainingDummy");
            _enemyObj.transform.position = new Vector3(0.5f, 0f, 0f);
            _enemyRenderer = _enemyObj.AddComponent<SpriteRenderer>();
            _enemyRenderer.sprite = knightSprite;
            _enemyRenderer.flipX = true;

            CharacterStats enemyStats = _enemyObj.AddComponent<CharacterStats>();
            enemyStats.BaseMaxHealth = 450f;
            enemyStats.SetBaseAttribute(AttributeType.Physique, 14);
            enemyStats.AddModifier(new StatModifier(StatType.Armor, 25f, StatModMode.Flat, "DummyBase"));
            enemyStats.AddModifier(new StatModifier(StatType.Resistance, 18f, StatModMode.Flat, "DummyBase"));

            _enemyUnit = _enemyObj.AddComponent<CombatUnit2D>();
            _enemyUnit.UnitName = "Training Golem";
            _enemyUnit.IsPlayerTeam = false;
            _enemyUnit.ResetResourcesFull();
            _enemyUnit.OnDamagePopup += delegate(DamagePopupData pop)
            {
                if (!string.IsNullOrEmpty(pop.LabelOverride))
                {
                    AddLog(string.Format("[ENEMY] {0}", pop.LabelOverride));
                }
            };

            _enemyAI = _enemyObj.AddComponent<EnemyCombatAI2D>();
            _enemyAI.Target = _playerUnit;
            _enemyAI.AutoEngage = false;
            _enemyAI.OnAILog += AddLog;
        }

        private void PopulateSampleRuneBag()
        {
            _runeMgr.AddToBag(RuneItemData.CreateSample("r1", "Pyre Crown", "Pyreweaver", RuneSlotType.Slot1_Crown, RuneRarity.Heroic, 4,
                new RuneStatRoll(StatType.MagicPower, 18f, StatModMode.Flat),
                new RuneStatRoll(StatType.FireDamage, 0.08f, StatModMode.Flat)));
            _runeMgr.AddToBag(RuneItemData.CreateSample("r2", "Pyre Heart", "Pyreweaver", RuneSlotType.Slot2_Heart, RuneRarity.Rare, 3,
                new RuneStatRoll(StatType.MaxHealth, 45f, StatModMode.Flat),
                new RuneStatRoll(StatType.CritChance, 0.04f, StatModMode.Flat)));
            _runeMgr.AddToBag(RuneItemData.CreateSample("r3", "Pyre Edge", "Pyreweaver", RuneSlotType.Slot3_Edge, RuneRarity.Mythical, 5,
                new RuneStatRoll(StatType.PhysicalPower, 22f, StatModMode.Flat),
                new RuneStatRoll(StatType.CritDamage, 0.14f, StatModMode.Flat)));
            _runeMgr.AddToBag(RuneItemData.CreateSample("r4", "Pyre Aegis", "Pyreweaver", RuneSlotType.Slot4_Aegis, RuneRarity.Ancient, 5,
                new RuneStatRoll(StatType.Armor, 20f, StatModMode.Flat),
                new RuneStatRoll(StatType.FirePiercing, 12f, StatModMode.Flat)));
            _runeMgr.AddToBag(RuneItemData.CreateSample("r5", "Pyre Stride", "Pyreweaver", RuneSlotType.Slot5_Stride, RuneRarity.Uncommon, 2,
                new RuneStatRoll(StatType.MoveSpeed, 0.6f, StatModMode.Flat),
                new RuneStatRoll(StatType.AttackSpeed, 0.08f, StatModMode.Flat)));
            _runeMgr.AddToBag(RuneItemData.CreateSample("r6", "Pyre Sigil", "Pyreweaver", RuneSlotType.Slot6_Sigil, RuneRarity.Heroic, 4,
                new RuneStatRoll(StatType.SpellHaste, 0.10f, StatModMode.Flat),
                new RuneStatRoll(StatType.DamageVsBurning, 0.12f, StatModMode.Flat)));
            _runeMgr.AddToBag(RuneItemData.CreateSample("r7", "Iron Aegis", "Ironheart", RuneSlotType.Slot4_Aegis, RuneRarity.Rare, 3,
                new RuneStatRoll(StatType.Armor, 28f, StatModMode.Flat),
                new RuneStatRoll(StatType.GuardEfficiency, 0.05f, StatModMode.Flat)));
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, 510, Screen.height - 24), GUI.skin.box);
            GUILayout.Label("<b>RPG CORE SYSTEMS — URP 2D SANDBOX</b>");
            _activeTab = GUILayout.Toolbar(_activeTab, _tabNames);
            GUILayout.Space(6);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.Height(Screen.height - 220));
            if (_activeTab == 0)
            {
                DrawCharacterCreationTab();
            }
            else if (_activeTab == 1)
            {
                DrawCombatTab();
            }
            else if (_activeTab == 2)
            {
                DrawSkillsAndTreeTab();
            }
            else
            {
                DrawStatsAndRunesTab();
            }
            GUILayout.EndScrollView();

            GUILayout.Space(4);
            GUILayout.Label("<b>Nhật ký sự kiện (Live Log):</b>");
            int start = Mathf.Max(0, _eventLog.Count - 6);
            for (int i = start; i < _eventLog.Count; i++)
            {
                GUILayout.Label(_eventLog[i]);
            }
            GUILayout.EndArea();
        }

        private void DrawCharacterCreationTab()
        {
            GUILayout.Label(string.Format("Archetype hiện tại: <b>{0}</b> | Persona: <b>{1}</b>",
                _creationCtrl.CurrentProfile.ArchetypeId, _creationCtrl.CurrentProfile.Persona));

            GUILayout.Label("Chủng tộc (Race):");
            GUILayout.BeginHorizontal();
            RaceId[] sampleRaces = new RaceId[] { RaceId.Human, RaceId.Elf, RaceId.Dwarf, RaceId.Minotaur, RaceId.Golem };
            for (int i = 0; i < sampleRaces.Length; i++)
            {
                if (GUILayout.Button(sampleRaces[i].ToString()))
                {
                    _creationCtrl.SetRace(sampleRaces[i]);
                    _creationCtrl.ApplyProfileToCharacter(_playerStats, _playerAppearance, _spellCaster);
                    _playerUnit.ResetResourcesFull();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("Hệ phái (Class):");
            GUILayout.BeginHorizontal();
            ClassId[] sampleClasses = new ClassId[] { ClassId.Brawler, ClassId.Bulwark, ClassId.Magician, ClassId.Shadow, ClassId.Shaman };
            for (int i = 0; i < sampleClasses.Length; i++)
            {
                if (GUILayout.Button(sampleClasses[i].ToString()))
                {
                    _creationCtrl.SetClass(sampleClasses[i]);
                    _creationCtrl.ApplyProfileToCharacter(_playerStats, _playerAppearance, _spellCaster);
                    _playerUnit.ResetResourcesFull();
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("Tính cách (Persona):");
            GUILayout.BeginHorizontal();
            PersonaType[] personas = new PersonaType[] { PersonaType.Heroic, PersonaType.Stoic, PersonaType.Joker, PersonaType.Scholar };
            for (int i = 0; i < personas.Length; i++)
            {
                if (GUILayout.Button(personas[i].ToString()))
                {
                    _creationCtrl.SetPersona(personas[i]);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label(string.Format("<b>Đổi màu Color Mask 8 kênh</b> — Đang chọn kênh: <b>{0}</b>", _selectedColorChannel));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 4; i++)
            {
                ColorChannel ch = (ColorChannel)i;
                if (GUILayout.Button(ch.ToString())) _selectedColorChannel = ch;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            for (int i = 4; i < 8; i++)
            {
                ColorChannel ch = (ColorChannel)i;
                if (GUILayout.Button(ch.ToString())) _selectedColorChannel = ch;
            }
            GUILayout.EndHorizontal();

            Color[] swatches = CharacterCreationController.GetDefaultSwatches();
            GUILayout.BeginHorizontal();
            for (int i = 0; i < swatches.Length; i++)
            {
                if (i == 6)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = swatches[i];
                if (GUILayout.Button(" ", GUILayout.Height(24)))
                {
                    _creationCtrl.SetChannelColor(_selectedColorChannel, swatches[i]);
                }
                GUI.backgroundColor = prevBg;
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Ngẫu nhiên cả 8 kênh màu (Randomize)"))
            {
                _creationCtrl.RandomizeColors();
            }

            GUILayout.Label("Chuỗi màu nén (Compact Hex 48 ký tự):");
            GUILayout.TextField(_creationCtrl.CurrentProfile.Colors.ToCompactString());
        }

        private void DrawCombatTab()
        {
            GUILayout.Label(string.Format("<b>HERO:</b> HP {0:0}/{1:0} | Stamina {2:0}/{3:0} | Conc {4:0}/{5:0}",
                _playerUnit.CurrentHealth, _playerUnit.MaxHealth,
                _playerUnit.CurrentStamina, _playerUnit.MaxStamina,
                _playerUnit.CurrentConcentration, _playerUnit.MaxConcentration));
            GUILayout.Label(string.Format("Stance: <b>{0}</b> | Facing: <b>{1}</b> | Anim: <b>{2}</b> | Combo: <b>{3}/3</b> | Counter: <b>{4}</b>",
                _combatCtrl.CurrentStance, _combatCtrl.Facing, _combatCtrl.CurrentAnimState,
                _combatCtrl.CurrentComboStep, _combatCtrl.HasCounterReady ? "READY!" : "No"));

            GUILayout.Space(4);
            GUILayout.Label(string.Format("<b>ENEMY ({0}):</b> HP {1:0}/{2:0} | Stun {3:0}/{4:0} | State: <b>{5}</b>",
                _enemyUnit.UnitName, _enemyUnit.CurrentHealth, _enemyUnit.MaxHealth,
                _enemyUnit.CurrentStunBuildUp, _enemyUnit.MaxStunThreshold, _enemyAI.CurrentState));
            if (CombatTokenDirector.Instance != null)
            {
                GUILayout.Label(string.Format("Token Director: {0}/{1} token sẵn sàng",
                    CombatTokenDirector.Instance.AvailableTokens, CombatTokenDirector.Instance.MaxTokens));
            }

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Đánh Combo (J)")) _combatCtrl.RequestAttack();
            if (GUILayout.Button("Đỡ / Perfect Parry (K)")) _combatCtrl.StartParryHold();
            if (GUILayout.Button("Thả Đỡ")) _combatCtrl.StopParryHold();
            if (GUILayout.Button("Đổi Vũ Khí (Q)")) _combatCtrl.RequestWeaponSwap();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Quái tung đòn báo hiệu (Tập Perfect Parry!)"))
            {
                _enemyAI.TriggerTestTelegraphedAttack(_playerUnit);
            }
            if (GUILayout.Button(_enemyAI.AutoEngage ? "Tắt AI tự đánh" : "Bật AI tự đánh"))
            {
                _enemyAI.AutoEngage = !_enemyAI.AutoEngage;
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Hồi đầy máu / Hồi sinh Hero & Quái"))
            {
                _playerUnit.ResetResourcesFull();
                _enemyUnit.ResetResourcesFull();
                _playerUnit.Statuses.ClearAll();
                _enemyUnit.Statuses.ClearAll();
            }
        }

        private void DrawSkillsAndTreeTab()
        {
            GUILayout.Label("<b>Kỹ năng đã học (Bấm để tung vào Quái):</b>");
            List<SpellRuntimeState> spells = _spellCaster.GetKnownSpells();
            for (int i = 0; i < spells.Count; i++)
            {
                SpellRuntimeState st = spells[i];
                string btnLabel = string.Format("{0} [{1}] (CD:{2:0.0}s | Charges:{3}/{4})",
                    st.Definition.DisplayName, st.Definition.DamageType, st.CooldownRemaining,
                    st.CurrentCharges, Mathf.Max(1, st.Definition.Charges));
                if (GUILayout.Button(btnLabel))
                {
                    string reason;
                    if (!_spellCaster.TryCast(st.Definition.SpellId, _enemyUnit, out reason))
                    {
                        AddLog("Không thể dùng chiêu: " + reason);
                    }
                }
            }

            GUILayout.Space(8);
            GUILayout.Label(string.Format("<b>Cây Kỹ Năng</b> — Điểm còn: <b>{0}</b> | Đã cộng: <b>{1}</b> | Gold: <b>{2}</b>",
                _skillTree.AvailableSkillPoints, _skillTree.GetTotalInvestedPoints(), _playerGold));

            GUILayout.BeginHorizontal();
            GUILayout.Label("Tìm node:", GUILayout.Width(65));
            _skillSearchQuery = GUILayout.TextField(_skillSearchQuery);
            GUILayout.EndHorizontal();

            List<SkillTreeNodeSO> searchMatches = _skillTree.SearchNodes(_skillSearchQuery);
            for (int i = 0; i < _skillTree.AllNodes.Count; i++)
            {
                SkillTreeNodeSO n = _skillTree.AllNodes[i];
                bool highlighted = !string.IsNullOrEmpty(_skillSearchQuery) && searchMatches.Contains(n);
                int pts = _skillTree.GetPoints(n.NodeId);
                SkillNodeVisualState vis = _skillTree.GetNodeVisualState(n.NodeId);

                GUILayout.BeginHorizontal(GUI.skin.box);
                string title = string.Format("{0}{1} ({2}/{3}) [{4}]\n<i>{5}</i>",
                    highlighted ? "★ " : string.Empty, n.DisplayName, pts, n.MaximumPoints, vis, n.Description);
                GUILayout.Label(title, GUILayout.Width(320));
                if (GUILayout.Button("+1", GUILayout.Width(45)))
                {
                    string reason;
                    if (!_skillTree.InvestPoint(n.NodeId, out reason)) AddLog(reason);
                }
                if (GUILayout.Button("-1", GUILayout.Width(45)))
                {
                    string reason;
                    if (!_skillTree.RefundPoint(n.NodeId, out reason)) AddLog(reason);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Respec (Tốn Gold)"))
            {
                string msg;
                _skillTree.RespecAll(false, ref _playerGold, out msg);
                AddLog(msg);
            }
            if (GUILayout.Button("Respec Miễn Phí"))
            {
                string msg;
                _skillTree.RespecAll(true, ref _playerGold, out msg);
                AddLog(msg);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawStatsAndRunesTab()
        {
            GUILayout.Label("<b>8 Thuộc tính cốt lõi:</b>");
            GUILayout.Label(string.Format("STR:{0} AGI:{1} PHY:{2} INT:{3} | MEM:{4} CHA:{5} ADV:{6} ENE:{7}",
                _playerStats.GetAttribute(AttributeType.Strength),
                _playerStats.GetAttribute(AttributeType.Agility),
                _playerStats.GetAttribute(AttributeType.Physique),
                _playerStats.GetAttribute(AttributeType.Intelligence),
                _playerStats.GetAttribute(AttributeType.Memory),
                _playerStats.GetAttribute(AttributeType.Charisma),
                _playerStats.GetAttribute(AttributeType.Adventure),
                _playerStats.GetAttribute(AttributeType.Energy)));

            GUILayout.Label(string.Format("PhysPow:{0:0.0} | MagPow:{1:0.0} | Crit:{2:0.0}% (x{3:0.00}) | Armor:{4:0.0} | Res:{5:0.0} | Guard:{6:0}%",
                _playerStats.GetStat(StatType.PhysicalPower),
                _playerStats.GetStat(StatType.MagicPower),
                _playerStats.GetStat(StatType.CritChance) * 100f,
                _playerStats.GetStat(StatType.CritDamage),
                _playerStats.GetStat(StatType.Armor),
                _playerStats.GetStat(StatType.Resistance),
                _playerStats.GetStat(StatType.GuardEfficiency) * 100f));

            GUILayout.Space(6);
            GUILayout.Label(string.Format("<b>Trang bị Bộ Rune (6 Ô)</b> — Essence: <b>{0}</b>", _runeMgr.Essence));

            List<string> activeSets = _runeMgr.GetActiveSetBonusSummaries();
            if (activeSets.Count == 0)
            {
                GUILayout.Label("<i>Chưa kích hoạt mốc Bộ Rune nào (mặc từ 3 món cùng bộ để kích hoạt).</i>");
            }
            else
            {
                for (int i = 0; i < activeSets.Count; i++)
                {
                    GUILayout.Label("<b>" + activeSets[i] + "</b>");
                }
            }

            for (int s = 0; s < 6; s++)
            {
                RuneSlotType slot = (RuneSlotType)s;
                RuneItemData eq = _runeMgr.GetEquipped(slot);
                GUILayout.BeginHorizontal();
                if (eq == null)
                {
                    GUILayout.Label(string.Format("{0}: [Trống]", slot));
                }
                else
                {
                    GUILayout.Label(string.Format("{0}: {1} +{2} ({3}, {4}★, {5})",
                        slot, eq.RuneName, eq.Level, eq.Rarity, eq.Stars, eq.SetId), GUILayout.Width(285));
                    if (GUILayout.Button("Up", GUILayout.Width(40)))
                    {
                        string msg;
                        _runeMgr.UpgradeRune(eq, out msg);
                        AddLog(msg);
                    }
                    if (GUILayout.Button("Tháo", GUILayout.Width(50)))
                    {
                        _runeMgr.UnequipSlot(slot);
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4);
            GUILayout.Label("<b>Túi Rune:</b>");
            List<RuneItemData> bag = _runeMgr.GetBagRunes();
            for (int i = bag.Count - 1; i >= 0; i--)
            {
                RuneItemData item = bag[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(string.Format("{0} +{1} [{2} | {3} | {4}★]",
                    item.RuneName, item.Level, item.SetId, item.Rarity, item.Stars), GUILayout.Width(270));
                if (GUILayout.Button("Mặc", GUILayout.Width(50)))
                {
                    _runeMgr.EquipRune(item);
                }
                if (GUILayout.Button("Phân rã", GUILayout.Width(65)))
                {
                    int gained = _runeMgr.BreakdownRune(item);
                    AddLog(string.Format("Phân rã {0} nhận +{1} Essence.", item.RuneName, gained));
                }
                GUILayout.EndHorizontal();
            }
        }

        private StackEffectDefinitionSO FindStack(StackEffectType type)
        {
            for (int i = 0; i < SampleStackEffects.Count; i++)
            {
                if (SampleStackEffects[i] != null && SampleStackEffects[i].EffectType == type)
                {
                    return SampleStackEffects[i];
                }
            }
            return null;
        }

        private static StackEffectDefinitionSO CreateRuntimeStack(
            StackEffectType type, string name, bool isDebuff, int limit, float dur, float dotPerStack, DamageType dotType)
        {
            StackEffectDefinitionSO def = ScriptableObject.CreateInstance<StackEffectDefinitionSO>();
            def.EffectType = type;
            def.DisplayName = name;
            def.IsDebuff = isDebuff;
            def.StackLimit = limit;
            def.DefaultDuration = dur;
            def.TickInterval = 1f;
            def.TickBaseDamagePerStack = dotPerStack;
            def.TickDamageType = dotType;
            return def;
        }

        /// <summary>
        /// Generates a clean 32x32 grayscale shaded pixel-art character AND its matching 8-channel
        /// Color Mask (_cm) texture so the Color Mask shader works visibly out of the box!
        /// </summary>
        public static void CreateProceduralColorMaskTestTextures(out Texture2D diffuse, out Texture2D mask)
        {
            const int size = 32;
            Texture2D diffTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Texture2D mskTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            diffTex.filterMode = FilterMode.Point;
            mskTex.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    diffTex.SetPixel(x, y, clear);
                    mskTex.SetPixel(x, y, clear);
                }
            }

            // Helper delegate to paint a shaded grayscale pixel + pure RGB cube corner in mask
            Action<int, int, float, Color> plot = delegate(int px, int py, float shade, Color maskKey)
            {
                if (px < 0 || px >= size || py < 0 || py >= size) return;
                diffTex.SetPixel(px, py, new Color(shade, shade, shade, 1f));
                mskTex.SetPixel(px, py, maskKey);
            };

            // Boots / Pants -> Blue (0,0,1)
            for (int y = 2; y <= 9; y++)
            {
                for (int x = 11; x <= 14; x++) plot(x, y, x == 11 ? 0.6f : 0.85f, Color.blue);
                for (int x = 17; x <= 20; x++) plot(x, y, x == 20 ? 0.6f : 0.85f, Color.blue);
            }

            // Coat / Tunic -> Green (0,1,0)
            for (int y = 10; y <= 18; y++)
            {
                for (int x = 10; x <= 21; x++)
                {
                    float shade = (x == 10 || x == 21) ? 0.55f : (x < 16 ? 0.92f : 0.78f);
                    plot(x, y, shade, Color.green);
                }
            }

            // Belt / Gold Trim -> Yellow (1,1,0)
            for (int x = 10; x <= 21; x++) plot(x, 10, 0.95f, Color.yellow);
            plot(15, 10, 1.0f, Color.yellow);
            plot(16, 10, 1.0f, Color.yellow);

            // Scarf -> Red (1,0,0)
            for (int x = 11; x <= 20; x++) plot(x, 18, 0.9f, Color.red);
            for (int x = 12; x <= 19; x++) plot(x, 17, 0.8f, Color.red);
            for (int y = 13; y <= 16; y++) plot(19, y, 0.85f, Color.red);

            // Head / Skin -> Cyan (0,1,1)
            for (int y = 19; y <= 25; y++)
            {
                for (int x = 12; x <= 19; x++)
                {
                    float shade = (x == 12 || x == 19) ? 0.72f : 0.92f;
                    plot(x, y, shade, Color.cyan);
                }
            }

            // Eyes -> White (1,1,1)
            plot(14, 22, 1.0f, Color.white);
            plot(17, 22, 1.0f, Color.white);

            // Hair -> Black (0,0,0)
            for (int y = 25; y <= 28; y++)
            {
                for (int x = 11; x <= 20; x++) plot(x, y, y == 28 ? 0.7f : 0.9f, Color.black);
            }
            plot(11, 24, 0.8f, Color.black);
            plot(20, 24, 0.8f, Color.black);

            // Sword -> Magenta (1,0,1)
            for (int y = 13; y <= 25; y++)
            {
                plot(24, y, 0.95f, Color.magenta);
                plot(25, y, 0.75f, Color.magenta);
            }
            // Crossguard -> Yellow (1,1,0)
            for (int x = 22; x <= 27; x++) plot(x, 13, 0.9f, Color.yellow);

            diffTex.Apply();
            mskTex.Apply();
            diffuse = diffTex;
            mask = mskTex;
        }

        private void AddLog(string message)
        {
            _eventLog.Add(message);
            if (_eventLog.Count > 50)
            {
                _eventLog.RemoveAt(0);
            }
        }
    }
}
