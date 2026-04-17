using System.Collections.Generic;
using BepInEx;
using ExtensibleSaveFormat;
using KK_Plugins.MaterialEditor;
using KKAPI;
using KKAPI.Chara;
using KKAPI.Maker;
using MessagePack;
using UnityEngine;

namespace KKS_API_DOC.UnityPluginDemo;

public class ExtendSaveDemo : CharaCustomFunctionController
{


    protected override void OnCardBeingSaved(GameMode currentGameMode)
    {
        MiunaKKAPI.Logger.LogWarning($"OnCardBeingSaved : {currentGameMode}");
    }

    protected override void OnReload(GameMode currentGameMode)
    {
        GetExtendData();
    }
    public void GetExtendData()
    {
        //不一样 但是输出的charFileName是一样的 摸不着头脑
        MiunaKKAPI.Logger.LogWarning($"LastLoadedChaFile{MakerAPI.LastLoadedChaFile?.charaFileName} : ChaControl : {ChaFileControl.charaFileName}");
        var allData = ExtendedSave.GetAllExtendedData(MakerAPI.LastLoadedChaFile ?? ChaFileControl);
        foreach (var kvp in allData)
        {
            MiunaKKAPI.Logger.LogWarning($"allData : {kvp.Key} : {kvp.Value.data}");
        }
        
        //根据register的guid获取data
        //var data = GetExtendedData();
        // foreach (var kvp in data.data)
        // {
        //     MiunaKKAPI.Logger.LogWarning($"OnReload : data : {kvp}");
        // }
        
        if (allData["com.deathweasel.bepinex.materialeditor"].data.TryGetValue("MaterialShaderList", out var shaderProperties) && shaderProperties != null)
        {
            var properties = MessagePackSerializer.Deserialize<List<MaterialEditorCharaController.MaterialShader>>((byte[])shaderProperties);
            for (var i = 0; i < properties.Count; i++)
            {
                var loadedProperty = properties[i];
                MiunaKKAPI.Logger.LogWarning($"objectType : {loadedProperty.ObjectType},slot: {loadedProperty.Slot} " +
                                            $"material : {loadedProperty.MaterialName},shader : {loadedProperty.ShaderName}");
                // int coordinateIndex = loadedProperty.ObjectType == MaterialEditorCharaController.ObjectType.Character ? 0 : loadedProperty.CoordinateIndex;
                // MaterialShaderList.Add(new MaterialEditorCharaController.MaterialShader(loadedProperty.ObjectType
                //     , coordinateIndex, loadedProperty.Slot, loadedProperty.MaterialName, loadedProperty.ShaderName
                //     , loadedProperty.ShaderNameOriginal, loadedProperty.RenderQueue, loadedProperty.RenderQueueOriginal));
            }
        }
        
    }
    //2026.4.13 8:55
    //     MigrationHelper : Dictionary<string, object>
    //
    //     moreAccessories : Dictionary<string, object>
    //
    //     com.deathweasel.bepinex.moreoutfits : Dictionary<string, object>
    //
    //     org.njaecha.plugins.assetimport : Dictionary<string, object>
    //
    //     org.njaecha.plugins.dbde : Dictionary<string, object>
    //
    //     org.njaecha.plugins.editfangs : Dictionary<string, object>
    //
    //     AAAAAAAAAAAA_Data : Dictionary<string, object>
    //
    //     com.deathweasel.bepinex.clothingunlocker : Dictionary<string, object>
    //
    //     com.deathweasel.bepinex.dynamicboneeditor : Dictionary<string, object>
    //
    //     com.deathweasel.bepinex.hairaccessorycustomizer : Dictionary<string, object>
    //
    //     com.deathweasel.bepinex.materialeditor : Dictionary<string, object>
    //
    //     com.deathweasel.bepinex.pushup : Dictionary<string, object>
    //
    //     KK_PregnancyPlus : Dictionary<string, object>
    //
    //     Marco.SkinEffects : Dictionary<string, object>
    //
    //     madevil.kk.ca : Dictionary<string, object>
    //
    //     marco.authordata : Dictionary<string, object>
    //
    //     orange.spork.advikplugin : Dictionary<string, object>
}