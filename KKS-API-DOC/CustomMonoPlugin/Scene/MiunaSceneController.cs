using System.Collections.Generic;
using AssetImport;
using KKAPI.Studio.SaveLoad;
using KKAPI.Utilities;
using KKS_API_DOC.Extension;
using Studio;

namespace KKS_API_DOC.UnityPluginDemo;

public class MiunaSceneController : SceneCustomFunctionController
{

    protected override void OnSceneLoad(SceneOperationKind operation,
        ReadOnlyDictionary<int, ObjectCtrlInfo> loadedItems)
    {
        this.LogWarn($"SceneOperation: {operation}");
    }

    
    protected override void OnSceneSave()
    {
        this.LogWarn($"On SceneSave");
    }

    //注意 选择角色下面的treeNode的时候不会触发这个回调(本质不会被识别为obj 只是作为显示)
    protected override void OnObjectsSelected(List<ObjectCtrlInfo> objectCtrlInfos)
    {
        /**
         *    public ObjectInfo objectInfo; //内置核心信息 比如char可转为OICharInfo 内置chaControl
              public TreeNodeObject treeNodeObject; //studio 的面板信息
              public GuideObject guideObject; //unity的transform信息
              public ObjectCtrlInfo parentInfo;
         */
        foreach (var info in objectCtrlInfos)
        {
            // 1. 获取树状列表显示的名称 (最直观)
            string nodeName = info.treeNodeObject?.textName?? "Unknown";
        
            // 2. 获取位置信息
            string posStr = info.guideObject?.transformTarget != null 
                ? info.guideObject.transformTarget.position.ToString() 
                : "N/A";

            // 3. 组合精简但关键的信息
            this.LogWarn(
                $"[Selected] Name: {nodeName} | " +
                $"Key: {info.objectInfo?.dicKey} | " + //key感觉就是index 第一个studio的角色item为0 然后角色下属的一堆go 就是  1 、 2 、 3 、4
                $"Kind: {info.objectInfo?.kind} | " +
                $"Pos: {posStr} | " +
                $"Visible: {info.objectInfo?.visible} | " +
                $"ParentKey: {info.parentInfo?.objectInfo?.dicKey ?? -1}"
            );
            //增加打印treeNode
            // 2. 递归打印该对象在面板上的所有子节点 (比如你截图里的 部位:首)
            if (info.treeNodeObject != null)
            {
                this.LogWarn("--- Tree Hierarchy ---");
                StudioTools.PrintTreeNodeRecursive(info.treeNodeObject, 0);
            }
        }
    }
    
    
}