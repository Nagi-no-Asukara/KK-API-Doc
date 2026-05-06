using System.Collections.Generic;
using BepInEx.Logging;
using KKS_API_DOC;
using Studio;
using UnityEngine;
using UnityEngine.UI;


public static class ScanTool
{
    // 使用唯一索引路径作为 Key
    private static Dictionary<string, bool> toggleSnapshot = new();

    private static ManualLogSource Logger = MiunaKKAPI.Logger;
    //Light
    public static void ScanLight()
    {
        Logger.LogDebug("ScanLight");
        Light [] lights = GameObject.FindObjectsOfType<Light>();
        Logger.LogDebug($"Lights Count: {lights.Length}");
        foreach (var light in lights)
        {
            Logger.LogDebug($"=== Light Info ===");
            Logger.LogDebug($"Name: {light.name}");
            Logger.LogDebug($"Type: {light.type}");
            Logger.LogDebug($"Color: {light.color}");
            Logger.LogDebug($"Intensity: {light.intensity}");
            Logger.LogDebug($"Shadows: {light.shadows}");
            Logger.LogDebug($"Shadow Bias: {light.shadowBias}");
            Logger.LogDebug($"Culling Mask: {light.cullingMask}");
            Logger.LogDebug($"Light Enabled: {light.enabled}");
            Logger.LogDebug($"GameObject Active: {light.gameObject.activeSelf}");
            Logger.LogDebug($"Position: {light.transform.position}");
            Logger.LogDebug($"Rotation: {light.transform.rotation.eulerAngles}");
        }
    }
    
    private static Dictionary<string, Vector3> cameraPositionSnapshot = new Dictionary<string, Vector3>();
    private static Dictionary<string, Quaternion> cameraRotationSnapshot = new Dictionary<string, Quaternion>();

    public static void ScanCamera()
    {
        Logger.LogDebug("ScanCamera");
        Camera [] cameras = GameObject.FindObjectsOfType<Camera>();
        Logger.LogDebug($"Cameras Count: {cameras.Length}");
        foreach (var cam in cameras)
        {
            if (cameraPositionSnapshot.TryGetValue(cam.name, out Vector3 lastPos))
            {
                if (cam.transform.position != lastPos)
                {
                    Logger.LogWarning($"[Camera Position Changed] {cam.name}: {lastPos} -> {cam.transform.position}");
                }
                if (cam.transform.rotation != cameraRotationSnapshot[cam.name])
                {
                    Logger.LogWarning($"[Camera Rotation Changed] {cam.name}: " +
                                      $"{cameraRotationSnapshot[cam.name].eulerAngles} -> {cam.transform.rotation.eulerAngles}");
                }
            }
            else
            {
                Logger.LogDebug($"=== Camera Info ===");
                Logger.LogWarning($"Name: {cam.name}");
                Logger.LogDebug($"Field of View: {cam.fieldOfView}");
                Logger.LogDebug($"Clipping Planes: Near={cam.nearClipPlane}, Far={cam.farClipPlane}");
                Logger.LogDebug($"Clear Flags: {cam.clearFlags}");
                Logger.LogDebug($"Background Color: {cam.backgroundColor}");
                Logger.LogDebug($"Culling Mask: {cam.cullingMask}");
                Logger.LogDebug($"Camera Enabled: {cam.enabled}");
                Logger.LogDebug($"GameObject Active: {cam.gameObject.activeSelf}");
                Logger.LogDebug($"Position: {cam.transform.position}");
                Logger.LogDebug($"Rotation: {cam.transform.rotation.eulerAngles}");
            }
            cameraPositionSnapshot[cam.name] = cam.transform.position;
            cameraRotationSnapshot[cam.name] = cam.transform.rotation;
        }
    }
    //toggle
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