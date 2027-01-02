/*
name: Joe Preps For Ultras
description: Solo preparation for the UltrasLW scripts: only the classes, enhancements, weapon and stories they need. Lord of Order is daily locked: 10 quests, one per day, so run this script once a day until you have it.
tags: joe, solo, ultra, ultras, boss, prep, preparation, lonewolf, LR, SC, AP, LoO, VDK
*/
#region includes
//cs_include Scripts/CoreBots.cs
//cs_include Scripts/CoreFarms.cs
//cs_include Scripts/CoreAdvanced.cs
//cs_include Scripts/CoreStory.cs
//cs_include Scripts/Other/FarmJoeKits/CoreFarmerJoe.cs
//cs_include Scripts/Tools/BankAllItems.cs
//cs_include Scripts/Enhancement/UnlockForgeEnhancements.cs
//cs_include Scripts/Dailies/LordOfOrder.cs
//cs_include Scripts/Good/ArchPaladin.cs
//cs_include Scripts/Other/Classes/REP-based/StoneCrusher.cs
//cs_include Scripts/Other/Classes/VerusDoomKnight.cs
//cs_include Scripts/Other/Weapons/BurningBladeOfAbezeth.cs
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
    private static readonly CoreFarmerJoe CFJ = new();
    private static readonly BankAllItems BankAllCore = new();
    private static readonly UnlockForgeEnhancements Forge = new();
    private static readonly LordOfOrder LOO = new();
    private static readonly ArchPaladin AP = new();
    private static readonly StoneCrusher SC = new();
    private static readonly VerusDoomKnightClass VDK = new();
    private static readonly BurningBladeOfAbezeth BBoA = new();
    private static readonly CoreLegion Legion = new();
    private static readonly CoreLR LR = new();
    private static readonly Core13LoC LOC = new();
    private static readonly ExaltiaTower Exaltia = new();
    private static readonly CoreSoW SoW = new();
    private static readonly CoreAstravia Astravia = new();
    private static readonly CoreAOR AOR = new();
    private static readonly CoreHollowbornStory Hollowborn = new();

    public enum BoostGearPolicy
    {
        UpgradeIfBetter,
        KeepEquippedGear,
    }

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
        new Option<BoostGearPolicy>(
            "BoostGearPolicy",
            "Boost Gear Policy",
            "UpgradeIfBetter: equips the owned Weapon/Armor/Cape/Helm with the highest damage boost during the farm.\n"
                + "KeepEquippedGear: keeps your equipped Weapon/Armor/Cape/Helm during the farm.\n"
                + "Solo/Farm gear set in the CoreBots options is always used.",
            BoostGearPolicy.UpgradeIfBetter
        ),
        // Read by UnlockForgeEnhancements from the running script's options.
        new Option<bool>("UseGold", "Use Gold", "Speed the Blacksmithing reputation grind up with Gold?", false),
        CoreBots.Instance.SkipOptions,
    };

    private const int UltraLevel = 90;
    private const int Rank10ClassPoints = 302500;
    private const float UltraDamageBoost = 1.30f;
    private const string UndeadWarrior = "Undead Warrior";
    private const int UndeadWarriorCost = 1200;
    private const string LegionRevenant = "Legion Revenant";
    private const string LordOfOrderClass = "Lord of Order";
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
            // CoreBots puts the gear worn before the bot back on; UltrasLW needs the +30% item worn.
            if (finished)
                EquipUltraDamageItem();
        }
    }

    private void RunStages()
    {
        (string Name, Action Run)[] stages =
        {
            ("Bank and gear", RunBankAndGear),
            ("Blade of Awe", RunBladeOfAwe),
            ("Forge Helm", Forge.ForgeHelmEnhancement),
            ("StoneCrusher and ArchPaladin", RunStoneCrusherAndArchPaladin),
            ("Healer for Chaos Lord Xiang", RunXiangHealer),
            // Before Lord of Order: its day 3 fakes the Lionfang story as done for the rest of the login.
            ("13 Lords of Chaos", Run13LordsOfChaos),
            ("Lord of Order", RunLordOfOrder),
            ("Burning Blade of Abezeth", RunUltraWeapon),
            ("Join the Legion", RunJoinLegion),
            ("Exaltia Tower", Exaltia.StoryLine),
            ("Tyndarius", RunTyndarius),
            ("Astravia", Astravia.CompleteCoreAstravia),
            ("Forge Capes", RunForgeCapes),
            ("Shadows of War", RunShadowsOfWarAndSea),
            ("Hollowborn", Hollowborn.DawnSanctum),
            ("Verus DoomKnight", RunVerusDoomKnight),
            ("Lord of Order (new day)", RunLordOfOrder),
            ("Legion Revenant", RunLegionRevenant),
            ("Lord of Order (last check)", RunLordOfOrder),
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
    private void RunBankAndGear()
    {
        List<string> keep = new();
        // Needed by Iadoa (2519) and Lord of Order day 5.
        if (!QuestDone(2519) || !QuestDone(7165))
            keep.Add("Dragonoid of Hours");
        // The ultras need an equipped house, so the one that will be equipped at the end is not banked.
        if (FindHouse() is InventoryItem house)
            keep.Add(house.Name);

        BankAllCore.BankAll(inventory: true, house: true, bankNonAc: false, blackList: string.Join(",", keep));
        EquipBestBoostGear();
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
        // Scroll of Enrage needs rank 5.
        Farm.SpellCraftingREP(5);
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

    // Each one unlocks the previous ones: Absolution -> Vainglory -> Avarice -> Penitence.
    private void RunForgeCapes()
    {
        ReachLevel(UltraLevel);
        if (QuestDone(8822))
            return;

        Forge.Penitence();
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

    #region Weapon and boost gear
    // UltrasLW stops unless a worn weapon or armor gives +30% damage to everything.
    private void RunUltraWeapon()
    {
        ReachLevel(80);
        if (FindUltraDamageItem() == null)
            BBoA.GetBBoA();
        EquipBestBoostGear();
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

    // Worn item first, then the biggest boost in the bag or bank.
    private static InventoryItem? FindUltraDamageItem() =>
        OwnedItems()
            .Where(IsUltraDamageItem)
            .OrderByDescending(i => i.Equipped)
            .ThenByDescending(DamageBoost)
            .FirstOrDefault();

    private static bool IsUltraDamageItemWorn() => FindUltraDamageItem()?.Equipped == true;

    private static void EquipUltraDamageItem()
    {
        InventoryItem? item = FindUltraDamageItem();
        if (item != null && !item.Equipped)
            EquipGear(item);
    }

    private static void EquipBestBoostGear()
    {
        if (Bot.Config!.Get<BoostGearPolicy>("BoostGearPolicy") == BoostGearPolicy.KeepEquippedGear)
            return;

        Func<InventoryItem, bool>[] slots =
        {
            IsWeapon,
            i => i.Category == ItemCategory.Armor,
            i => i.Category == ItemCategory.Cape,
            i => i.Category == ItemCategory.Helm,
        };
        foreach (Func<InventoryItem, bool> slot in slots)
        {
            List<InventoryItem> items = OwnedItems().Where(slot).ToList();
            float worn = items.Where(i => i.Equipped).Select(DamageBoost).DefaultIfEmpty(0f).Max();
            InventoryItem? best = items
                .Where(i => !i.Upgrade || Core.IsMember)
                .OrderByDescending(DamageBoost)
                .FirstOrDefault();
            if (best != null && !best.Equipped && DamageBoost(best) > Math.Max(worn, 1f))
                EquipGear(best);
        }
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
    #endregion Weapon and boost gear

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
    private void RunFinalGearAndReport()
    {
        EquipUltraDamageItem();

        InventoryItem? house = FindHouse();
        if (house != null && !IsHouseEquipped())
        {
            Core.Equip(house.ID);
            Bot.Wait.ForTrue(IsHouseEquipped, 20);
        }

        LogReport();
    }

    private static InventoryItem? FindHouse() =>
        Bot.House?.Items?
            .Where(i => i != null && i.Category == ItemCategory.House)
            .OrderByDescending(i => i.Equipped)
            .FirstOrDefault();

    private static bool IsHouseEquipped() => FindHouse()?.Equipped == true;

    private void LogReport()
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
        Check(Farm.FactionRank("SpellCrafting") >= 5, "SpellCrafting rank 5 (Scroll of Enrage)");

        foreach ((int questId, string name) in new[]
        {
            (2937, "Awe enhancements"), (8828, "Forge Helm"), (8743, "Absolution"), (8744, "Vainglory"),
            (8745, "Avarice"), (8822, "Penitence"),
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
            Core.Logger("Ultra Prep report: this account is ready for every UltrasLW script.");
            return;
        }

        Core.Logger($"Ultra Prep report: {missing.Count} thing(s) still missing on this account:");
        foreach (string text in missing)
            Core.Logger($"  - {text}");
        if (!HasClass(LordOfOrderClass))
            Core.Logger("Lord of Order comes from daily quests: run this script again tomorrow.");
        if (!IsInLegion() && !OwnsUndeadWarrior())
            Core.Logger(Bot.Config!.Get<bool>("BuyUndeadWarrior")
                ? "The Legion needs Undead Warrior, which was not bought: have 1,200 AC, run this script again and accept the purchase."
                : "The Legion needs Undead Warrior (1,200 AC): enable \"Buy Undead Warrior\" to get it.");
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
            Core.Relogin("reading real story progress");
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
                _realSlots[quest.Slot] = ClientSlot(quest.Slot);
        }
        Bot.Events.QuestTurnedIn += OnQuestTurnedIn;
    }

    private void OnQuestTurnedIn(int questId)
    {
        Quest? quest = Bot.Quests.Tree?.FirstOrDefault(q => q != null && q.ID == questId);
        if (quest != null && _realSlots.TryGetValue(quest.Slot, out int known) && quest.Value > known)
            _realSlots[quest.Slot] = quest.Value;
    }

    private void RestoreRealSlots()
    {
        foreach ((int slot, int value) in _realSlots.ToArray())
            if (ClientSlot(slot) != value)
                Bot.Quests.UpdateQuest(value, slot);
    }

    private bool StoryDone(int questId)
    {
        Quest? quest = Core.EnsureLoad(questId);
        return quest != null && _realSlots.TryGetValue(quest.Slot, out int real)
            ? real >= quest.Value
            : QuestDone(questId);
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
