using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public static class Cleaning 
{
    /// <summary>
    /// Очищаем список с конца, проверяем на null и MonoBehaviour == null
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="list"></param>
    public static void CleanupList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i] == null || (list[i] as MonoBehaviour) != null)
            {
                list.RemoveAt(i);
            }
        }
    }
}
