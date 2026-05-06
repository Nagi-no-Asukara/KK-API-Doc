using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Illusion.Extensions;
using JetPack;
using KKS_API_DOC;
using KKS_API_DOC.Extension;
using Sideloader.AutoResolver;
using Studio;

namespace AssetImport;

public static class StudioTools
{
    
    
    public static void PrintTreeNodeRecursive(TreeNodeObject node, int level)
    {
        if (node == null) return;

        // 生成缩进，方便观察层级
        string indent = new string(' ', level * 4) + "|-- ";
        string textName = node.textName?? "No Name";
    
        // 打印当前节点名称
        MiunaKKAPI.Logger.LogWarning($"{indent}{textName}");

        // 递归处理子节点 (m_child 包含了 组:首, 部位:首 等所有子项)
        if (node.child != null && node.child.Count > 0)
        {
            foreach (var child in node.child)
            {
                PrintTreeNodeRecursive(child, level + 1);
            }
        }
    }
    
    public static void ScanStudioObj()
    {
        var studioInstance = Studio.Studio.Instance;
        if (studioInstance == null) return;

        var sceneInfo = studioInstance.sceneInfo;
        var dicCtrl = studioInstance.dicObjectCtrl;

        MiunaKKAPI.Logger.LogWarning($"--- [Full Scene Scan] Total Roots: {sceneInfo.dicObject.Count} ---");

        foreach (var kvp in sceneInfo.dicObject)
        {
            int key = kvp.Key;
            ObjectInfo dataInfo = kvp.Value;

            // 1. 核心修正逻辑：确保 dicKey 同步
            if (dataInfo.dicKey != key)
            {
                MiunaKKAPI.Logger.LogWarning($"[Fixing ID] Key:{key} was internally {dataInfo.dicKey}. Syncing...");
                SetDicKeyWithReflection(dataInfo, key);
            }

            // 2. 尝试从控制器字典里抓取详细信息（主要是为了 nodeName）
            string detail = "No Controller";
            if (dicCtrl.TryGetValue(key, out ObjectCtrlInfo ctrl))
            {
                // 使用属性 textName 避免报错
                string nodeName = ctrl.treeNodeObject?.textName ?? "Unknown";
                string parentName = ctrl.parentInfo?.treeNodeObject?.textName ?? "None";
                detail = $"Name: [{nodeName}] | Parent: [{parentName}]";
            }

            // 3. 最终汇总打印
            // 格式：[Key] 类型 | 可视状态 | 详细名称与父级
            MiunaKKAPI.Logger.LogInfo($"[ID: {key:D3}] Kind: {dataInfo.kind} | Visible: {dataInfo.visible} | {detail}");
        }
    }

    /// <summary>
    /// 反射设置 dicKey (处理编译器生成的 BackingField)
    /// </summary>
    public static void SetDicKeyWithReflection(ObjectInfo info, int newKey)
    {
        try
        {
            // KKS 中混淆后的 BackingField 通常是这个固定格式
            var field = AccessTools.Field(typeof(ObjectInfo), "<dicKey>k__BackingField");
            if (field != null)
            {
                field.SetValue(info, newKey);
            }
            else
            {
                // 备选方案：通过属性 setter 反射
                var prop = typeof(ObjectInfo).GetProperty("dicKey");
                prop?.GetSetMethod(true)?.Invoke(info, new object[] { newKey });
            }
        }
        catch (Exception e)
        {
            MiunaKKAPI.Logger.LogError($"反射同步 ID 失败: {e.Message}");
        }
    }
    
    public static void DeepScanStudioScene()
    {
        var studio = Studio.Studio.Instance;
        if (studio == null) return;

        var scene = studio.sceneInfo;
        // 用于记录全局已出现的 ID，Key 是 ID，Value 是该 ID 第一次出现时的对象名称
        Dictionary<int, string> idTracker = new Dictionary<int, string>();

        MiunaKKAPI.Logger.LogInfo($"--- [Deep Scan Start] Roots Count: {scene.dicObject.Count} ---");

        foreach (var kvp in scene.dicObject)
        {
            // 这里的 kvp.Key 是根字典的索引，kvp.Value 是 ObjectInfo
            ProcessObjectRecursive(kvp.Value, 0, idTracker);
        }

        MiunaKKAPI.Logger.LogInfo("--- [Deep Scan Finished] ---");
    }

    private static void ProcessObjectRecursive(ObjectInfo info, int level, Dictionary<int, string> idTracker)
    {
        if (info == null) return;

        // 1. 获取当前对象的显示名称（通过控制器查找）
        string nodeName = "Unknown";
        if (Studio.Studio.Instance.dicObjectCtrl.TryGetValue(info.dicKey, out var ctrl))
        {
            nodeName = ctrl.treeNodeObject?.textName ?? "No Name";
        }

        // 2. 核心冲突检查
        string indent = new string(' ', level * 4) + "|-- ";
        if (idTracker.ContainsKey(info.dicKey))
        {
            // 宇宙笑话发生现场！
            MiunaKKAPI.Logger.LogError(
                $"{indent}[CONFLICT!] ID {info.dicKey} 重复！当前对象: {nodeName}，首次出现于: {idTracker[info.dicKey]}");
        }
        else
        {
            idTracker.Add(info.dicKey, nodeName);
            MiunaKKAPI.Logger.LogInfo($"{indent}[ID: {info.dicKey}] {nodeName} (Kind: {info.kind})");
        }

        // 3. 仿照源码进行递归深度扫描
        switch (info)
        {
            case OICharInfo charInfo:
                foreach (var group in charInfo.child.Values)
                foreach (var child in group)
                    ProcessObjectRecursive(child, level + 1, idTracker);
                break;
            case OIItemInfo itemInfo:
                foreach (var child in itemInfo.child) ProcessObjectRecursive(child, level + 1, idTracker);
                break;
            case OIFolderInfo folderInfo:
                foreach (var child in folderInfo.child) ProcessObjectRecursive(child, level + 1, idTracker);
                break;
        }
    }
    
    
    public static void ScanStudioItems()
    {
        var dicObjectInfo = new Dictionary<int, ObjectInfo>();
        var dicObjectInfoOrder = new Dictionary<int, int>();
        int objectOrder = 0;
        Type targetType = typeof(OIItemInfo);

        var sceneObjects = Singleton<Studio.Studio>.Instance.sceneInfo.dicObject;

        MiunaKKAPI.Logger.LogInfo($"[Scanner] 开始层级扫描，根对象数: {sceneObjects.Count}");

        foreach (var kvp in sceneObjects)
        {
            ObjectInfo rootInfo = kvp.Value;
            EnsureKeyConsistency(rootInfo);
            // 打印根节点（深度为 0）
            PrintNode(rootInfo, 0, targetType);

            // 处理逻辑
            if (rootInfo.GetType() == targetType)
                dicObjectInfoOrder[rootInfo.dicKey] = objectOrder++;

            dicObjectInfo[rootInfo.dicKey] = rootInfo;

            // 开始递归（从深度 1 开始）
            FindObjectsRecursive(rootInfo, ref dicObjectInfo, ref dicObjectInfoOrder, ref objectOrder, targetType,
                1);
        }
        //获得后自动加1
        MiunaKKAPI.Logger.LogWarning($"NextIndex : { Singleton<Studio.Studio>.Instance.sceneInfo.GetNewIndex()}");
    }

    public static void FindObjectsRecursive(
        ObjectInfo objectInfo,
        ref Dictionary<int, ObjectInfo> dicObjectInfo,
        ref Dictionary<int, int> dicObjectInfoOrder,
        ref int objectOrder,
        Type objectType,
        int depth) // 新增深度参数
    {
        IEnumerable<ObjectInfo> children = objectInfo switch
        {
            OICharInfo charInfo => charInfo.child.Values.SelectMany(list => list),
            OIItemInfo itemInfo => itemInfo.child,
            OIFolderInfo folderInfo => folderInfo.child,
            OIRouteInfo routeInfo => routeInfo.child,
            _ => null
        };

        if (children == null) return;

        foreach (var child in children)
        {
            EnsureKeyConsistency(child);
            // 打印当前子节点
            PrintNode(child, depth, objectType);

            if (!dicObjectInfo.ContainsKey(child.dicKey))
                dicObjectInfo.Add(child.dicKey, child);

            if (objectType != null && child.GetType() == objectType)
            {
                if (!dicObjectInfoOrder.ContainsKey(child.dicKey))
                    dicObjectInfoOrder.Add(child.dicKey, objectOrder++);
            }

            // 递归，深度 +1
            FindObjectsRecursive(child, ref dicObjectInfo, ref dicObjectInfoOrder, ref objectOrder, objectType,
                depth + 1);
        }
    }

    // 专门负责格式化输出的辅助函数
    private static void PrintNode(ObjectInfo info, int depth, Type targetType)
    {
        // 生成缩进：深度为 2 时输出 "  |--"
        string indent = depth == 0 ? "" : new string(' ', (depth - 1) * 4) + "└── ";
        
        string typeName = info.GetType().Name;

        // 如果是文件夹或角色，加点图标好分辨
        string icon = info switch
        {
            OIFolderInfo _ => "📁",
            OICharInfo _ => "👤",
            OIItemInfo _ => "📦",
            OIRouteInfo _ => "🛣️",
            _ => "📄"
        };

        if (Singleton<Studio.Studio>.Instance.dicObjectCtrl.TryGetValue(info.dicKey, out var ctrl))
        {
            MiunaKKAPI.Logger.LogInfo(
                $"Depth:{depth} {indent}{icon} {typeName} DicKey:{info.dicKey} " +
                $"name : {ctrl.treeNodeObject?.textName}");   
        }
        else
        {
            MiunaKKAPI.Logger.LogInfo(
                $"Depth:{depth} {indent}{icon} {typeName} DicKey:{info.dicKey} " +
                $"name : No Controller");
        }
    }

    private static void EnsureKeyConsistency(ObjectInfo info)
    {
        var studio = Singleton<Studio.Studio>.Instance;
    
        // 找到这个 Info 对象在 dicObjectCtrl 中的实际索引
        // 我们通过直接遍历或查找引用来反向确认它的“真实 ID”
        var actualEntry = studio.dicObjectCtrl.FirstOrDefault(x => x.Value.objectInfo == info);

        if (info is OIItemInfo itemInfo)
        {
            MiunaKKAPI.Logger.LogWarning(GetModOrigin(itemInfo));
        }
        if (actualEntry.Value != null)
        {
            int realKey = actualEntry.Key;
            if (info.dicKey != realKey)
            {
                MiunaKKAPI.Logger.LogError(
                    $"[MiunaFix] 检测到 Key 不一致! 物件:{actualEntry.Value.treeNodeObject?.textName} " +
                    $"InfoKey({info.dicKey}) -> CtrlKey({realKey}) 尝试修正");
            
                // 修正 Info 内部的 Key
                info.dicKey = realKey;
            }
        }
    }
    
    
    public static string GetModOrigin(OIItemInfo itemInfo)
    {
        MiunaKKAPI.Logger.LogInfo($"itemNo : {itemInfo.no}");
        // 1. 调用你发现的那个方法，传入 localSlot (即物品在 Studio 里的槽位/编号)
        // 注意：itemInfo.no 往往对应 Sideloader 逻辑里的 localSlot
        var resolveInfos = UniversalAutoResolver.GetStudioResolveInfos(itemInfo.no, true);
    
        // 2. 找到匹配的 Info
        // 存档里可能存了多个 resolve info，我们找 GUID 不为空的那一个
        var resolveInfo = resolveInfos.FirstOrDefault(x => !string.IsNullOrEmpty(x.GUID));

        if (resolveInfo != null)
        {
            // 3. 通过 GUID 去 Sideloader 的全局加载字典里查
            // Sideloader.Sideloader.LoadedZips 包含了所有已加载的 .zipmod 元数据
            if (Sideloader.Sideloader.ZipArchives.TryGetValue(resolveInfo.GUID, out var zipData))
            {
                // 这里可以拿到：
                // zipData.Name -> Mod 名字
                // zipData.FilePath -> 磁盘上的物理路径 (e.g. "mods/items/my_mod.zipmod")
                return $"mod name [{zipData}";
            }
        
            // 如果没找到物理文件，至少返回 GUID
            return $"GUID: {resolveInfo.GUID}";
        }

        return "Vanilla / Unknown";
    }
    
    public static void SetSideLoaderNewIndex(int value = 0)
    {
        MiunaKKAPI.Logger.LogInfo(">>> 启动 Sideloader ID 同步工具 <<<");

        if (value == 0)
        {
            var allKeys = Studio.Studio.Instance.sceneInfo.dicObject.Keys;
            value = (allKeys.Count > 0 ? allKeys.Max() : 0) + 1;
        }

        try
        {
            // 1. 遍历所有加载的程序集，寻找包含 KKAPI 的那个
            // 从你的 Rider 截图看，目标类在 KKAPI.dll 中
            var targetAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name.Contains("KKSAPI"));

            if (targetAssembly == null)
            {
                MiunaKKAPI.Logger.LogError("未找到 KKSAPI程序集！");
                return;
            }

            // 2. 按照 Rider 截图中的层级结构寻找类型
            // 外部类全名：KKAPI.Studio.SaveLoad.StudioSaveLoadApi
            // 嵌套类：Hooks
            string fullTypeName = "KKAPI.Studio.SaveLoad.StudioSaveLoadApi+Hooks";
            Type hooksType = targetAssembly.GetType(fullTypeName);

            // 如果 GetType 失败，尝试手动寻找
            if (hooksType == null)
            {
                hooksType = targetAssembly.GetTypes()
                    .FirstOrDefault(t => t.Name == "Hooks" && t.DeclaringType != null && t.DeclaringType.Name == "StudioSaveLoadApi");
            }

            if (hooksType == null)
            {
                MiunaKKAPI.Logger.LogError($"无法定位类型: {fullTypeName}。请检查 KKAPI 版本。");
                return;
            }

            // 3. 获取并设置字段
            FieldInfo field = hooksType.GetField("_newIndex", BindingFlags.NonPublic | BindingFlags.Static);
            if (field != null)
            {
                field.SetValue(null, value);
                MiunaKKAPI.Logger.LogWarning($"[ID FIX] 成功同步！Sideloader 下一个生成的 ID 将从 {value} 开始。");
            }
            else
            {
                MiunaKKAPI.Logger.LogError("未找到私有字段 _newIndex，可能被混淆或重命名。");
            }
        }
        catch (Exception ex)
        {
            MiunaKKAPI.Logger.LogError($"同步过程中崩溃: {ex.Message}");
        }
    }
    
        
    // 反编译代码
    public static ObjectCtrlInfo LoadChild(
        ObjectInfo _child,
        ObjectCtrlInfo _parent = null,
        TreeNodeObject _parentNode = null)
    {
        switch (_child.kind)
        {
            case 0:
                OICharInfo _info = _child as OICharInfo;
                return _info.sex == 1 ? AddObjectFemale.Load(_info, _parent, _parentNode) : AddObjectMale.Load(_info, _parent, _parentNode);
            case 1:
                return AddObjectItem.Load(_child as OIItemInfo, _parent, _parentNode);
            case 2:
                return AddObjectLight.Load(_child as OILightInfo, _parent, _parentNode);
            case 3:
                return AddObjectFolder.Load(_child as OIFolderInfo, _parent, _parentNode);
            case 4:
                return AddObjectRoute.Load(_child as OIRouteInfo, _parent, _parentNode);
            case 5:
                return AddObjectCamera.Load(_child as OICameraInfo, _parent, _parentNode);
            case 7:
                return AddObjectText.Load(_child as OITextInfo, _parent, _parentNode);
            default:
                return null;
        }
    }
    
    public enum StudioObjKind
    {
        Char = 0, //角色 (Male/Female)
        Item = 1,// 道具/物品 
        Light = 2, //光源
        Folder = 3, //文件夹/折叠组
        Route = 4, //路径/路线
        Camera = 5, //摄像机
        // 注意：代码里跳过了 case 6，通常 6 在某些版本里可能对应特殊的动效或已弃用的类型
        Text = 7 //文本对象
    }

}