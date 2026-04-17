using System.Collections.Generic;
using KKAPI.Chara;
using KKAPI.Maker;
using UnityEngine;

namespace KKS_API_DOC.KKAPIDemo
{
    public class AccessoryTest : MonoBehaviour
    {

        public void GetCurrentSlotNum()
        {
            int sum = 0;
            foreach (var go in MakerAPI.GetCharacterControl().GetAccessoryObjects())
            {
                if (go != null)
                {
                    sum++;
                }
            }
            MiunaKKAPI.Logger.LogWarning(sum);
        }

        public void ScanAccessories()
        {
            int index = 0;
            foreach (var part in MakerAPI.GetCharacterControl().nowCoordinate.accessory.parts)//所有可用的slot (包括没有装载信息的)
            {
                if (part.type != 120)
                {
                    MiunaKKAPI.Logger.LogWarning($" index : {index} type: {part.type} id : {part.id}");
                }
                index++;
            }
            // foreach (var go in MakerAPI.GetCharacterControl().GetAccessoryObjects()) //完全不懂 获得的都是不是null 
            // {
            //     if (go != null)
            //     {
            //         var part = MakerAPI.GetCharacterControl().nowCoordinate.accessory.parts[index];
            //         MiunaKKAPI.Logger.LogWarning($" index : {index} type: {part.type} id : {part.id}");
            //     }
            //     else
            //     {
            //         
            //         MiunaKKAPI.Logger.LogWarning($" index : {index} go is null !");
            //     }
            //     index++;
            // }
        }
        public void Test()
        {
            MiunaKKAPI.Logger.LogWarning($"Test : {MakerAPI.GetCharacterControl().nowCoordinate.accessory.parts.Length}");
            foreach (var part in MakerAPI.GetCharacterControl().nowCoordinate.accessory.parts)
            {
                MiunaKKAPI.Logger.LogWarning($"parent Key : {part.parentKey}"); //transform name 也可以理解为bone node enum 挂载在哪个parent下
                ForEach2D(part.addMove, (i, j, v) => // move 和 骨骼绑定有关 不细究
                {
                    MiunaKKAPI.Logger.LogWarning($"addMove[{i},{j}] : {v}");
                });
                MiunaKKAPI.Logger.LogWarning($"type {part.type}"); //没找到枚举 120是None 121是下拉框第一种类型 以此类推
                MiunaKKAPI.Logger.LogWarning($"id {part.id}"); //就是具体的类型id 比如丰川祥子的头发 和type共同组成acc标识符
            }
            
        }

        public void GetAccessoryInfo(int slot)
        {
            ChaAccessoryComponent accessoryComponent = MakerAPI.GetCharacterControl().GetAccessoryComponent(slot);
            MiunaKKAPI.Logger.LogWarning($"accessory component : {accessoryComponent.initialize}");
            var part = MakerAPI.GetCharacterControl().nowCoordinate.accessory.parts[slot];
            MiunaKKAPI.Logger.LogWarning($"type {part.type}"); //没找到枚举 120是None 121是下拉框第一种类型 以此类推
            MiunaKKAPI.Logger.LogWarning($"id {part.id}"); //就是具体的类型id 比如丰川祥子的头发 和type共同组成acc标识符
        }
        public List<int> GetAvailableSlot()
        {
            var res = new List<int>();
            int index = 0;
            foreach (var part in MakerAPI.GetCharacterControl().nowCoordinate.accessory.parts)//所有可用的slot (包括没有装载信息的)
            {
                if (part.type != 120)
                {
                    MiunaKKAPI.Logger.LogWarning($"id {part.id}");
                    res.Add(index);
                }
                index++;
            }

            return res;
        }
        public static void ForEach2D<T>(T[,] array, System.Action<int, int, T> action)
        {
            if (array == null) return;

            int rows = array.GetLength(0);
            int cols = array.GetLength(1);

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    action(i, j, array[i, j]);
                }
            }
        }
    }
}