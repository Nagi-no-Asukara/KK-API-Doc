using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AssetImport;
using HarmonyLib;
using KKAPI;
using KKAPI.Maker;
using KKS_API_DOC.KKAPIDemo;
using UnityEngine;

namespace KKS_API_DOC
{
    public class MiunaKKAPIUI : MonoBehaviour
    {
        
        internal static Rect MainWindowRect = new (500, 40, 240, 400);
        
        public static bool UIActive;
        
        //下拉框
        private bool _isDropdownOpen = false;
        private List<int> _slots = null;
        private string[] _slotOptions = null; // 初始为空
        private int _selectedIndex = -1;      // -1 表示未选中
        private int _selectedSlot = -1;
        private Vector2 _scrollPos;
        
        void Update()
        {
            if (MiunaKKAPI.hotkey.Value.IsDown() && (KoikatuAPI.GetCurrentGameMode() == GameMode.Maker 
                                                     || KoikatuAPI.GetCurrentGameMode() == GameMode.Studio))
            {
                UIActive = !UIActive;
                return;
            }
            if (KoikatuAPI.GetCurrentGameMode() != GameMode.Studio && KoikatuAPI.GetCurrentGameMode() != GameMode.Maker)
                UIActive = false;
        }
        
        void OnGUI()
        {
            if (!(KoikatuAPI.GetCurrentGameMode() == GameMode.Maker || KoikatuAPI.GetCurrentGameMode() == GameMode.Studio)) return;
            if (UIActive)
            {
                MainWindowRect = GUI.Window(33361, MainWindowRect, WindowFunction, "Miuna KK Helper" + MiunaKKAPI.Version);
                KKAPI.Utilities.IMGUIUtils.EatInputInRect(MainWindowRect);
            }
        }
        
        private void WindowFunction(int windowID)
        {
          
            var y = 50;
            GUI.Label(new Rect(10,y,200,30),"MiunaTest");
            if (GUI.Button(new Rect(10,y += 20,200,30),"TestAcc"))
            {
                MiunaKKAPI.Logger.LogWarning("TestAcc");
                MiunaKKAPI.AccessoryTest.Test();
            }
            
            y += 25;
            string buttonText = _selectedIndex == -1 ? "Select a slot..." : _slotOptions[_selectedIndex];
            if (GUI.Button(new Rect(10, y, 200, 25), buttonText))
            {
                // 如果还没有数据，则触发加载
                LoadSlotOptions();
                _isDropdownOpen = !_isDropdownOpen;
            }

            // --- 2. 下拉框展开列表 ---
            if (_isDropdownOpen && _slotOptions != null)
            {
                float listHeight = Mathf.Min(_slotOptions.Length * 25, 100);
                Rect listRect = new Rect(10, y + 25, 200, listHeight);
        
                GUI.Box(listRect, ""); // 背景
                _scrollPos = GUI.BeginScrollView(listRect, _scrollPos, new Rect(0, 0, 180, _slotOptions.Length * 25));
                for (int i = 0; i < _slotOptions.Length; i++)
                {
                    if (GUI.Button(new Rect(0, i * 25, 180, 25), _slotOptions[i]))
                    {
                        _selectedIndex = i;
                        _isDropdownOpen = false;
                    }
                }
                GUI.EndScrollView();
            }

            // --- 3. 动态确定的按钮 ---
            // 计算位置：如果下拉框开了，按钮往下挪，否则就在下面
            float buttonY = _isDropdownOpen ? y + 135 : y + 35;

            // 关键：控制按钮是否可用
            // 如果没有选中任何项 (_selectedIndex == -1)，GUI.enabled 设为 false，按钮会变灰色且不可点击
            GUI.enabled = (_selectedIndex != -1); 
    
            if (GUI.Button(new Rect(10, buttonY, 200, 30), "Apply Option"))
            {
                _selectedSlot = _slots[_selectedIndex];
                MiunaKKAPI.Logger.LogWarning($"Applying: {_selectedSlot}");
                MiunaKKAPI.AccessoryTest.GetAccessoryInfo(_selectedSlot);
            }
            
            GUI.enabled = true; 
            // if (GUI.Button(new Rect(10, y + 165, 200, 30), "Scan Toggle"))
            // {
            //     ScanTool.ScanAllToggles();
            // }
            if (GUI.Button(new Rect(10, y + 165, 200, 30), "Scan Studio Obj"))
            {
                StudioTools.ScanStudioObj();
            }

            GUI.enabled = true; 
            if (GUI.Button(new Rect(10, y + 190, 200, 30), "Clear Log"))
            {
                ClearConsole();
            }
            
            // 记得把 enabled 设回 true，否则窗口里后面的控件（包括 DragWindow）都会失效
            GUI.enabled = true;

            if (GUI.Button(new Rect(10, y + 215, 200, 30), "Test CharAcc"))
            {

                var targetController = MakerAPI.GetCharacterControl()
                    .gameObject.GetComponentInChildren(ForceGetControllerType());
                if (targetController != null)
                {
                    object backupEnabled = AccessTools.Field(targetController.GetType(), "FunctionEnable")
                        .GetValue(targetController);
                    MiunaKKAPI.Logger.LogWarning((bool)backupEnabled);
                    object dictObj = AccessTools.Field(targetController.GetType(), "PartsInfo")
                        .GetValue(targetController);
                    if (dictObj is IDictionary dict)
                    {
                        // 3. 判断是否有元素
                        bool hasElements = dict.Count > 0;

                        if (hasElements)
                        {
                            int maxIndex = -1;
                            foreach (DictionaryEntry entry in dict)
                            {
                                int slotIndex = (int)entry.Key;
                                ChaFileAccessory.PartsInfo
                                    partsInfo = (ChaFileAccessory.PartsInfo)entry
                                        .Value; // 这里的 partsInfo 就是 ChaFileAccessory.PartsInfo 对象
                                MiunaKKAPI.Logger.LogWarning($"正在处理 Slot: {slotIndex} info : {partsInfo.type}");
                                maxIndex = Mathf.Max(maxIndex, slotIndex);
                            }

                            MiunaKKAPI.Logger.LogWarning($"PartsInfo 字典中有 {dict.Count} 个元素");
                        }
                    }
                }
            }
            GUI.enabled = true; 
            GUI.DragWindow();  
        }
        
        private void LoadSlotOptions()
        {
            // 这里换成你真实的加载逻辑
            _slots = MiunaKKAPI.AccessoryTest.GetAvailableSlot();
            _slotOptions = _slots.Select(s => 
            {
                return $"Slot {s + 1}";
            }).ToArray();
            MiunaKKAPI.Logger.LogWarning("Slots Loaded.");
        }
        public static void ClearConsole()
        {
            try
            {
                // 尝试执行标准的控制台清屏
                Console.Clear();
            }
            catch (System.IO.IOException)
            {
                // 有些环境下控制台句柄可能无法直接清除，这里做个缓冲
            }
        }
        
        public static Type ForceGetControllerType()
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "KKS_CharacterAccessory");

            if (assembly == null) return null;

            // 注意这里的加号！它是指向嵌套类的关键
            return assembly.GetType("CharacterAccessory+CharacterAccessoryController");
        }
    }
    
    public struct UIButton {
        public string Text;
        public Action Action;
    }
}