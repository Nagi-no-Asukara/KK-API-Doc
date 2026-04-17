using HarmonyLib;
using KKAPI;
using KKAPI.Maker;
using UnityEngine;
using MaterialEditorCharaController = KK_Plugins.MaterialEditor.MaterialEditorCharaController;
namespace KKS_API_DOC.KKAPIDemo
{
    public class HookTest
    {
        [HarmonyPrefix, HarmonyPatch(typeof(MaterialEditorCharaController), "OnReload")]
        private static void MaterialEditorCharacterLoadHook(GameMode currentGameMode, bool maintainState
            , MaterialEditorCharaController __instance)//这里必须强制命名为 __instance 否则hook失效
        {
            MiunaKKAPI.Logger.LogWarning("HarmonyPrefix");
            MiunaKKAPI.Logger.LogWarning($"Prefix OnReload : instance : {__instance == null}");
        }

    }
}