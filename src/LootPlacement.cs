using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Footlong;
using Footlong.Content;
using Footlong.PCG;
using Footlong.ProcGen;
using HarmonyLib;

namespace SquoinFilter
{
    internal static class LootPlacement
    {
        private static FieldInfo levelField;

        internal static void Install(Harmony harmony)
        {
            var spawn = AccessTools.DeclaredMethod(typeof(LevelLayoutUtils.GenericLootSpawner), "Spawn",
                new[] { typeof(GeneratedLevel), typeof(FacilityLootTableDef), typeof(LootBudget), typeof(int) });
            var stateMachine = spawn?.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType;
            if (spawn?.ReturnType != typeof(UnityEngine.Awaitable) || stateMachine == null)
                throw new MissingMethodException("GenericLootSpawner.Spawn");

            var moveNext = AccessTools.DeclaredMethod(stateMachine, "MoveNext", Type.EmptyTypes);
            levelField = stateMachine.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Single(field => field.FieldType == typeof(GeneratedLevel));
            if (moveNext?.ReturnType != typeof(void))
                throw new MissingMethodException(stateMachine.FullName, "MoveNext");

            harmony.Patch(moveNext, transpiler: new HarmonyMethod(typeof(LootPlacement), nameof(ReadPlacementLoot)));
            harmony.Patch(spawn, prefix: new HarmonyMethod(typeof(LootPlacement), nameof(StartGeneration)));
        }

        private static void StartGeneration(GeneratedLevel __0, int __3) => Plugin.StartGeneration(__0, __3);

        private static IEnumerable<CodeInstruction> ReadPlacementLoot(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var getLoot = AccessTools.PropertyGetter(typeof(LootGenerationContext), nameof(LootGenerationContext.GeneratedLoot));
            var read = AccessTools.DeclaredMethod(typeof(Plugin), nameof(Plugin.GetPlacementLoot));
            var pack = AccessTools.DeclaredMethod(typeof(LootPoint), nameof(LootPoint.TryAddLootItem),
                new[] { typeof(LootItem) });
            var reads = code.Where(i => i.Calls(getLoot)).ToArray();
            if (reads.Length != 2 || reads.Any(i => i.blocks.Count != 0) ||
                !code.Skip(code.IndexOf(reads[1]) + 1).Any(i => i.Calls(pack)))
                throw new InvalidOperationException("Unrecognized facility loot placement routine.");

            // Substitute only the lists used for placement. Rolls, generator
            // budget accounting, and reward consumers keep the native list.
            foreach (var instruction in code)
            {
                if (!instruction.Calls(getLoot))
                {
                    yield return instruction;
                    continue;
                }

                var pushLevelOwner = new CodeInstruction(OpCodes.Ldarg_0);
                pushLevelOwner.labels.AddRange(instruction.labels);
                yield return pushLevelOwner;
                yield return new CodeInstruction(OpCodes.Ldfld, levelField);
                yield return new CodeInstruction(OpCodes.Call, read);
            }
        }
    }
}
