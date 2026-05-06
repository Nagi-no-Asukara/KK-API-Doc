using System.Linq;
using Sideloader.AutoResolver;

namespace KKS_API_DOC.SideLoader;

public static class UniversalAutoResolverAPI
{
    public static void DumpAllResolveInfo()
    {
        MiunaKKAPI.Logger.LogWarning("=== 所有 Mod 的 ResolveInfo ===");
    
        // 遍历所有已加载的 ResolveInfo
        foreach (var info in UniversalAutoResolver.LoadedResolutionInfo)
        {
            MiunaKKAPI.Logger.LogInfo(
                $"GUID: {info.GUID} | " +
                $"Slot(原始ID): {info.Slot} | " +
                $"LocalSlot(动态ID): {info.LocalSlot} | " +
                $"Property: {info.Property} | " +
                $"Category: {info.CategoryNo} | " +
                $"Name: {info.Name}"
            );
        }
    
        MiunaKKAPI.Logger.LogWarning($"总计: {UniversalAutoResolver.LoadedResolutionInfo.Count()} 条记录");
    }

    public static void DumpAllStudioResolveInfo()
    {
        MiunaKKAPI.Logger.LogWarning("=== 所有工作室物品的 ResolveInfo ===");
    
        foreach (var info in UniversalAutoResolver.LoadedStudioResolutionInfos)
        {
            MiunaKKAPI.Logger.LogInfo(
                $"GUID: {info.GUID} | " +
                $"Slot(原始ID): {info.Slot} | " +
                $"LocalSlot(动态ID): {info.LocalSlot} | " +
                $"ResolveItem: {info.ResolveItem} | " +
                $"Group: {info.Group} | Category: {info.Category} | " +
                $"Name: {info.Name}"
            );
        }
    
        MiunaKKAPI.Logger.LogWarning($"总计: {UniversalAutoResolver.LoadedStudioResolutionInfos.Count} 条记录");
    }
}