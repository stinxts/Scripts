/*
name: Joe Preps For Ultras
description: Solo preparation for the UltrasLW scripts: first the bare minimum (level 100, 30% weapon, Awe, every forge helm and cape, classes, stories), then the recommended gear (40% weapon, Valiance, Ravenous). Lord of Order, Valiance and Ravenous are daily locked: run this script once a day until the report says everything is done.
tags: joe, solo, ultra, ultras, boss, prep, preparation, lonewolf, LR, SC, AP, LoO, VDK, valiance, ravenous, archfiend, level
*/
#region includes
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/CoreDailies.cs
//cs_include Scripts/Other/FarmJoeKits/CoreFarmerJoe.cs
//cs_include Scripts/Tools/BankAllItems.cs
//cs_include Scripts/Enhancement/UnlockForgeEnhancements.cs
//cs_include Scripts/Dailies/LordOfOrder.cs
//cs_include Scripts/Good/ArchPaladin.cs
//cs_include Scripts/Other/Classes/REP-based/StoneCrusher.cs
//cs_include Scripts/Other/Classes/VerusDoomKnight.cs
//cs_include Scripts/Other/Weapons/BurningBladeOfAbezeth.cs
//cs_include Scripts/Other/Classes/DragonOfTime.cs
//cs_include Scripts/Other/Armor/FireChampionsArmor.cs
//cs_include Scripts/Good/BLoD/CoreBLOD.cs
//cs_include Scripts/Hollowborn/MergeShops/ShadowrealmMerge.cs
//cs_include Scripts/Nation/VHL/CoreVHL.cs
//cs_include Scripts/Nation/Various/PrimeFiendShard.cs
//cs_include Scripts/Seasonal/StaffBirthdays/Nulgath/TempleDelveMerge.cs
//cs_include Scripts/Legion/CoreLegion.cs
//cs_include Scripts/Legion/Revenant/CoreLR.cs
//cs_include Scripts/Story/LordsofChaos/Core13LoC.cs
//cs_include Scripts/Story/ExaltiaTower.cs
//cs_include Scripts/Story/ShadowsOfWar/CoreSoW.cs
//cs_include Scripts/Story/ElegyofMadness(Darkon)/CoreAstravia.cs
//cs_include Scripts/Story/AgeOfRuin/CoreAOR.cs
//cs_include Scripts/Story/Hollowborn/CoreHollowbornStory.cs
#endregion includes
using System;
using System.Collections.Generic;
using System.Linq;
using Skua.Core.Interfaces;
using Skua.Core.Models.Items;
using Skua.Core.Models.Quests;
using Skua.Core.Options;

public class JoePrepsForUltras
{
    #region Dependencies & Options
    private static IScriptInterface Bot => IScriptInterface.Instance;
    private static CoreBots Core => CoreBots.Instance;

    private static readonly CoreAdvanced Adv = new();
    private static readonly CoreFarms Farm = new();
    private static readonly CoreStory Story = new();
    private static readonly CoreDailies Daily = new();
    private static readonly CoreFarmerJoe CFJ = new();
    private static readonly BankAllItems BankAllCore = new();
    private static readonly UnlockForgeEnhancements Forge = new();
    private static readonly LordOfOrder LOO = new();
    private static readonly ArchPaladin AP = new();
    private static readonly StoneCrusher SC = new();
    private static readonly VerusDoomKnightClass VDK = new();
    private static readonly BurningBladeOfAbezeth BBoA = new();
    private static readonly DragonOfTime DOT = new();
    private static readonly FireChampionsArmor FCA = new();
    private static readonly CoreBLOD BLOD = new();
    private static readonly ShadowrealmMerge SRM = new();
    private static readonly CoreVHL VHL = new();
    private static readonly PrimeFiendShard PFS = new();
    private static readonly TempleDelveMerge TDM = new();
    private static readonly CoreLegion Legion = new();
    private static readonly CoreLR LR = new();
    private static readonly Core13LoC LOC = new();
    private static readonly ExaltiaTower Exaltia = new();
    private static readonly CoreSoW SoW = new();
    private static readonly CoreAstravia Astravia = new();
    private static readonly CoreAOR AOR = new();
    private static readonly CoreHollowbornStory Hollowborn = new();

    public string OptionsStorage = "JoePrepsForUltras";
    public bool DontPreconfigure = true;
    public List<IOption> Options = new()
    {
        new Option<bool>(
            "BuyUndeadWarrior",
            "Buy Undead Warrior (1,200 AC)",
            "Joining the Legion needs the Undead Warrior armor, which costs 1,200 AC. Skua still asks you to confirm the purchase.\n"
                + "Disabled: an account that does not own it skips the Legion and Legion Revenant.",
            false
        ),
        // Read by UnlockForgeEnhancements from the running script's options.
        new Option<bool>(
            "UseGold",
            "Blacksmithing: use Gold",
            "Speed the Blacksmithing reputation grind up with Gold (500k vouchers)?\n"
                + "Disabled: farms the reputation quests instead.",
            false
        ),
        new Option<bool>(
            "AlchemyUseGold",
            "Alchemy: use Gold",
            "Speed the Alchemy reputation grind up by buying the reagents with Gold?\n"
                + "Disabled: farms the reagents in /lair instead. The Dragon Runestones are bought with Gold either way.",
            false
        ),
        // Read by UnlockForgeEnhancements after Vim, Examen, Anima and Pneuma.
        new Option<bool>(
            "SellQuestClass",
            "Sell quest classes",
            "Sell Rogue, Healer, Warrior and Mage after the forge helm quests that need them?",
            false
        ),
        // Read by CoreVHL.
        new Option<bool>(
            "SparrowMethod",
            "Use Sparrow's Blood Method",
            "Void Highlord: get an additional Elders' Blood per day with \"Assisting Crag and Bamboozle\".\n"
                + "Legend only, and needs Crag and Bamboozle. Not done if you don't meet the conditions.",
            true
        ),
        CoreBots.Instance.SkipOptions,
    };

    private const int UltraLevel = 100;
    private const int ForgeQuestLevel = 90;
    private const int SpellCraftingRank = 9;
    private const int AlchemyRank = 10;
    // Some scripts buy cheap items without farming the gold first: kept in hand before those stages.
    private const int MinimumGold = 1_000_000;
    private const int Rank10ClassPoints = 302500;
    private const float UltraDamageBoost = 1.30f;
    private const float RecommendedDamageBoost = 1.40f;
    private const string UndeadWarrior = "Undead Warrior";
    private const int UndeadWarriorCost = 1200;
    private const string LegionRevenant = "Legion Revenant";
    private const string LordOfOrderClass = "Lord of Order";
    private const string VoidHighlord = "Void Highlord";
    private const string Roentgenium = "Roentgenium of Nulgath";
    private const string ScrollFragment = "Dage's Scroll Fragment";
    private const string VoidNationCaster = "Void Nation Caster";
    private static readonly string[] ArchFiendArmors = { "Infernal ArchFiend", "Celestial ArchFiend" };
    #endregion Dependencies & Options

    #region Entry point
    public void ScriptMain(IScriptInterface bot)
    {
        Core.SetOptions();
        bool finished = false;
        try
        {
            StartRealSlotTracking();
            RunStages();
            finished = !Bot.ShouldExit;
        }
        finally
        {
            Bot.Events.QuestTurnedIn -= OnQuestTurnedIn;
            Core.SetOptions(false);
            // CoreBots puts the gear worn before the bot back on; UltrasLW needs the damage gear worn.
            if (finished)
                EquipUltraGear();
        }
    }

    private void RunStages()
    {
        Core.Logger("Ultra Prep has two parts. BARE MINIMUM: level 100, +30% weapon, Awe enhancements, every forge helm "
            + $"and cape, SpellCrafting rank {SpellCraftingRank}, Alchemy rank {AlchemyRank}, classes and stories.");
        Core.Logger("RECOMMENDED, farmed after it: +40% weapon, Hero's Valiance and Ravenous "
            + "(bonus: Infernal/Celestial ArchFiend).");

        (string Name, Action Run)[] stages =
        {
            ("Bank", RunBank),
            ("Blade of Awe", RunBladeOfAwe),
            ("Forge Helm", Forge.ForgeHelmEnhancement),
            ("StoneCrusher and ArchPaladin", RunStoneCrusherAndArchPaladin),
            ("Healer for Chaos Lord Xiang", RunXiangHealer),
            // Before Lord of Order: its day 3 fakes the Lionfang story as done for the rest of the login.
            ("13 Lords of Chaos", Run13LordsOfChaos),
            ("Lord of Order", RunLordOfOrder),
            // Valiance and Ravenous wait for weeks of dailies: collected from the first day on.
            ("Dailies for Valiance and Ravenous", RunRecommendedDailies),
            ("Burning Blade of Abezeth", RunUltraWeapon),
            ("Join the Legion", RunJoinLegion),
            ("Exaltia Tower", Exaltia.StoryLine),
            ("Tyndarius", RunTyndarius),
            ("Astravia", Astravia.CompleteCoreAstravia),
            ("Forge Helms", RunForgeHelms),
            ("Forge Capes", RunForgeCapes),
            ("Shadows of War", RunShadowsOfWarAndSea),
            ("Hollowborn", Hollowborn.DawnSanctum),
            ("Verus DoomKnight", RunVerusDoomKnight),
            ("Lord of Order (new day)", RunLordOfOrder),
            ("Legion Revenant", RunLegionRevenant),
            ("SpellCrafting and Alchemy", RunReputations),
            ($"Level {UltraLevel}", () => ReachLevel(UltraLevel)),
            ("Lord of Order (last check)", RunLordOfOrder),
            ("Bare minimum report", RunBareMinimumReport),
            ("Recommended: +40% weapon", RunRecommendedWeapon),
            ("Recommended: dailies (new day)", RunRecommendedDailies),
            ("Recommended: Hero's Valiance", RunValiance),
            ("Recommended: Ravenous", RunRavenous),
            ("Bonus: Infernal/Celestial ArchFiend", RunArchFiendArmor),
            ("Final gear and report", RunFinalGearAndReport),
        };

        foreach ((string name, Action run) in stages)
        {
            if (Bot.ShouldExit)
                return;

            Core.Logger($"Ultra Prep: {name}.");
            try
            {
                RestoreRealSlots();
                RefreshClasses();
                run();
            }
            // One failed stage must not cost the others: the report lists what is still missing.
            catch (Exception ex) when (!Bot.ShouldExit)
            {
                Core.Logger($"Ultra Prep: {name} failed ({ex.GetType().Name}: {ex.Message}). Going on with the next stage.");
                Bot.Log(ex.ToString());
            }
        }
    }
    #endregion Entry point

    #region Gear, classes and enhancements
    private void RunBank()
    {
        List<string> keep = new();
        // Needed by Iadoa (2519) and Lord of Order day 5.
        if (!QuestDone(2519) || !QuestDone(7165))
            keep.Add("Dragonoid of Hours");
        // The ultras need an equipped house, so the one that will be equipped at the end is not banked.
        if (FindHouse() is InventoryItem house)
            keep.Add(house.Name);

        BankAllCore.BankAll(inventory: true, house: true, bankNonAc: false, blackList: string.Join(",", keep));
    }

    // Solo/Farm/Dodge class from CoreBots options, or the best one owned (FarmerJoe's lists), at Rank 10.
    private static void RefreshClasses()
    {
        if (Bot.Player.Level >= 30)
            CFJ.SetClass();
    }

    private void ReachLevel(int level)
    {
        if (Bot.Player.Level >= level)
            return;

        Farm.Experience(level);
        EnhanceCurrentClass();
    }

    private static void EnhanceCurrentClass() => Adv.SmartEnhance(Bot.Player.CurrentClass?.Name);

    private void RunBladeOfAwe()
    {
        // Brand new accounts first get FarmerJoe's beginner classes, otherwise they cannot fight the next bosses.
        if (Bot.Player.Level < 30)
        {
            CFJ.Level1to30();
            ReachLevel(30);
            RefreshClasses();
        }
        Farm.UnlockBoA();
    }

    private void RunStoneCrusherAndArchPaladin()
    {
        ReachLevel(70);
        SC.GetSC(true);
        AP.GetAP(true);
    }

    private void RunReputations()
    {
        if (Farm.FactionRank("SpellCrafting") < SpellCraftingRank)
        {
            Farm.Gold(MinimumGold);
            Farm.SpellCraftingREP(SpellCraftingRank);
        }
        if (Farm.FactionRank("Alchemy") < AlchemyRank)
            Farm.Gold(MinimumGold);
        Farm.AlchemyREP(AlchemyRank, Bot.Config!.Get<bool>("AlchemyUseGold"));
    }

    // Xiang (13 Lords of Chaos and Lord of Order day 9) is only killed by a Healer or Dragon of Time.
    private void RunXiangHealer()
    {
        if (QuestDone(3189) && (QuestDone(7164) || HasClass(LordOfOrderClass)))
            return;

        ReachLevel(75);
        string[] healers = { "Dragon of Time", "Healer (Rare)", "Healer" };
        if (!healers.Any(HasClass))
            Adv.BuyItem("classhalla", 176, "Healer");

        string? healer = healers.FirstOrDefault(HasRank10Class) ?? healers.FirstOrDefault(HasClass);
        if (healer != null && !HasRank10Class(healer))
            Adv.RankUpClass(healer);
    }

    private void Run13LordsOfChaos()
    {
        if (!StoryDone(3881))
            LOC.Complete13LOC();
    }

    // Daily locked: 10 quests (7156-7165), one per day.
    private void RunLordOfOrder()
    {
        if (HasClass(LordOfOrderClass))
        {
            RankUp(LordOfOrderClass);
            return;
        }

        Core.Logger("DISCLAIMER: Lord of Order is daily locked (10 quests, one per day). "
            + "Each run does at most one of them per day: run this script once a day until you have it.");
        // Day 1 buys the receipt for 1,000,000 gold.
        if (!QuestDone(7156) && !Core.CheckInventory("Dreadrock Donation Receipt", toInv: false))
            Farm.Gold(1_000_000);
        LOO.GetLoO(true);
    }

    // Each one unlocks the previous ones: Forge -> Vim -> Examen -> Anima -> Pneuma.
    private void RunForgeHelms()
    {
        ReachLevel(ForgeQuestLevel);
        if (QuestDone(8827))
            return;

        Farm.Gold(MinimumGold);
        Forge.Pneuma();
        EnhanceCurrentClass();
    }

    // Lament unlocks the previous ones: Absolution -> Vainglory -> Avarice -> Penitence. Forge (Cape) is on its own.
    private void RunForgeCapes()
    {
        ReachLevel(ForgeQuestLevel);
        if (QuestDone(8758) && QuestDone(8823))
            return;

        Forge.ForgeCapeEnhancement();
        Forge.Lament();
        // Applies the capes that were just unlocked.
        EnhanceCurrentClass();
    }

    private void RunVerusDoomKnight()
    {
        if (!HasClass("Verus DoomKnight"))
            VDK.GetClass(false);
        RankUp("Verus DoomKnight");
    }

    private static void RankUp(string className)
    {
        if (HasClass(className) && !HasRank10Class(className))
            Adv.RankUpClass(className);
    }
    #endregion Gear, classes and enhancements

    #region Weapon
    // UltrasLW stops unless a worn weapon or armor gives +30% damage to everything.
    private void RunUltraWeapon()
    {
        ReachLevel(80);
        if (FindUltraDamageItem() == null)
            BBoA.GetBBoA();
    }

    private static IEnumerable<InventoryItem> OwnedItems() =>
        (Bot.Inventory?.Items ?? Enumerable.Empty<InventoryItem>())
            .Concat(Bot.Bank?.Items ?? Enumerable.Empty<InventoryItem>())
            .Where(i => i != null);

    private static bool IsWeapon(InventoryItem item) => !Core.NoneEnhancableFilter(item);

    private static float DamageBoost(InventoryItem item) => Core.GetBoostFloat(item, "dmgAll");

    private static bool IsUltraDamageItem(InventoryItem item) =>
        (!item.Upgrade || Core.IsMember)
        && (item.Category == ItemCategory.Armor || IsWeapon(item))
        && DamageBoost(item) >= UltraDamageBoost;

    // Biggest boost in the bag or bank, and the worn one on a tie.
    private static InventoryItem? FindUltraDamageItem() =>
        OwnedItems()
            .Where(IsUltraDamageItem)
            .OrderByDescending(DamageBoost)
            .ThenByDescending(i => i.Equipped)
            .FirstOrDefault();

    private static bool IsUltraDamageItemWorn() => OwnedItems().Any(i => i.Equipped && IsUltraDamageItem(i));

    private static InventoryItem? FindRecommendedWeapon() =>
        OwnedItems().FirstOrDefault(i =>
            IsWeapon(i) && (!i.Upgrade || Core.IsMember) && DamageBoost(i) >= RecommendedDamageBoost);

    private static InventoryItem? FindArchFiendArmor() =>
        OwnedItems().FirstOrDefault(i => ArchFiendArmors.Contains(i.Name?.Trim(), StringComparer.OrdinalIgnoreCase));

    private static void EquipUltraGear()
    {
        InventoryItem? item = FindUltraDamageItem();
        if (item != null && !item.Equipped)
            EquipGear(item);

        // The racial armor stacks with the weapon, but must not replace an armor that is the only damage item.
        InventoryItem? armor = FindArchFiendArmor();
        if (armor != null && !armor.Equipped && item != null && IsWeapon(item))
            EquipGear(armor);
    }

    private static void EquipGear(InventoryItem item)
    {
        Core.Unbank(item.ID);
        InventoryItem? owned = Bot.Inventory.Items.FirstOrDefault(i => i != null && i.ID == item.ID);
        if (owned == null)
            return;

        // AQW refuses gear that was never enhanced.
        if (owned.Category != ItemCategory.Armor && owned.EnhancementLevel <= 0)
            Adv.EnhanceItem(
                owned.Name,
                EnhancementType.Lucky,
                CapeSpecial.None,
                HelmSpecial.None,
                WeaponSpecial.None,
                logging: false,
                bypassDisableAutoEnhance: true
            );
        Core.Equip(item.ID);
        Bot.Wait.ForTrue(() => Bot.Inventory.IsEquipped(item.ID), 20);
    }
    #endregion Weapon

    #region Recommended: +40% weapon, Valiance and Ravenous
    private void RunRecommendedWeapon()
    {
        if (FindRecommendedWeapon() == null)
            SRM.BuyAllMerge("Hollowborn Reaper's Scythe");
        EquipUltraGear();
        EnhanceCurrentClass();
    }

    // One of each per day. CheckDaily skips the ones already done today.
    private void RunRecommendedDailies()
    {
        ReachLevel(75);

        // 15 Roentgenium and 2 Elders' Blood for Void Highlord, then 10 Roentgenium for quest 9559.
        if (!QuestDone(9559) && !(HasClass(VoidHighlord) && Owned(Roentgenium) + Owned("Elders' Blood") >= 10))
            Daily.EldersBlood();

        if (!NeedsDrakathArmorQuest())
            return;

        if (Owned(ScrollFragment) < 13)
            Daily.DagesScrollFragment();

        if (MissingBlodMetals().Length > 0)
        {
            BLOD.UnlockMineCrafting();
            Daily.MineCrafting(MissingBlodMetals(), 1);
        }
    }

    // Drakath the Eternal (Valiance) is made from Drakath Armor, and 60796 is the token that buys it.
    private static bool NeedsDrakathArmorQuest() =>
        !QuestDone(8741)
        && Owned("Drakath the Eternal") == 0
        && Owned("Drakath Armor") == 0
        && !OwnedItems().Any(i => i.ID == 60796);

    // Daily metals CoreBLOD still needs (Fewest Hours: Mace, Bow and Blade). It stops the whole bot when one is missing.
    private static string[] MissingBlodMetals()
    {
        // 40187 and quest 7673: the Blinding Light was already made once.
        if (Owned("Blinding Light of Destiny") > 0 || OwnedItems().Any(i => i.ID == 40187) || QuestDone(7673))
            return Array.Empty<string>();

        return new[]
        {
            (Metal: "Barium", Upgraded: "Blessed Barium", Weapon: "Blade"),
            (Metal: "Copper", Upgraded: "Celestial Copper", Weapon: "Mace"),
            (Metal: "Silver", Upgraded: "Sanctified Silver", Weapon: "Bow"),
        }
            .Where(m => !new[]
            {
                m.Metal, m.Upgraded, $"{m.Upgraded} of Destiny",
                $"{m.Weapon} of Destiny", $"Bright {m.Weapon} of Destiny", $"Blinding {m.Weapon} of Destiny",
            }.Any(item => Owned(item) > 0))
            .Select(m => m.Metal)
            .ToArray();
    }

    private void RunValiance()
    {
        if (QuestDone(8741))
            return;

        ReachLevel(UltraLevel);
        // The parts without dailies first, so that they are ready when the dailies are.
        FCA.GetFireChampsArmor();
        DOT.GetDoT(doExtra: false);

        string[] metals = NeedsDrakathArmorQuest() ? MissingBlodMetals() : Array.Empty<string>();
        if (metals.Length > 0)
        {
            Core.Logger($"Hero's Valiance waits for the Mine Crafting daily ({string.Join(", ", metals)}): run this script again tomorrow.");
            return;
        }

        Forge.HerosValiance();
        if (QuestDone(8741))
            EnhanceCurrentClass();
    }

    private void RunRavenous()
    {
        if (QuestDone(9560))
            return;

        ReachLevel(UltraLevel);
        if (!QuestDone(9559) && !RunFiendShardQuests())
            return;

        // Required by quest 9560.
        Farm.BlacksmithingREP(10, Bot.Config!.Get<bool>("UseGold"));
        // Forge.Ravenous loads the shop from the current map.
        Core.Join("fiendshard");
        Forge.Ravenous();
        if (QuestDone(9560))
            EnhanceCurrentClass();
    }

    private bool RunFiendShardQuests()
    {
        // Quest 9555 takes this item from a seasonal map, and PrimeFiendShard waits for it forever. Bought as soon as
        // the map is open, because Void Highlord can take longer than the season.
        bool needsCaster = !QuestDone(9555) && Owned(VoidNationCaster) == 0;
        if (needsCaster && Core.isSeasonalMapActive("templedelve"))
        {
            TDM.BuyAllMerge(VoidNationCaster);
            needsCaster = Owned(VoidNationCaster) == 0;
        }

        VHL.GetVHL();
        if (!HasClass(VoidHighlord))
        {
            Core.Logger($"Ravenous waits for Void Highlord (Elders' Blood daily, {Owned(Roentgenium)} of 15 Roentgenium): "
                + "run this script again tomorrow.");
            return false;
        }
        if (needsCaster)
        {
            Core.Logger($"Ravenous waits for {VoidNationCaster}, sold in the seasonal map /templedelve (Nulgath's birthday).");
            return false;
        }

        PFS.Storyline();
        if (QuestDone(9559))
            return true;

        Core.Logger($"Ravenous waits for the last Fiend Shard quest ({Owned(Roentgenium)} of 10 Roentgenium): "
            + "run this script again tomorrow.");
        return false;
    }

    // Same shop as Ravenous, opened by the Fiend Shard quests. Only a bonus: one of the two is enough.
    private void RunArchFiendArmor()
    {
        if (!QuestDone(9559))
        {
            Core.Logger("The ArchFiend armors are sold after the Fiend Shard quests: skipped for now.");
            return;
        }

        foreach (string armor in ArchFiendArmors)
        {
            if (Bot.ShouldExit || FindArchFiendArmor() != null)
                return;
            Adv.BuyItem("fiendshard", 2411, armor);
        }
    }
    #endregion Recommended: +40% weapon, Valiance and Ravenous

    #region Legion
    private static bool OwnsUndeadWarrior() => Core.CheckInventory(UndeadWarrior, toInv: false);

    private static bool IsInLegion() => QuestDone(793);

    // CoreLegion.JoinLegion farms the trophies before it finds out that Undead Warrior cannot be bought, and then
    // stops the bot. Here the armor comes first, and an account without it just skips the Legion.
    private void RunJoinLegion()
    {
        if (IsInLegion())
            return;

        if (!OwnsUndeadWarrior() && Bot.Config!.Get<bool>("BuyUndeadWarrior"))
        {
            // Checked first: Skua asks to confirm the purchase even when the account cannot pay for it.
            int acs = Bot.Flash.GetGameObject<int>("world.myAvatar.objData.intCoins");
            if (acs >= UndeadWarriorCost)
                Core.BuyItem("underworld", 215, UndeadWarrior);
            else
                Core.Logger($"Not enough AC for Undead Warrior: this account has {acs} of {UndeadWarriorCost}.");
        }
        if (!OwnsUndeadWarrior())
        {
            Core.Logger("No Undead Warrior: this account skips the Legion and Legion Revenant.");
            return;
        }

        Core.Unbank(UndeadWarrior);
        if (!QuestDone(792))
            Farm.BludrutBrawlBoss("Combat Trophy", 200);

        Chain(
            StoryHunt(789, "greenguardwest", S, null, ("Black Knight", "Black Knight's Eternal Contract", 1)),
            new PrepStep(790, () =>
            {
                Core.EnsureAccept(790);
                Core.HuntMonster("dwarfhold", "Chaos Drow", "Chaos Drow slain");
                Core.HuntMonster("swordhavenundead", "Skeletal Soldier", "Skeletal Soldier slain");
                Core.HuntMonster("pirates", "Fishman Soldier", "Fishman Soldier slain");
                Core.HuntMonster("willowcreek", "Dwakel Soldier", "Dwakel Soldier slain");
                Core.EnsureComplete(790);
            }, F),
            new PrepStep(791, () =>
            {
                Core.EnsureAccept(791);
                Core.HuntMonster("battleunderb", "Undead Champion", "Ravaged Champion Soul", 80, isTemp: false);
                Core.EnsureComplete(791);
            }, S),
            new PrepStep(792, () =>
            {
                Core.Unbank("Combat Trophy");
                Story.ChainQuest(792);
            }, F),
            StoryKill(793, "prison", "King Alteon's Knight"));
    }

    private void RunLegionRevenant()
    {
        if (!HasClass(LegionRevenant))
        {
            if (!IsInLegion())
            {
                Core.Logger("Not in the Legion: Legion Revenant skipped.");
                return;
            }

            // Stocked first, so that CoreLR never reaches First Class Entertainment, which looks for a party in
            // public rooms.
            int crowns = Math.Max(10 - Owned("Exalted Crown"), QuestDone(6899) ? 0 : 1);
            if (crowns > 0)
                FarmLegionTokens(crowns * 4000);
            LR.GetLR(false);
        }
        RankUp(LegionRevenant);
    }

    // CoreLegion.FarmLegionToken without First Class Entertainment.
    private static void FarmLegionTokens(int quant)
    {
        // Each pet method returns at once when the account lacks the pet or already holds the amount.
        Legion.LTBrightParagon(quant);
        Legion.LTArcaneParagon(quant);
        Legion.LTShogunParagon(quant);
        Legion.LTFestiveParagonDracolichRider(quant);
        Legion.LTParagon(quant);
        Legion.LTMountedParagonPet(quant);
        Legion.LTThanatosParagon(quant);
        Legion.LTAscendedParagon(quant);
        Legion.LTDreadnaughtParagon(quant);
        Legion.LTHolidayParagon(quant);
        Legion.LTHardCoreParagon(quant);
        Legion.LTUW3017(quant);
        Legion.LTInfernalLegionBetrayal(quant);
        Legion.LTDreadrock(quant);
    }
    #endregion Legion

    #region Stories
    private const ClassType F = ClassType.Farm;
    private const ClassType S = ClassType.Solo;
    private const ClassType D = ClassType.Dodge;

    // CoreSoW.Tyndarius without the older Shadows of War parts, which Ultra Tyndarius does not need: its slots
    // (409 and 412) start at 8125. 8204 shares its slot value with 8203: left out.
    private bool RunTyndariusChains() =>
            Chain(
                StoryKill(8125, "fireplanewar", "Shadowflame Soldier"),
                StoryKill(8126, "fireplanewar", "Shadowflame Soldier"),
                StoryKill(8127, "fireplanewar", "Shadefire Onslaught"),
                StoryKill(8128, "fireplanewar", "Shadowflame Soldier"),
                StoryHunt(8129, "fireplanewar", F, new[] { (8523, 5) }, ("Shadowflame Soldier", "Battles Turned", 5)),
                StoryKill(8130, "fireplanewar", "Shadefire Onslaught"),
                StoryKill(8131, "fireplanewar", "ShadowClaw", S),
                StoryKill(8132, "fireplanewar", "Shadefire Elemental"),
                StoryHunt(8133, "fireplanewar", F, new[] { (8524, 5) },
                    ("Living Shadowflame", "Shadowflame Removed", 5)),
                StoryKill(8134, "fireplanewar", "Living Shadowflame"),
                StoryKill(8135, "fireplanewar", "ShadowFlame Phedra", S))
            && Chain(
                StoryKill(8136, "shadowfireplane", "Living Shadowflame"),
                StoryMapItem(8137, "shadowfireplane", 8544, 5),
                StoryKill(8138, "shadowfireplane", "Onslaught Knight"),
                new PrepStep(8139, () =>
                {
                    Story.MapItemQuest(8139, "shadowfireplane", 8542);
                    Core.Sleep(5000);
                }, F),
                new PrepStep(8140, () =>
                {
                    Core.Join("shadowfireplane", "r6", "Left");
                    Core.EnsureAccept(8140);
                    Core.GetMapItem(8543);
                    Core.KillMonster("shadowfireplane", "r6", "Left", "Shadow Wing", "Shadow Flamewing Defeated", 2);
                    Core.KillMonster("shadowfireplane", "r6", "Left", "Shadowfire Summoner", "Shadowfire Summoner Defeated");
                    Core.EnsureComplete(8140);
                }, F),
                StoryHunt(8141, "shadowfireplane", F, null,
                    ("Shadowfire Corporal", "Shadowfire Corporal Defeated", 5),
                    ("Onslaught Knight", "Onslaught Knight Defeated", 5)),
                StoryKill(8142, "shadowfireplane", "Shadowfire Tiger"),
                StoryKill(8143, "shadowfireplane", "Shadowfire Corporal"),
                StoryKill(8144, "shadowfireplane", "Elius", S))
            && Chain(
                StoryKill(8179, "fireinvasion", "Onslaught Knight"),
                StoryHunt(8180, "fireinvasion", F, new[] { (8728, 3) }, ("Shadowfire Tiger", "Tiger Slain", 10)),
                StoryKill(8181, "fireinvasion", "Shadefire Cavalry"),
                StoryKill(8182, "fireinvasion", "Shadowfire Corporal"),
                StoryHunt(8183, "fireinvasion", F, new[] { (8729, 6) },
                    ("Shadefire Elemental", "Shadefire Elemental Slain", 7)),
                StoryKill(8184, "fireinvasion", "Shadefire Major", S),
                StoryCellHunt(8185, "fireinvasion", F,
                    ("r8", "Top", "Shadefire Elemental", "Elemental Slain", 7),
                    ("r7", "Top", "Shadowfire Tiger", "Tiger Slain", 7)),
                StoryKill(8186, "fireinvasion", "Living Shadowflame"),
                StoryKill(8187, "fireinvasion", "Shadefire Colonel", S),
                StoryKill(8188, "fireinvasion", "Living Shadowflame"),
                StoryKill(8189, "fireinvasion", "Onslaught Knight"),
                StoryKill(8190, "fireinvasion", "Shadefire General", S),
                StoryKill(8191, "fireinvasion", "Shadowflame Kyron", S),
                StoryHunt(8192, "fireinvasion", F, null,
                    ("Living Shadowflame", "ShadowFlame Tag", 15), ("Shadefire Cavalry", "Corrupted Badge", 3)))
            && Chain(
                StoryKill(8193, "wartraining", "Simulated Shadefire"),
                StoryMapItem(8194, "wartraining", 8746, 4),
                StoryKill(8195, "wartraining", "Simulated Major", S),
                StoryKill(8196, "wartraining", "Simulated Elius", S),
                StoryKill(8197, "wartraining", "Simulated Fire"),
                StoryKill(8198, "wartraining", "Simulated Elemental"),
                StoryKill(8199, "wartraining", "Simulated Fire"),
                StoryKill(8200, "wartraining", "Fire Champion", S),
                StoryKill(8201, "wartraining", "Warfury Soldier"),
                StoryKill(8202, "wartraining", "Warfury Elite"),
                StoryKill(8203, "wartraining", "Varga", S))
            && Chain(
                StoryKill(8233, "fireavatar", "Shadefire Colonel"),
                StoryKill(8234, "fireavatar", "Shadefire Major"),
                StoryMapItem(8235, "fireavatar", 8859, 4),
                StoryKill(8236, "fireavatar", "Shadefire Cavalry"),
                StoryKill(8237, "fireavatar", "Shadefire Colonel"),
                StoryKill(8238, "fireavatar", "Elius", S),
                StoryKill(8239, "fireavatar", "Living Shadowflame"),
                StoryKill(8240, "fireavatar", "Shadefire Elemental"),
                StoryCellHunt(8241, "fireavatar", F, ("r8", "Left", "Shadow Lava", "Shadow Lava Defeated", 8)),
                StoryCellHunt(8242, "fireavatar", F, ("r7", "Left", "Living Shadowflame", "Power Restored", 10)),
                StoryHunt(8243, "fireavatar", S, null,
                    ("Fire Orb", "Fire Orb Defeated", 2), ("Avatar Tyndarius", "Avatar Tyndarius Defeated", 1)));

    private void RunTyndarius()
    {
        if (!StoryDone(8243))
            RunTyndariusChains();
    }

    private void RunShadowsOfWarAndSea()
    {
        if (!StoryDone(8868) || !StoryDone(9125))
        {
            SoW.ShadowFlame();
            RunManaCradle();
        }

        // Verus DoomKnight farms in /terminatemple and /seavoice, which these stories open.
        if (!HasClass("Verus DoomKnight"))
        {
            AOR.SeaVoice();
            // CoreStory waits forever on a locked quest.
            if (QuestDone(9348))
                Story.MapItemQuest(9351, "terminatemple", new[] { 12050, 12051 });
        }
    }

    // CoreSoW.ManaCradle, opens Ultra Speaker. Joining /manacradle makes the client show the whole story as done, so
    // the official one skips quests: here the real progress is put back before each quest.
    private bool RunManaCradle() =>
            Chain(
                StoryKill(9116, "manacradle", "Elemental Attempt"),
                StoryKill(9117, "manacradle", "Crystalized Mana"),
                StoryMapItemSet(9118, "manacradle", (11268, 3), (11269, 3)),
                StoryHunt(9119, "manacradle", F, null,
                    ("Crystalized Mana", "Crystal Shard", 8), ("Elemental Attempt", "Elemental Drops", 8)),
                StoryKill(9120, "manacradle", "Dark Tainted Mana"),
                StoryKill(9121, "manacradle", "Darkness Elemental"),
                StoryMapItem(9122, "manacradle", 11270, 5),
                StoryHunt(9123, "manacradle", F, StoryItems(11271),
                    ("Darkness Elemental", "Dark Shard", 10), ("Dark Tainted Mana", "Dark Residue", 10)),
                StoryKill(9124, "manacradle", "Malgor", D),
                StoryKill(9125, "manacradle", "The Mainyu", D));
    #endregion Stories

    #region Final gear and report
    private void RunBareMinimumReport()
    {
        EquipGearAndHouse();
        LogBareMinimum();
    }

    private void RunFinalGearAndReport()
    {
        EquipGearAndHouse();
        if (LogBareMinimum() & LogRecommended())
            Core.Logger("Ultra Prep report: this account has everything recommended for every UltrasLW script.");
    }

    private void EquipGearAndHouse()
    {
        EquipUltraGear();

        InventoryItem? house = FindHouse();
        if (house != null && !IsHouseEquipped())
        {
            Core.Unbank(house.ID);
            Core.JumpWait();
            // Core.Equip only looks in the inventory, where houses are not listed.
            Bot.Send.Packet($"%xt%zm%equipItem%{Bot.Map.RoomID}%{house.ID}%");
            Bot.Wait.ForTrue(IsHouseEquipped, 20);
        }
    }

    private static InventoryItem? FindHouse() =>
        (Bot.House?.Items ?? Enumerable.Empty<InventoryItem>())
            .Concat(Bot.Bank?.Items ?? Enumerable.Empty<InventoryItem>())
            .Where(i => i != null && i.Category == ItemCategory.House)
            .OrderByDescending(i => i.Equipped)
            .FirstOrDefault();

    private static bool IsHouseEquipped() => FindHouse()?.Equipped == true;

    private bool LogBareMinimum()
    {
        List<string> missing = new();
        void Check(bool ok, string text)
        {
            if (!ok)
                missing.Add(text);
        }

        Check(Bot.Player.Level >= UltraLevel, $"Level {UltraLevel} (now {Bot.Player.Level})");
        Check(IsUltraDamageItemWorn(), "a worn weapon or armor with +30% damage to all");
        Check(IsHouseEquipped(), FindHouse() == null ? "a house (buy one and equip it)" : "an equipped house");
        foreach (string className in new[] { LegionRevenant, "StoneCrusher", "ArchPaladin", LordOfOrderClass, "Verus DoomKnight" })
            Check(HasRank10Class(className), HasClass(className) ? $"{className} Rank 10" : className);
        foreach ((string faction, int rank) in new[] { ("SpellCrafting", SpellCraftingRank), ("Alchemy", AlchemyRank) })
            Check(Farm.FactionRank(faction) >= rank, $"{faction} rank {rank} (now {Farm.FactionRank(faction)})");

        foreach ((int questId, string name) in new[]
        {
            (2937, "Awe enhancements"), (8828, "Forge Helm"), (8824, "Vim"), (8825, "Examen"), (8826, "Anima"),
            (8827, "Pneuma"), (8758, "Forge Cape"), (8743, "Absolution"), (8744, "Vainglory"), (8745, "Avarice"),
            (8822, "Penitence"), (8823, "Lament"),
        })
            Check(QuestDone(questId), name);

        foreach ((int questId, string name) in new[]
        {
            (8151, "Ultra Ezrajal, Warden and Engineer"), (8243, "Ultra Tyndarius"), (3881, "Champion Drakath"),
            (8395, "Ultra Drago"), (8733, "Ultra Darkon"), (9125, "Ultra Speaker"), (9986, "Ultra Gramiel"),
            (793, "Ultra Dage (join the Legion)"),
        })
            Check(StoryDone(questId), $"story for {name}");

        if (missing.Count == 0)
        {
            Core.Logger("Ultra Prep report: BARE MINIMUM done. This account can run every UltrasLW script.");
            return true;
        }

        Core.Logger($"Ultra Prep report: BARE MINIMUM not done, {missing.Count} thing(s) still missing on this account:");
        foreach (string text in missing)
            Core.Logger($"  - {text}");
        if (!HasClass(LordOfOrderClass))
            Core.Logger("Lord of Order comes from daily quests: run this script again tomorrow.");
        if (!IsInLegion() && !OwnsUndeadWarrior())
            Core.Logger(Bot.Config!.Get<bool>("BuyUndeadWarrior")
                ? "The Legion needs Undead Warrior, which was not bought: have 1,200 AC, run this script again and accept the purchase."
                : "The Legion needs Undead Warrior (1,200 AC): enable \"Buy Undead Warrior\" to get it.");
        return false;
    }

    private static bool LogRecommended()
    {
        List<string> missing = new();
        if (FindRecommendedWeapon() == null)
            missing.Add("a weapon with +40% damage to all");
        if (!QuestDone(8741))
            missing.Add("Hero's Valiance (daily locked)");
        if (!QuestDone(9560))
            missing.Add("Ravenous (daily locked)");

        if (missing.Count == 0)
            Core.Logger("Ultra Prep report: RECOMMENDED done.");
        else
        {
            Core.Logger($"Ultra Prep report: RECOMMENDED not done, {missing.Count} thing(s) still missing on this account:");
            foreach (string text in missing)
                Core.Logger($"  - {text}");
        }
        if (FindArchFiendArmor() == null)
            Core.Logger("Bonus not owned: Infernal/Celestial ArchFiend, sold after the Fiend Shard quests (Ravenous).");
        return missing.Count == 0;
    }
    #endregion Final gear and report

    #region Small checks
    private static bool QuestDone(int questId) => Core.isCompletedBefore(questId, log: false);

    private static InventoryItem? FindClass(string className) =>
        OwnedItems().FirstOrDefault(i =>
            i.Category == ItemCategory.Class
            && string.Equals(i.Name?.Trim(), className, StringComparison.OrdinalIgnoreCase));

    private static bool HasClass(string className) => FindClass(className) != null;

    private static bool HasRank10Class(string className) => FindClass(className)?.Quantity >= Rank10ClassPoints;

    private static int Owned(string item) =>
        OwnedItems()
            .Where(i => string.Equals(i.Name?.Trim(), item, StringComparison.OrdinalIgnoreCase))
            .Sum(i => i.Quantity);
    #endregion Small checks

    #region Real story progress
    // CoreBots.Join raises some story slots in the client to open maps (/manacradle, /ultratyndarius,
    // /championdrakath...). These are the server values of the slots this script decides from.
    // Quest turn-in events arrive on another thread: always lock it.
    private readonly Dictionary<int, int> _realSlots = new();

    // 13 Lords of Chaos (slots 117 and 182), Tyndarius (409 and 412) and Shadows of War (471 and 488).
    private static readonly int[] TrackedQuests = { 2814, 3881, 8135, 8243, 8868, 9125 };

    private static int ClientSlot(int slot) => Bot.Flash.CallGameFunction<int>("world.getQuestValue", slot);

    private void StartRealSlotTracking()
    {
        // A "done" answer may come from a map joined earlier in this login: only a new login tells.
        if (TrackedQuests.Any(QuestDone))
        {
            Core.Logger("Relogging once to read the real story progress.");
            // Core.Relogin does not log out: while still in game it only joins /house and nothing is read again.
            bool autoRelogin = Bot.Options.AutoRelogin;
            Bot.Options.AutoRelogin = false;
            try
            {
                Bot.Servers.Logout();
                Bot.Wait.ForTrue(() => !Bot.Player.LoggedIn, 20);
                Core.Relogin("reading real story progress");
            }
            finally
            {
                Bot.Options.AutoRelogin = autoRelogin;
            }
            if (Bot.ShouldExit)
                return;

            // The relog empties the bank list, and every ownership check reads it.
            if (Bot.Flash.GetGameObject("ui.mcPopup.currentLabel") != "\"Bank\"")
                Bot.Bank.Open();
            Bot.Bank.Load();
            Bot.Bank.Loaded = true;
        }

        foreach (int questId in TrackedQuests)
        {
            Quest? quest = Core.EnsureLoad(questId);
            if (quest != null && quest.Slot > 0)
            {
                int value = ClientSlot(quest.Slot);
                lock (_realSlots)
                    _realSlots[quest.Slot] = value;
            }
        }
        Bot.Events.QuestTurnedIn += OnQuestTurnedIn;
    }

    private void OnQuestTurnedIn(int questId)
    {
        Quest? quest = Bot.Quests.Tree?.FirstOrDefault(q => q != null && q.ID == questId);
        if (quest == null)
            return;

        lock (_realSlots)
            if (_realSlots.TryGetValue(quest.Slot, out int known) && quest.Value > known)
                _realSlots[quest.Slot] = quest.Value;
    }

    private void RestoreRealSlots()
    {
        KeyValuePair<int, int>[] slots;
        lock (_realSlots)
            slots = _realSlots.ToArray();

        foreach ((int slot, int value) in slots)
            if (ClientSlot(slot) != value)
                Bot.Quests.UpdateQuest(value, slot);
    }

    private bool StoryDone(int questId)
    {
        Quest? quest = Core.EnsureLoad(questId);
        if (quest != null)
            lock (_realSlots)
                if (_realSlots.TryGetValue(quest.Slot, out int real))
                    return real >= quest.Value;
        return QuestDone(questId);
    }
    #endregion Real story progress

    #region Story steps
    private sealed record PrepStep(int QuestId, Action Work, ClassType Role);

    // Runs the quests in order and stops at the first one that cannot be completed.
    private bool Chain(params PrepStep[] steps)
    {
        const int maxAttempts = 3;
        Core.EnsureLoad(steps.Select(s => s.QuestId).ToArray());
        foreach (PrepStep step in steps)
        {
            for (int attempt = 1; !StoryDone(step.QuestId); attempt++)
            {
                if (Bot.ShouldExit)
                    return false;
                if (attempt > maxAttempts)
                {
                    Core.Logger($"Quest {step.QuestId} was not completed after {maxAttempts} tries: the rest of this story is skipped.");
                    return false;
                }

                RestoreRealSlots();
                // CoreStory waits forever on a locked quest. The slot can lag right after the previous turn-in.
                if (!Bot.Quests.IsUnlocked(step.QuestId))
                {
                    Bot.Sleep(1500);
                    if (!Bot.Quests.IsUnlocked(step.QuestId))
                        continue;
                }

                Core.EquipClass(step.Role);
                step.Work();
                Bot.Wait.ForTrue(() => StoryDone(step.QuestId), 10);
            }
        }
        return !Bot.ShouldExit;
    }

    private static (int, int)[] StoryItems(params int[] ids) => ids.Select(id => (id, 1)).ToArray();

    private static PrepStep StoryKill(int questId, string map, string monster, ClassType role = ClassType.Farm) =>
        new(questId, () => Story.KillQuest(questId, map, monster), role);

    private static PrepStep StoryMapItem(int questId, string map, int mapItemId, int amount = 1) =>
        new(questId, () => Story.MapItemQuest(questId, map, mapItemId, amount), ClassType.Farm);

    private static PrepStep StoryMapItemSet(int questId, string map, params (int Id, int Quant)[] mapItems) =>
        new(questId, () =>
        {
            Core.EnsureAccept(questId);
            foreach ((int id, int quant) in mapItems)
                Core.GetMapItem(id, quant, map);
            Core.EnsureComplete(questId);
        }, ClassType.Farm);

    private static PrepStep StoryHunt(int questId, string map, ClassType role, (int Id, int Quant)[]? mapItems,
        params (string Monster, string Item, int Quant)[] hunts) =>
        new(questId, () =>
        {
            Core.EnsureAccept(questId);
            foreach ((int id, int quant) in mapItems ?? Array.Empty<(int, int)>())
                Core.GetMapItem(id, quant, map);
            foreach ((string monster, string item, int quant) in hunts)
                Core.HuntMonster(map, monster, item, quant);
            Core.EnsureComplete(questId);
        }, role);

    private static PrepStep StoryCellHunt(int questId, string map, ClassType role,
        params (string Cell, string Pad, string Monster, string Item, int Quant)[] hunts) =>
        new(questId, () =>
        {
            Core.EnsureAccept(questId);
            foreach ((string cell, string pad, string monster, string item, int quant) in hunts)
                Core.KillMonster(map, cell, pad, monster, item, quant);
            Core.EnsureComplete(questId);
        }, role);
    #endregion Story steps
}
