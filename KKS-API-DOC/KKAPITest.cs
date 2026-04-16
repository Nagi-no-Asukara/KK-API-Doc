using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using HarmonyLib;
using HarmonyLib.Public.Patching;
using KKAPI;
using KKAPI.Chara;
using KKAPI.Maker;
using KKAPI.Studio;
using KKAPI.Studio.SaveLoad;
using KKS_API_DOC.KKAPIDemo;
using KKS_API_DOC.UnityPluginDemo;
using UnityEngine;

namespace KKS_API_DOC
{
    
    [BepInPlugin(GUID, PluginName, Version)]
    [BepInDependency(KoikatuAPI.GUID, KoikatuAPI.VersionConst)]
    public class KKAPITest: BaseUnityPlugin
    {
        public const string PluginName = "KKS_TESTDemo";
        public const string GUID = "org.njaecha.plugins.testDemo";
        public const string materialEditorPluginGUID = "com.deathweasel.bepinex.materialeditor";
        public const string Version = "1.0.0";

        internal new static ManualLogSource Logger;
        
        public static ConfigEntry<KeyboardShortcut> hotkey;

        public static KKAPIUI UI;
        public static AccessoryTest AccessoryTest;
        private void LogIfEnabled(LogLevel level, object data)
        {
          
        }
// internal Dictionary<int, ChaFileAccessory.PartsInfo> PartsInfo = new Dictionary<int, ChaFileAccessory.PartsInfo>();
        public void Awake()
        {
            Logger = base.Logger;
            KeyboardShortcut defaultShortcut = new KeyboardShortcut(KeyCode.M, KeyCode.LeftAlt);
            hotkey = Config.Bind("_Miuna_Test", "Hotkey", defaultShortcut, "Press this key to open the UI");
            //只有注册了才会调用 即addComponent GUID 和 extendData绑定
            //CharacterApi.RegisterExtraBehaviour<MiunaCharaController>(GUID);
            //CharacterApi.RegisterExtraBehaviour<ExtendSaveDemo>(GUID);
            UI = this.GetOrAddComponent<KKAPIUI>();
            StudioSaveLoadApi.RegisterExtraBehaviour<MiunaSceneController>(GUID);
            //AccessoryTest = this.GetOrAddComponent<AccessoryTest>();
            //Harmony.CreateAndPatchAll(typeof(Hooks));
        }
        public void OnEnable()
        {
            //Char
            // CharacterApi.CharacterReloaded += OnCharacterReloaded;
            // CharacterApi.CoordinateLoaded += OnCoordinateLoaded;
            // CharacterApi.CoordinateSaving += OnCoordinateSaving;
            // //Accessories
            // AccessoriesApi.AccessoryKindChanged += OnAccessoryKindChanged;
            // AccessoriesApi.AccessoriesCopied += OnAccessoryCopied;
            // AccessoriesApi.AccessoryTransferred += OnAccessoryTransferred;
            // AccessoriesApi.SelectedMakerAccSlotChanged += OnSelectedMakerAccSlotChanged;
            // AccessoriesApi.MakerAccSlotAdded += OnMakerAccSlotAdded;
        }

        public void OnCharacterReloaded(object render,CharaReloadEventArgs reloadedCharacter)
        {
            Logger.LogWarning(
                $"OnCharacterReloaded : {reloadedCharacter.ReloadedCharacter.chaFile.charaFileName}");
        }

        public void OnCoordinateLoaded(object render, CoordinateEventArgs coordinate)
        {
            Logger.LogWarning(
                $"OnCoordinateLoaded : {coordinate.LoadedCoordinate.coordinateName}");
        }

        public void OnCoordinateSaving(object render, CoordinateEventArgs coordinate)
        {
            Logger.LogWarning(
                $"OnCoordinateSaving : {coordinate.LoadedCoordinate.coordinateName}");
        }
        public void OnAccessoryKindChanged(object sender,AccessorySlotEventArgs args)
        {
            LogIfEnabled(LogLevel.Warning, $"OnAccessoryKindChanged : {args.SlotIndex}");
        }
        
        public void OnAccessoryCopied(object sender,AccessoryCopyEventArgs args)
        {
            LogIfEnabled(LogLevel.Warning, $"OnAccessoryCopied : source:{args.CopySource},destination:{args.CopyDestination},slot : {args.CopiedSlotIndexes}");
        }

        public void OnAccessoryTransferred(object sender, AccessoryTransferEventArgs args)
        {
            LogIfEnabled(LogLevel.Warning, $"OnAccessoriesTransferred: source:{args.SourceSlotIndex},des:{args.DestinationSlotIndex}");
        }

        //一选中就触发 和数组一样 index从0开始
        //但也有bug 总会莫名触发
        public void OnSelectedMakerAccSlotChanged(object sender,AccessorySlotEventArgs args)
        {
            LogIfEnabled(LogLevel.Warning, $"OnSelectedMakerAccSlotChanged : {args.SlotIndex}");
        }

        //一般来说 是 增加slot的时候触发 但是触发条件古怪 所以别用
        public void OnMakerAccSlotAdded(object sender, AccessorySlotEventArgs args)
        {
            LogIfEnabled(LogLevel.Warning, $"OnMakerAccSlotAdded : {args.SlotIndex}");
        }
    }
}