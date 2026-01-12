using System;
using System.Collections.Generic;
using UnityEngine;
using LederyCore.Utilities.JsonHelper;


public class JsonTest : MonoBehaviour
{
    [Serializable]
    public class TestData
    {
        public int id;
        public string name;
    }
    void Start()
    {
        // Test serialization of a simple object
        TestData data = new TestData { id = 1, name = "Test" };
        string jsonData = JsonHelper.Serialize(data, true);
        Debug.Log("Serialized Object: " + jsonData);
        // Test serialization of a list
        List<TestData> dataList = new List<TestData>
        {
            new TestData { id = 1, name = "Test1" },
            new TestData { id = 2, name = "Test2" }
        };
        string jsonList = JsonHelper.Serialize(dataList, true);
        Debug.Log("Serialized List: " + jsonList);
        // Test serialization of a dictionary
        Dictionary<int, TestData> dataDict = new Dictionary<int, TestData>
        {
            { 1, new TestData { id = 1, name = "DictTest1" } },
            { 2, new TestData { id = 2, name = "DictTest2" } }
        };
        string jsonDict = JsonHelper.Serialize(dataDict, true);
        Debug.Log("Serialized Dictionary: " + jsonDict);

        
    }
}