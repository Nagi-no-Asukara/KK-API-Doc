using System.Collections.Generic;
using ExtensibleSaveFormat;
using KK_Plugins.MaterialEditor;
using KKAPI;
using KKAPI.Chara;
using KKAPI.Maker;
using MaterialEditorAPI;
using MessagePack;
using UnityEngine;
using Logger = HarmonyLib.Tools.Logger;


namespace KKS_API_DOC.KKAPIDemo
{
    public class MiunaCharaController : CharaCustomFunctionController
    {
        
        
        protected override void OnCardBeingSaved(GameMode currentGameMode)
        {
            MiunaKKAPI.Logger.LogWarning($"OnCardBeingSaved : {currentGameMode}");
        }

        protected override void OnCoordinateBeingSaved(ChaFileCoordinate coordinate)
        {
            MiunaKKAPI.Logger.LogWarning($"OnCoordinateBeingSaved : {coordinate}");
        }
        
        public List<MaterialEditorCharaController.MaterialShader> MaterialShaderList = new ();
        //第二个参数一直为false 即使是加载同一张card
        //加载card时候触发
        protected override void OnReload(GameMode currentGameMode, bool maintainState)
        {
            var charControl = MakerAPI.GetCharacterControl();
            MiunaKKAPI.Logger.LogWarning($"OnReload : maintainState {maintainState} char : {charControl.chaFile.charaFileName}");
        }
        
        //第二个参数一直为false 即使是加载同一个cloth
        //加载Cloth触发
        protected override void OnCoordinateBeingLoaded(ChaFileCoordinate coordinate, bool maintainState)
        {
            MiunaKKAPI.Logger.LogWarning($"OnCoordinateBeingLoaded : maintainState {maintainState}");
        }
        
        
        
        
        //char数据
        /**
         * [Warning:KKS_TESTDemo] obj hair : 0: ct_hairB (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj hair : 1: ct_hairF (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj hair : 2: ct_hairS (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj hair : 3: ct_hairO_01 (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 0: ct_clothesTop (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 1: ct_clothesBot (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 2: ct_bra (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 3: ct_shorts (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 4: ct_gloves (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 5: ct_panst (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 6: ct_socks (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 7: ct_shoes_inner (UnityEngine.GameObject)
            [Warning:KKS_TESTDemo] obj Cloth : 8: ct_shoes_outer (UnityEngine.GameObject)
         */
    }
}