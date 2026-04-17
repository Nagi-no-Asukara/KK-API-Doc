using System.Collections.Generic;
using KKS_API_DOC;
using Studio;
using UnityEngine;
using UnityEngine.UI;


public class ScanTool
{
    // 使用唯一索引路径作为 Key
    private static Dictionary<string, bool> toggleSnapshot = new();

    public static void ScanAllToggles()
    {
        // 获取场景中所有的 Toggle 组件（包括隐藏的）
        Toggle[] currentToggles = Resources.FindObjectsOfTypeAll<Toggle>();
        int changedCount = 0;

        MiunaKKAPI.Logger.LogWarning($"--- 开始 UI 状态差分扫描 (当前总数: {currentToggles.Length}) ---");

        foreach (var tg in currentToggles)
        {
            if (tg == null) continue;

            // 生成带索引的唯一路径
            string uniquePath = GetUniqueGameObjectPath(tg.gameObject);
            bool currentState = tg.isOn;

            if (toggleSnapshot.TryGetValue(uniquePath, out bool lastState))
            {
                if (currentState != lastState)
                {
                    // 尝试多级抓取文本标签，增加识别率
                    string label = GetBestTextLabel(tg);

                    MiunaKKAPI.Logger.LogWarning($"[状态变动] 路径: {uniquePath}");
                    MiunaKKAPI.Logger.LogWarning($"          标签: {label} | 变化: {lastState} -> {currentState}");

                    toggleSnapshot[uniquePath] = currentState;
                    changedCount++;
                }
            }
            else
            {
                // 首次扫描或新生成的对象，存入快照
                toggleSnapshot[uniquePath] = currentState;
            }
        }

        if (changedCount == 0)
        {
            MiunaKKAPI.Logger.LogWarning("扫描完成：没有检测到任何状态变化。");
        }
        else
        {
            MiunaKKAPI.Logger.LogWarning($"扫描完成：检测到 {changedCount} 个组件发生变动。");
        }
    }

    /// <summary>
    /// 生成带兄弟节点索引的唯一路径：Name[Index]/Name[Index]
    /// </summary>
    private static string GetUniqueGameObjectPath(GameObject obj)
    {
        Transform cur = obj.transform;
        // 获取当前节点名和索引
        string path = $"{cur.name}[{cur.GetSiblingIndex()}]";
        
        while (cur.parent != null)
        {
            cur = cur.parent;
            // 逐级向上拼接索引
            path = $"{cur.name}[{cur.GetSiblingIndex()}]/{path}";
        }
        return "/" + path;
    }

    /// <summary>
    /// 尝试从当前物体、子物体或父物体中寻找有意义的 Text 内容
    /// </summary>
    private static string GetBestTextLabel(Toggle tg)
    {
        // 1. 找子物体（通常是 Toggle 下的 Label）
        Text t = tg.GetComponentInChildren<Text>(true);
        if (t != null && !string.IsNullOrEmpty(t.text)) return t.text;

        // 2. 找父物体（有些列表项的文字在根节点上）
        if (tg.transform.parent != null)
        {
            t = tg.transform.parent.GetComponentInChildren<Text>(true);
            if (t != null && !string.IsNullOrEmpty(t.text)) return t.text;
        }

        return "未知";
    }

    // 提供一个手动清空快照的方法，防止切换场景后数据过载
    public static void ClearSnapshot()
    {
        toggleSnapshot.Clear();
        MiunaKKAPI.Logger.LogInfo("Toggle 快照已清空。");
    }


    
}