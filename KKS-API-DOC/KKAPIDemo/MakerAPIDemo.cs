using KKAPI.Maker;

namespace KKS_API_DOC.KKAPIDemo;

public static class MakerAPIDemo
{


    public static void GetLoadFlags()
    {
        //对应card load界面的第一行的5个选项 其中 param对应的是 charInfo
        var loadFlags = MakerAPI.GetCharacterLoadFlags();
        MiunaKKAPI.Logger.LogWarning($"Load Flags : Body : {loadFlags.Body} , Hair : {loadFlags.Hair}, Cloth: {loadFlags.Clothes}, " +
                                    $"Face : {loadFlags.Face}, Param : {loadFlags.Parameters}"); //二进制标志位 1是obj 2是贴图 4是坐标 8是accessory 16是其他数据
    }
    public static void Test()
    {
        for (int i = 0; i < MakerAPI.GetCharacterControl().objHair.Length; i++)
        {
            MiunaKKAPI.Logger.LogWarning($"obj hair : {i}: {MakerAPI.GetCharacterControl().objHair[i]}");
        }
        for (int i = 0; i < MakerAPI.GetCharacterControl().objClothes.Length; i++)
        {
            MiunaKKAPI.Logger.LogWarning($"obj Cloth : {i}: {MakerAPI.GetCharacterControl().objClothes[i]}");
        }
        for (int i = 0; i < MakerAPI.GetCharacterControl().objParts.Length; i++)//纯底边 没数据 内置插件也没人用
        {
            MiunaKKAPI.Logger.LogWarning($"obj Parts : {i}: {MakerAPI.GetCharacterControl().objParts[i]}");
        }
    }
}