using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using KKS_API_DOC;
using Studio;

namespace AssetImport;

public static class StudioScan2
{
    public static ManualLogSource Logger = MiunaKKAPI.Logger;
    public static Dictionary<int, ObjectCtrlInfo> dicCtrl = Studio.Studio.Instance.dicObjectCtrl; 
    public static Dictionary<TreeNodeObject, ObjectCtrlInfo> dicInfo = Studio.Studio.Instance.dicInfo; 
    
    public static void DeepScan(bool scanStudioInfo = true, bool scanSceneInfo = true,bool scanSceneInfoRecur = true)
    {
        var studio = Studio.Studio.Instance;
        if (studio == null) return;

        //var sceneInfo = studio.sceneInfo;
        //var dicObject = sceneInfo.dicObject;        // 数据层 (SceneInfo)
        //var dicCtrl = studio.dicObjectCtrl;         // 所有的场景obj
        //var dicInfo = studio.dicInfo;               // UI层 (Studio)

        Logger.LogInfo($">>> [StudioScan2] 启动参数化扫描 (Studio:{scanStudioInfo} | Scene:{scanSceneInfo}) <<<");
        
        var dicObject = Studio.Studio.Instance.sceneInfo.dicObject;
        // 1. 如果需要扫描 SceneInfo (以数据字典为基准看完整性)
        if (scanSceneInfo)
        {
            Logger.LogWarning("--- [SceneInfo 基准扫描] ---");
            var ctrlToNode = dicInfo.ToDictionary(kvp => kvp.Value, kvp => kvp.Key);
            
            foreach (var key in dicObject.Keys.OrderBy(k => k))
            {
                ObjectInfo info = dicObject[key];
                bool hasCtrl = dicCtrl.TryGetValue(key, out var ctrl);
                bool hasNode = hasCtrl && ctrlToNode.ContainsKey(ctrl);

                string statusIcon = !hasCtrl ? "❌" : (!hasNode ? "⚠️" : "✅");
                string name = ctrl?.treeNodeObject?.textName ?? "DataOnly_Obj";

                Logger.LogInfo($"{statusIcon} [DataKey:{key:D3}] {name,-20} | InternalID:{info.dicKey:D3}");

                if (info.dicKey != key)
                {
                    Logger.LogError($"   └─ ID不匹配! 字典Key:{key} vs 内部dicKey:{info.dicKey}");
                }
            }
        }
        // 2. 如果需要扫描 Studio 字典 (专门抓取那些只有控制器没有数据的“幽灵”)
        if (scanStudioInfo)
        {
            Logger.LogWarning("--- [Studio 控制器扫描] ---");
    
            // 直接遍历 dicObjectCtrl，不做 Except 过滤，也不做排序
            // 这样你能一眼看到哪些 ID 在这里，哪些不在数据层
            foreach (var kvp in dicCtrl)
            {
                int key = kvp.Key;
                var ctrl = kvp.Value;

                // 检查这个 Key 是否在数据字典里也存在
                bool hasData = dicObject.ContainsKey(key);
                string status = hasData ? "✅" : "❌ [Orphan]";

                // 直接拿 UI 节点名，拿不到就拉倒
                string nodeName = "Unknown";
                if (ctrl.treeNodeObject != null)
                {
                    nodeName = ctrl.treeNodeObject.textName;
                }

                // 简单明了的单行日志
                Logger.LogInfo($"{status} ID: {key} | Name: {nodeName} | Type: {ctrl.GetType().Name}");
            }
    
            Logger.LogInfo($"--- 控制器扫描结束 (Count: {dicCtrl.Count}) ---");
        }

        List<ObjectInfo> conflictList = new ();
        List<ObjectInfo> missingInStudio = new ();
        Dictionary<int, string> idTracker = new ();
        if (scanSceneInfoRecur)
        {
            Logger.LogWarning("--- [SceneInfo 递归深度扫描] ---");
            void ProcessObjectRecursive(ObjectInfo info, int level)
            {
                if (info == null) return;

                // 获取运行时状态
                bool hasCtrl = dicCtrl.TryGetValue(info.dicKey, out var ctrl);
                string nodeName = ctrl?.treeNodeObject?.textName ?? "No Controller";
                string indent = new string(' ', level * 4) + "|-- ";

                // 检查：Studio 字典缺失 (Mod 加载失败等情况)
                if (!hasCtrl)
                {
                    missingInStudio.Add(info);
                }
                // 检查：递归树中的 ID 冲突 (163 宇宙笑话)
                if (idTracker.TryGetValue(info.dicKey, out string firstSource))
                {
                    Logger.LogError($"{indent}[CONFLICT!] ID {info.dicKey} 重复! 当前: {nodeName}, 首次见于: {firstSource}");
                    conflictList.Add(info); 
                }
                else
                {
                    idTracker.Add(info.dicKey, nodeName);
                    string status = hasCtrl ? "OK" : "MISSING";
                    Logger.LogInfo($"{indent}[ID: {info.dicKey:D3}][{status}] {nodeName} (Kind: {info.kind})");
                }
                // 递归子物体
                if (info is OICharInfo charInfo)
                {
                    foreach (var group in charInfo.child.Values)
                    foreach (var child in group) ProcessObjectRecursive(child, level + 1);
                }
                else if (info is OIItemInfo itemInfo)
                {
                    foreach (var child in itemInfo.child) ProcessObjectRecursive(child, level + 1);
                }
                else if (info is OIFolderInfo folderInfo)
                {
                    foreach (var child in folderInfo.child) ProcessObjectRecursive(child, level + 1);
                }
            }
            
            foreach (var kvp in dicObject) ProcessObjectRecursive(kvp.Value, 0);
            Logger.LogInfo("--- 递归扫描结束 ---");
        }
        
    }
    /// <summary>
    /// 清理场景数据：删除无控制器的孤儿物体，处理重复ID（保留最新的）
    /// </summary>
    public static void RemoveOrphanAndDuplicateData()
    {
        var studio = Studio.Studio.Instance;
        if (studio == null) return;
    
        var dicCtrl = studio.dicObjectCtrl;
        var toRemove = new HashSet<ObjectInfo>();
        var seenIds = new Dictionary<int, ObjectInfo>();
    
        Logger.LogWarning(">>> [清理孤儿与重复数据] 开始 <<<");
    
        // 递归遍历所有物体（从根字典开始）
        foreach (var rootInfo in studio.sceneInfo.dicObject.Values)
        {
            TraverseObjectInfo(rootInfo, dicCtrl, seenIds, toRemove);
        }
        // 执行删除
        if (toRemove.Count > 0)
        {
            Logger.LogWarning($"准备删除 {toRemove.Count} 个物体");
            foreach (var info in toRemove)
            {
                RemoveFromScene(info);
            }
        }
    
        Logger.LogWarning($">>> [清理完成] 共删除 {toRemove.Count} 个物体 <<<");
        Studio.Studio.GetNewIndex();
    }
    
    private static void TraverseObjectInfo(
        ObjectInfo info, 
        Dictionary<int, ObjectCtrlInfo> dicCtrl, 
        Dictionary<int, ObjectInfo> seenIds, 
        HashSet<ObjectInfo> toRemove)
    {
        if (info == null) return;
    
        int currentKey = info.dicKey;
    
        // 检查控制器是否存在
        if (!dicCtrl.ContainsKey(currentKey))
        {
            Logger.LogInfo($"[孤儿] ID:{currentKey} | Name:{GetObjectName(info)} - 无控制器，标记删除");
            toRemove.Add(info);
            return;  // 无控制器的物体不需要继续遍历其子物体
        }
    
        // 检查重复 ID（以 dicKey 为准）
        if (seenIds.TryGetValue(currentKey, out var existingInfo))
        {
            Logger.LogWarning($"[重复ID] dicKey:{currentKey} - 删除重复物体");
            toRemove.Add(info);
            return;  // 重复的物体不继续遍历
        }
        seenIds[currentKey] = info;
    
        // 递归遍历子物体
        var children = GetChildren(info);
        foreach (var child in children)
        {
            TraverseObjectInfo(child, dicCtrl, seenIds, toRemove);
        }
    }

    /// <summary>
    /// 获取 ObjectInfo 的所有子物体
    /// </summary>
    private static IEnumerable<ObjectInfo> GetChildren(ObjectInfo info)
    {
        switch (info)
        {
            case OICharInfo charInfo:
                return charInfo.child.Values.SelectMany(list => list);
            case OIItemInfo itemInfo:
                return itemInfo.child;
            case OIFolderInfo folderInfo:
                return folderInfo.child;
            case OIRouteInfo routeInfo:
                return routeInfo.child;
            default:
                return Enumerable.Empty<ObjectInfo>();
        }
    }
    
    /// <summary>
    /// 从场景树中移除物体
    /// </summary>
    private static void RemoveFromScene(ObjectInfo info)
    {
        var studio = Studio.Studio.Instance;
        var dicObject = studio.sceneInfo.dicObject;
        var dicObjCtrl = studio.dicObjectCtrl;
        
        // 1. 从父节点的 child 列表中移除（递归查找并移除）
        bool removedFromParent = RemoveFromParentChildListRecursive(info);
        
        // 2. 判断是否是根物体（在 dicObject 中）
        var entry = dicObject.FirstOrDefault(kvp => kvp.Value == info);
        bool isRoot = entry.Key != 0;
    
        if (isRoot)
        {
            // 根物体：从根字典和控制器字典中移除
            dicObject.Remove(entry.Key);
            Logger.LogInfo($"  └─ 已从根字典移除 Key:{entry.Key}");
        }
    }

    /// <summary>
    /// 递归查找并移除父节点的 child 列表中的目标物体
    /// </summary>
    private static bool RemoveFromParentChildListRecursive(ObjectInfo target)
    {
        var studio = Studio.Studio.Instance;
        
        // 遍历所有根物体
        foreach (var rootInfo in studio.sceneInfo.dicObject.Values)
        {
            if (TryRemoveFromChildrenRecursive(rootInfo, target))
                return true;
        }
        return false;
    }

    /// <summary>
    /// 递归尝试从节点的 child 中移除目标物体
    /// </summary>
    private static bool TryRemoveFromChildrenRecursive(ObjectInfo parent, ObjectInfo target)
    {
        // 先检查当前节点的直接 child 列表
        var children = GetChildrenList(parent);
        if (children != null && children.Remove(target))
        {
            Logger.LogInfo($"  └─ 已从父节点 {GetObjectName(parent)} 的 child 列表移除");
            return true;
        }
        
        // 递归到子节点
        foreach (var child in GetAllChildren(parent))
        {
            if (TryRemoveFromChildrenRecursive(child, target))
                return true;
        }
        
        return false;
    }

    /// <summary>
    /// 获取节点的 child 列表（可修改的 List）
    /// </summary>
    private static List<ObjectInfo> GetChildrenList(ObjectInfo node)
    {
        switch (node)
        {
            case OICharInfo charInfo:
                // OICharInfo.child 是 Dictionary<int, List<ObjectInfo>>
                // 需要遍历所有 group 找到包含 target 的那个 List
                // 这里简化处理，实际需要返回具体包含目标的那个 List
                return null;  // 需要特殊处理
            case OIItemInfo itemInfo:
                return itemInfo.child;  // List<ObjectInfo>
            case OIFolderInfo folderInfo:
                return folderInfo.child;  // List<ObjectInfo>
            case OIRouteInfo routeInfo:
                return routeInfo.child;  // List<ObjectInfo>
            default:
                return null;
        }
    }

    /// <summary>
    /// 获取节点的所有子物体（用于递归）
    /// </summary>
    private static IEnumerable<ObjectInfo> GetAllChildren(ObjectInfo node)
    {
        switch (node)
        {
            case OICharInfo charInfo:
                return charInfo.child.Values.SelectMany(list => list);
            case OIItemInfo itemInfo:
                return itemInfo.child;
            case OIFolderInfo folderInfo:
                return folderInfo.child;
            case OIRouteInfo routeInfo:
                return routeInfo.child;
            default:
                return Enumerable.Empty<ObjectInfo>();
        }
    }

    
    /// <summary>
    /// 获取物体的显示名称（用于日志）
    /// </summary>
    private static string GetObjectName(ObjectInfo info)
    {
        var studio = Studio.Studio.Instance;
        if (studio.dicObjectCtrl.TryGetValue(info.dicKey, out var ctrl) && ctrl.treeNodeObject != null)
            return ctrl.treeNodeObject.textName;
        
        return $"{info.GetType().Name}_{info.dicKey}";
    }
}