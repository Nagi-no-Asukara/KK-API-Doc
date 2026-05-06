using System;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace KKS_API_DOC.Hook;

public static class ScanHookMethod
{
    private static ManualLogSource Logger => MiunaKKAPI.Logger;
    public static void ScanAndReport()
    {
        

        var targetMethod = AccessTools.Method(typeof(Studio.Studio), "GetNewIndex");
        ScanViaReflection(targetMethod);
        return;
        if (targetMethod == null)
        {
            Logger.LogError("找不到 Studio.Studio.GetNewIndex() 方法！");
            return;
        }
        Logger.LogMessage($"=== 开始扫描 GetNewIndex 的 Harmony 补丁 ===");
        Logger.LogMessage($"目标方法: {targetMethod.FullDescription()}");
        
        // // 方法1：通过 Harmony 内部缓存获取补丁信息（需要知道 Harmony 实例）
        // var allHarmonyInstances = GetHarmonyInstances();
        // bool foundAny = false;
        //
        // foreach (var harmony in allHarmonyInstances)
        // {
        //     try
        //     {
        //         var patchInfo = Harmony.GetPatchInfo(targetMethod);
        //         if (patchInfo != null && (patchInfo.Prefixes.Any() || patchInfo.Postfixes.Any() || patchInfo.Transpilers.Any()))
        //         {
        //             foundAny = true;
        //             Logger.LogMessage($"\n--- Harmony 实例: {harmony.Id} ---");
        //             
        //             Logger.LogMessage($"[Prefixes] ({patchInfo.Prefixes.Count})");
        //             foreach (var patch in patchInfo.Prefixes)
        //             {
        //                 Logger.LogMessage($"  - {patch.PatchMethod.FullDescription()} (优先级: {patch.priority})");
        //             }
        //             
        //             Logger.LogMessage($"[Postfixes] ({patchInfo.Postfixes.Count})");
        //             foreach (var patch in patchInfo.Postfixes)
        //             {
        //                 Logger.LogMessage($"  - {patch.PatchMethod.FullDescription()} (优先级: {patch.priority})");
        //             }
        //             
        //             Logger.LogMessage($"[Transpilers] ({patchInfo.Transpilers.Count})");
        //             foreach (var patch in patchInfo.Transpilers)
        //             {
        //                 Logger.LogMessage($"  - {patch.PatchMethod.FullDescription()} (优先级: {patch.priority})");
        //             }
        //         }
        //     }
        //     catch (Exception ex)
        //     {
        //         Logger.LogDebug($"无法从 Harmony {harmony.Id} 获取补丁信息: {ex.Message}");
        //     }
        // }
        
        bool foundAny = false;
        // 方法2：直接通过 Harmony.GetPatchInfo（不需要遍历 Harmony 实例）
        var directPatchInfo = Harmony.GetPatchInfo(targetMethod);
        if (directPatchInfo != null)
        {
            foundAny = true;
            Logger.LogMessage($"\n--- 直接通过 Harmony.GetPatchInfo 获取 ---");
            if (directPatchInfo.Prefixes.Any())
                Logger.LogMessage($"Prefixes: {string.Join(", ", directPatchInfo.Prefixes.Select(p => p.PatchMethod.Name))}");
            if (directPatchInfo.Postfixes.Any())
                Logger.LogMessage($"Postfixes: {string.Join(", ", directPatchInfo.Postfixes.Select(p => p.PatchMethod.Name))}");
            if (directPatchInfo.Transpilers.Any())
                Logger.LogMessage($"Transpilers: {string.Join(", ", directPatchInfo.Transpilers.Select(p => p.PatchMethod.Name))}");
        }
        if (!foundAny)
        {
            Logger.LogMessage("没有发现任何 GetNewIndex 的 Harmony 补丁。");
            Logger.LogMessage("提示：可能该方法没有被 Patch，或者 Patch 发生在 Harmony 内部缓存未更新之前。");
        }
        
        // // 方法3：通过反射检查所有已加载程序集中对 GetNewIndex 的引用（备选）
        // Logger.LogMessage($"\n--- 扫描所有已加载程序集中的 HarmonyPatch 特性 ---");
        // var patchedMethods = FindAllHarmonyPatchesForMethod(targetMethod);
        // if (patchedMethods.Any())
        // {
        //     foreach (var patchClass in patchedMethods)
        //     {
        //         Logger.LogMessage($"发现引用: {patchClass}");
        //     }
        // }
        // else
        // {
        //     Logger.LogMessage("在已加载程序集中未发现直接引用 GetNewIndex 的 HarmonyPatch 特性。");
        // }
    }
    
    private static void ScanViaReflection(MethodInfo targetMethod)
    {
        try
        {
            var harmonyType = typeof(Harmony);
            var instanceField = harmonyType.GetField("instances", BindingFlags.Static | BindingFlags.NonPublic);
            if (instanceField == null)
            {
                Logger.LogMessage("无法获取 Harmony instances 字段");
                return;
            }
        
            var instances = instanceField.GetValue(null) as System.Collections.IDictionary;
            if (instances == null || instances.Count == 0)
            {
                Logger.LogMessage("没有找到任何 Harmony 实例");
                return;
            }
        
            foreach (var key in instances.Keys)
            {
                var harmony = instances[key] as Harmony;
                if (harmony == null) continue;
            
                // 通过反射获取每个 Harmony 实例中的补丁信息
                var patchInfoMethod = harmony.GetType().GetMethod("GetPatchInfo", BindingFlags.Public | BindingFlags.Instance);
                if (patchInfoMethod != null)
                {
                    var info = patchInfoMethod.Invoke(harmony, new object[] { targetMethod });
                    if (info != null)
                    {
                        var postfixes = info.GetType().GetProperty("Postfixes")?.GetValue(info) as System.Collections.IEnumerable;
                        if (postfixes != null)
                        {
                            foreach (var postfix in postfixes)
                            {
                                var patchMethod = postfix.GetType().GetProperty("PatchMethod")?.GetValue(postfix) as MethodInfo;
                                if (patchMethod != null)
                                {
                                    Logger.LogMessage($"Postfix: {patchMethod.DeclaringType?.FullName}.{patchMethod.Name} 来自 Harmony: {harmony.Id}");
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError($"反射扫描失败: {ex.Message}");
        }
    }
}