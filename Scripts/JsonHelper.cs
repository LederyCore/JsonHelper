using System;
using System.Collections.Generic;
using UnityEngine;
using System.Text;

namespace LederyCore.Utilities.JsonHelper
{
    public static class JsonHelper
    {
        public static string Serialize<T>(T obj, bool prettyPrint = false)
        {
            return JsonUtility.ToJson(obj, prettyPrint);
        }

        public static string Serialize<T>(List<T> list, bool prettyPrint = false)
        {

            if (list == null || list.Count == 0) return "[]";

            // 각 요소를 JSON으로 변환
            StringBuilder sb = new StringBuilder();
            sb.Append("[");

            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(JsonUtility.ToJson(list[i], prettyPrint));
                if (i < list.Count - 1)
                {
                    sb.Append(",");
                    if (prettyPrint) sb.Append("\n");
                }
            }

            sb.Append("]");
            return sb.ToString();
        }

        public static string Serialize<K, V>(Dictionary<K, V> dict, bool prettyPrint = false)
        {
            List<SerializableDictionary<K, V>> dictList = new List<SerializableDictionary<K, V>>();
            SerializableDictionary<K, V> entry;
            foreach (K key in dict.Keys)
            {
                entry = new SerializableDictionary<K, V>();
                entry.Key = key;
                entry.Value = dict[key];
                dictList.Add(entry);
            }
            return Serialize(dictList, prettyPrint);
        }




        [Serializable]
        internal class SerializableDictionary<TKey, TValue>
        {
            public TKey Key;
            public TValue Value;
        }
    }
}