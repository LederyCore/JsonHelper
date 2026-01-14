using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;
using Debug = UnityEngine.Debug;

[Serializable]
public class ItemData
{
    public int id;
    public string name;
    public float power;
}

[Serializable]
public class DictWrapper<TKey, TValue> : ISerializationCallbackReceiver
{
    public List<TKey> keys = new List<TKey>();
    public List<TValue> values = new List<TValue>();
    public Dictionary<TKey, TValue> dict = new Dictionary<TKey, TValue>();

    public void OnBeforeSerialize()
    {
        keys.Clear(); values.Clear();
        foreach (var pair in dict) { keys.Add(pair.Key); values.Add(pair.Value); }
    }

    public void OnAfterDeserialize()
    {
        dict.Clear();
        for (int i = 0; i < keys.Count; i++) dict[keys[i]] = values[i];
    }
}

public class BenchmarkResult
{
    public string Label;
    public List<double> Times = new List<double>();
    public List<long> Allocations = new List<long>();

    public double AvgTime => Times.Average();
    public double MedianTime => GetMedian(Times);
    public double StdDevTime => GetStdDev(Times);
    public long AvgAlloc => (long)Allocations.Average();
    public long MedianAlloc => (long)GetMedian(Allocations.Select(x => (double)x).ToList());

    private double GetMedian(List<double> values)
    {
        var sorted = values.OrderBy(x => x).ToList();
        int mid = sorted.Count / 2;
        return sorted.Count % 2 == 0 ? (sorted[mid - 1] + sorted[mid]) / 2.0 : sorted[mid];
    }

    private double GetStdDev(List<double> values)
    {
        double avg = values.Average();
        double sumSquares = values.Sum(x => Math.Pow(x - avg, 2));
        return Math.Sqrt(sumSquares / values.Count);
    }

    public override string ToString()
    {
        return $"<b>{Label}</b>\n" +
               $"- 평균 시간: {AvgTime:F4}ms (중앙값: {MedianTime:F4}ms, 표준편차: {StdDevTime:F4}ms)\n" +
               $"- 평균 할당: {AvgAlloc / 1024.0:F2} KB (중앙값: {MedianAlloc / 1024.0:F2} KB)\n" +
               $"- 측정 횟수: {Times.Count}회";
    }
}

public class ImprovedJsonBenchmark : MonoBehaviour
{
    [SerializeField] private int ItemsCount = 10000;
    [SerializeField] private int WarmupIterations = 10;
    [SerializeField] private int MeasureIterations = 100;
    [SerializeField] private int TestRuns = 5; // 여러 번 반복 측정

    private Dictionary<string, ItemData> sourceDict;

    void Start()
    {
        PrepareData();

        // 에디터 경고
        if (Application.isEditor)
        {
            Debug.LogWarning("<color=yellow>⚠️ Unity 에디터에서 실행 중입니다. 정확한 측정을 위해 빌드 버전에서 테스트하세요.</color>");
        }

        RunBenchmark();
    }

    void PrepareData()
    {
        sourceDict = new Dictionary<string, ItemData>();
        for (int i = 0; i < ItemsCount; i++)
        {
            sourceDict.Add($"Key_{i}", new ItemData { id = i, name = $"Hero_{i}", power = i * 10f });
        }
        Debug.Log($"테스트 데이터 준비 완료: {ItemsCount}개 아이템");
    }

    void RunBenchmark()
    {
        Debug.Log($"\n<b>===== 벤치마크 시작 =====</b>");
        Debug.Log($"아이템: {ItemsCount}개 | 워밍업: {WarmupIterations}회 | 측정: {MeasureIterations}회 | 반복: {TestRuns}회\n");

        var result1 = MeasureWithStats("JsonUtility (Wrapper)", () =>
        {
            var wrapper = new DictWrapper<string, ItemData> { dict = sourceDict };
            string json = JsonUtility.ToJson(wrapper);
            var deserialized = JsonUtility.FromJson<DictWrapper<string, ItemData>>(json);
            var result = deserialized.dict;
        });

        var result2 = MeasureWithStats("Newtonsoft.Json", () =>
        {
            string json = JsonConvert.SerializeObject(sourceDict);
            var result = JsonConvert.DeserializeObject<Dictionary<string, ItemData>>(json);
        });

        Debug.Log(result1);
        Debug.Log(result2);

        // 비교 요약
        Debug.Log($"\n<b>===== 성능 비교 =====</b>");
        Debug.Log($"<color=cyan>속도:</color> JsonUtility가 {result2.AvgTime / result1.AvgTime:F2}배 빠름");
        Debug.Log($"<color=cyan>메모리:</color> JsonUtility가 {(result2.AvgAlloc - result1.AvgAlloc) / 1024.0:F2} KB 적게 사용");
    }

    BenchmarkResult MeasureWithStats(string label, Action action)
    {
        var result = new BenchmarkResult { Label = label };

        // 워밍업
        Debug.Log($"[{label}] 워밍업 중...");
        for (int i = 0; i < WarmupIterations; i++)
        {
            action.Invoke();
        }

        // GC 정리
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // 실제 측정 (여러 번 반복)
        Debug.Log($"[{label}] 측정 중...");
        for (int run = 0; run < TestRuns; run++)
        {
            long startMem = GC.GetTotalMemory(true);
            Stopwatch sw = Stopwatch.StartNew();

            for (int i = 0; i < MeasureIterations; i++)
            {
                action.Invoke();
            }

            sw.Stop();

            // 강제 GC로 할당된 메모리 측정
            GC.Collect();
            GC.WaitForPendingFinalizers();
            long endMem = GC.GetTotalMemory(true);

            result.Times.Add(sw.Elapsed.TotalMilliseconds / MeasureIterations);
            result.Allocations.Add(Math.Max(0, endMem - startMem) / MeasureIterations);
        }

        return result;
    }
}