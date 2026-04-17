using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using KKAPI.Chara;
using ChaCustom;
using HarmonyLib;
using KK_Plugins.MaterialEditor;
using KKAPI;
using KKAPI.Maker;
using UnityEngine;

namespace KKS_API_DOC
{
    public static class Hooks
    {

 
        //编译时执行 嵌入代码中
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(MaterialEditorCharaController), nameof(MaterialEditorCharaController.LoadData),
            MethodType.Enumerator)]
        [HarmonyPatch(new[] { typeof(bool), typeof(bool), typeof(bool), typeof(bool) })]
        static IEnumerable<CodeInstruction> MaterialEditorLoadDataTranspiler(IEnumerable<CodeInstruction> instructions
            , ILGenerator generator)
        {
            var code = new List<CodeInstruction>(instructions);
            object accessoriesLdfldOperant = null;

            foreach (CodeInstruction c in code.Where(c => c != null).Where(c => c.operand != null))
            {
                if (c.operand.ToString().Equals("System.Boolean accessories"))
                {
                    accessoriesLdfldOperant = c.operand;
                }

                if (c.operand.ToString().Contains("__this"))
                {
                }
            }
            
            CodeMatcher cm = new CodeMatcher(instructions, generator);
            cm.MatchForward(false,
                new CodeMatch(OpCodes.Call,
                    AccessTools.Method(typeof(MaterialEditorCharaController), "CorrectTongue")));
            cm.Advance(-2);
            //非常核心的hook位置
            cm.InsertAndAdvance(
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call,
                    AccessTools.PropertyGetter(typeof(CharaCustomFunctionController),
                        nameof(CharaCustomFunctionController.ChaControl))),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, accessoriesLdfldOperant),
                new CodeInstruction(OpCodes.Call,
                    AccessTools.Method(typeof(Hooks), nameof(MaterialEditorLoadDataTranspilerContinuer))),
                new CodeInstruction(OpCodes.Nop)
            );

            return cm.Instructions();
        }

        [HarmonyPrefix, HarmonyPatch(typeof(MaterialEditorCharaController), "OnReload")]
        private static void MaterialEditorCharacterLoadHook(GameMode currentGameMode, bool maintainState,
            MaterialEditorCharaController __instance)
        {
            if (MakerAPI.InsideMaker)
            {
                if (GameObject.Find("charaFileControl")?.GetComponentInChildren<CustomFileWindow>()
                        ?.tglChaLoadCoorde.isOn == false) return;
            }

            MiunaKKAPI.Logger.LogWarning("MaterialEditor OnReload");
        }

        //会调用两次 原因未知
        public static void MaterialEditorLoadDataTranspilerContinuer(ChaControl chaControl, bool accessories)
        {
            if (accessories) // do not reload accessories if they won't be updated by ME
            {
                MiunaKKAPI.Logger.LogWarning("MaterialEditor MaterialEditorLoadDataTranspilerContinuer");
                MiunaKKAPI.AccessoryTest.GetCurrentSlotNum();
                MiunaKKAPI.AccessoryTest.ScanAccessories();
            }
        }

        // public static MethodBase TargetMethod()
        // {
        //     // 1. 找到目标类型 (请确保命名空间正确，可能是 CharacterAccessoryController)
        //     Type targetType = AccessTools.TypeByName("CharacterAccessoryController");
        //
        //     if (targetType == null)
        //     {
        //         // 如果 TypeByName 找不到，尝试从所有程序集里搜
        //         targetType = AccessTools.TypeByName("CharacterAccessoryController");
        //     }
        //
        //     // 2. 找到 internal 方法 Backup
        //     return AccessTools.Method(targetType, "Backup");
        // }
        //
        // //没有触发
        // // CharacterAccessoryController
        // [HarmonyPrefix, HarmonyPatch(typeof(MaterialEditorCharaController), "RefreshBodyEdits")]
        // public static void HookRefresh(MaterialEditorCharaController __instance)
        // {
        //     MiunaKKAPI.Logger.LogWarning("MaterialEditor Prefix Refresh");
        // }
    }
}
