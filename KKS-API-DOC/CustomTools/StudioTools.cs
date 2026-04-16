using Illusion.Extensions;
using JetPack;
using KKS_API_DOC;
using KKS_API_DOC.Extension;
using Studio;

namespace AssetImport;

public static class StudioTools
{
    
    
    public enum StudioObjKind
    {
        /// <summary> 角色 (Male/Female) </summary>
        Char = 0,
    
        /// <summary> 道具/物品 </summary>
        Item = 1,
    
        /// <summary> 光源 </summary>
        Light = 2,
    
        /// <summary> 文件夹/折叠组 </summary>
        Folder = 3,
    
        /// <summary> 路径/路线 </summary>
        Route = 4,
    
        /// <summary> 摄像机 </summary>
        Camera = 5,
    
        // 注意：代码里跳过了 case 6，通常 6 在某些版本里可能对应特殊的动效或已弃用的类型
    
        /// <summary> 文本对象 </summary>
        Text = 7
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
    
    public static void PrintTreeNodeRecursive(TreeNodeObject node, int level)
    {
        if (node == null) return;

        // 生成缩进，方便观察层级
        string indent = new string(' ', level * 4) + "|-- ";
        string textName = node.textName?? "No Name";
    
        // 打印当前节点名称
        KKAPITest.Logger.LogWarning($"{indent}{textName}");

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

        // 1. 打印 dicObject (最全的数据字典)
        KKAPITest.Logger.LogWarning($"--- [Data] sceneInfo.dicObject (Count: {sceneInfo.dicObject.Count}) ---");
        foreach (var kvp in sceneInfo.dicObject)
        {
            // 这里的 Value 是 ObjectInfo，不是 ObjectCtrlInfo
            var info = kvp.Value;
            KKAPITest.Logger.LogInfo($"[DataKey: {kvp.Key}] Kind: {info.kind} | Visible: {info.visible}");
        }

        // 2. 打印 dicObjectCtrl (当前的实例控制器)
        KKAPITest.Logger.LogWarning($"--- [Ctrl] studio.dicObjectCtrl (Count: {studioInstance.dicObjectCtrl.Count}) ---");
        foreach (var kvp in studioInstance.dicObjectCtrl)
        {
            var ctrl = kvp.Value;
            string nodeName = ctrl.treeNodeObject?.textName ?? "Unknown";
            KKAPITest.Logger.LogInfo($"[CtrlKey: {kvp.Key}] Name: {nodeName} | Kind: {ctrl.objectInfo.kind}");
        }

        // 3. 打印 dicImport
        if (sceneInfo.dicImport != null)
        {
            KKAPITest.Logger.LogWarning($"--- [Import] sceneInfo.dicImport (Count: {sceneInfo.dicImport.Count}) ---");
            foreach (var kvp in sceneInfo.dicImport)
            {
                KKAPITest.Logger.LogInfo($"[ImportKey: {kvp.Key}] ObjectInfoKind: {kvp.Value?.kind}");
            }
        }
    }
}