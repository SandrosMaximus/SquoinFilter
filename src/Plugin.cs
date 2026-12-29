using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using Footlong;
using Footlong.Content;
using Footlong.PCG;
using HarmonyLib;
using Retubed;

namespace SquoinFilter
{
    [BepInPlugin(Guid, "Squoin Filter", BuildInfo.PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Guid = "io.github.sandrosmaximus.squoinfilter";

        private static Plugin instance;
        private readonly ConditionalWeakTable<FacilityRun, CoinFilter> runSettings = new();
        private readonly ConditionalWeakTable<GeneratedLevel, LootPlan> lootPlans = new();
        private readonly ConditionalWeakTable<WristMenu.Menu, WristMenu.Page> wristPages = new();
        private Harmony harmony;
        private Harmony equipmentHarmony;
        private bool equipmentFailed;
        private ConfigEntry<string> denominations;
        private ConfigEntry<bool> compensate;
        private HashSet<int> disabled;
        private bool active;

        private void Awake()
        {
            try
            {
                denominations = Config.Bind("Coins", "DisabledDenominations", "1",
                    "Comma-separated values below 100 to remove. A blank list allows all coins. Applies to new facility runs.");
                compensate = Config.Bind("Coins", "Compensate", false,
                    "Give a removed coin a chance to become the next higher enabled coin, preserving expected value. Applies to new facility runs.");

                try { disabled = CoinRules.ParseDisabled(denominations.Value); }
                catch (FormatException ex)
                {
                    disabled = new HashSet<int>();
                    Logger.LogWarning($"{ex.Message} All denominations are allowed. Use the wrist menu to change them.");
                }

                harmony = new Harmony(Guid);
                LootPlacement.Install(harmony);
                equipmentHarmony = new Harmony(Guid + ".equipment");
                try { SosigLoot.Install(equipmentHarmony); }
                catch (Exception ex)
                {
                    equipmentHarmony.UnpatchSelf();
                    equipmentFailed = true;
                    Logger.LogWarning($"Squoin Filter could not patch enemy equipment loot: {ex}");
                }
                instance = this;
                active = true;
                WristMenu.PortPagesRequested += AddWristPage;
                foreach (var menu in WristMenu.PortMenus)
                    AddWristPage(menu);

                Logger.LogInfo($"Squoin Filter {BuildInfo.Version} ready.");
            }
            catch (Exception ex)
            {
                Stop();
                Logger.LogError($"Squoin Filter disabled during setup: {ex}");
            }
        }

        private void OnDestroy() => Stop();

        private void Stop()
        {
            active = false;
            harmony?.UnpatchSelf();
            equipmentHarmony?.UnpatchSelf();
            if (instance != this) return;
            instance = null;
            WristMenu.PortPagesRequested -= AddWristPage;
            foreach (var menu in WristMenu.PortMenus)
                if (wristPages.TryGetValue(menu, out var page)) page.PortRemove();
        }

        private void AddWristPage(WristMenu.Menu menu)
        {
            if (wristPages.TryGetValue(menu, out _)) return;
            var page = menu.PortAddPage(Guid, "Squoin Filter");
            wristPages.Add(menu, page);

            foreach (int value in CoinRules.WristDenominations)
                menu.PortAddToggle(Guid, $"Allow {value}",
                    () => !disabled.Contains(value), allow => SetAllowed(value, allow));
            menu.PortAddToggle(Guid, "Compensate", () => compensate.Value, value => compensate.Value = value);
            menu.PortAddLabel(Guid, "Applies to the next facility run");
        }

        private void SetAllowed(int value, bool allowed)
        {
            if (allowed)
                disabled.Remove(value);
            else
                disabled.Add(value);
            denominations.Value = string.Join(", ", disabled.OrderBy(denomination => denomination));
        }

        private CoinFilter Snapshot() => new CoinFilter(new HashSet<int>(disabled), compensate.Value);

        private CoinFilter FilterForRun()
        {
            var run = Facility.Run;
            return run == null ? Snapshot() : runSettings.GetValue(run, _ => Snapshot());
        }

        internal static void StartGeneration(GeneratedLevel level, int seed)
        {
            var plugin = instance;
            if (!plugin || !plugin.active || level == null) return;

            try
            {
                var filter = plugin.FilterForRun();
                plugin.lootPlans.Remove(level);
                if (filter.Active)
                    plugin.lootPlans.Add(level, new LootPlan(filter, seed));
            }
            catch (Exception ex) { plugin.StopFiltering(ex); }
        }

        internal static IReadOnlyList<LootItem> GetPlacementLoot(LootGenerationContext context, GeneratedLevel level)
        {
            var original = context.GeneratedLoot;
            var plugin = instance;
            if (!plugin || !plugin.active || level == null || !plugin.lootPlans.TryGetValue(level, out var plan))
                return original;

            try { return plan.ForPlacement(context, original); }
            catch (Exception ex)
            {
                plugin.StopFiltering(ex);
                return original;
            }
        }

        private void StopFiltering(Exception ex)
        {
            active = false;
            Logger.LogError($"Squoin Filter stopped for this session: {ex}");
        }

        internal static List<ItemDef> GetSosigEquipment(ILootAsset asset, int seed, AIManager.Team team)
        {
            var equipment = asset.GetLoot(seed);
            var plugin = instance;
            if (!plugin || !plugin.active || plugin.equipmentFailed ||
                (team != AIManager.Team.Hostile && team != AIManager.Team.Infected))
                return equipment;

            try { return plugin.FilterForRun().ForEquipment(equipment, seed); }
            catch (Exception ex)
            {
                plugin.equipmentFailed = true;
                plugin.Logger.LogError($"Squoin Filter stopped filtering enemy equipment for this session: {ex}");
                return equipment;
            }
        }
    }
}
