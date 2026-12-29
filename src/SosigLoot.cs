using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Footlong;
using Footlong.Content;
using HarmonyLib;

namespace SquoinFilter
{
    internal static class SosigLoot
    {
        private static FieldInfo teamField;

        internal static void Install(Harmony harmony)
        {
            var sync = AccessTools.DeclaredMethod(typeof(AIManager), nameof(AIManager.SpawnSosig),
                new[] { typeof(SosigProfile), typeof(UnityEngine.Vector3), typeof(UnityEngine.Quaternion),
                        typeof(AIManager.Team), typeof(bool), typeof(int) });
            var async = AccessTools.DeclaredMethod(typeof(AIManager), nameof(AIManager.SpawnSosigAsync),
                new[] { typeof(SosigProfile), typeof(UnityEngine.Vector3), typeof(UnityEngine.Quaternion),
                        typeof(AIManager.Team), typeof(bool), typeof(int), typeof(Action<Sosig>) });
            var stateMachine = async?.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType;
            if (sync?.ReturnType != typeof(Sosig) || stateMachine == null)
                throw new MissingMethodException("AIManager.SpawnSosig / SpawnSosigAsync");

            var moveNext = AccessTools.DeclaredMethod(stateMachine, "MoveNext", Type.EmptyTypes);
            teamField = stateMachine.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Single(field => field.FieldType == typeof(AIManager.Team));
            if (moveNext?.ReturnType != typeof(void))
                throw new MissingMethodException(stateMachine.FullName, "MoveNext");

            harmony.Patch(sync, transpiler: new HarmonyMethod(typeof(SosigLoot), nameof(SyncEquipment)));
            harmony.Patch(moveNext, transpiler: new HarmonyMethod(typeof(SosigLoot), nameof(AsyncEquipment)));
        }

        private static IEnumerable<CodeInstruction> SyncEquipment(IEnumerable<CodeInstruction> code) =>
            RouteEquipment(code, new CodeInstruction(OpCodes.Ldarg_S, (byte)4));

        private static IEnumerable<CodeInstruction> AsyncEquipment(IEnumerable<CodeInstruction> code) =>
            RouteEquipment(code, new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldfld, teamField));

        private static IEnumerable<CodeInstruction> RouteEquipment(IEnumerable<CodeInstruction> instructions,
                                                                    params CodeInstruction[] pushTeam)
        {
            var code = instructions.ToList();
            var getLoot = AccessTools.Method(typeof(ILootAsset), nameof(ILootAsset.GetLoot), new[] { typeof(int) });
            var target = code.Single(instruction => instruction.Calls(getLoot));
            if (target.blocks.Count != 0)
                throw new InvalidOperationException("Unrecognized Sosig equipment routine.");

            var filter = AccessTools.DeclaredMethod(typeof(Plugin), nameof(Plugin.GetSosigEquipment));
            foreach (var instruction in code)
            {
                if (instruction != target)
                {
                    yield return instruction;
                    continue;
                }

                pushTeam[0].labels.AddRange(instruction.labels);
                foreach (var push in pushTeam) yield return push;
                yield return new CodeInstruction(OpCodes.Call, filter);
            }
        }
    }
}
