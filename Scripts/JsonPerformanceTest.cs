using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using LederyCore.Utilities.JsonHelper;
using Newtonsoft.Json;
using Debug = UnityEngine.Debug;

public class JsonPerformanceTest : MonoBehaviour
{
    [System.Serializable]
    public class TestData
    {
        public int id;
        public string name;
    }

    [Header("Test Settings")]
    [SerializeField] private int dataCount = 1000;
    [SerializeField] private int iterations = 10;
    [SerializeField] private float testInterval = 2.0f;
    [SerializeField] private int warmupIterations = 3;

    [Header("Output Comparison")]
    [SerializeField] private bool compareOutputs = true;

    void Start()
    {
        StartCoroutine(Co_RunAllTests());
    }

    private IEnumerator Co_RunAllTests()
    {
        Debug.Log($"<color=white><b>[System]</b> 성능 테스트를 시작합니다.</color>");
        Debug.Log($"<color=yellow>⚠️ 참고: JsonUtility와 Newtonsoft는 출력 형식이 다를 수 있습니다.</color>");

        yield return StartCoroutine(Co_RunTestGroup("List", () => CreateListData()));
        yield return new WaitForSeconds(testInterval);

        yield return StartCoroutine(Co_RunTestGroup("Dictionary", () => CreateDictData()));

        Debug.Log("<color=white><b>[System]</b> 모든 성능 테스트가 완료되었습니다.</color>");

        // 결론 출력
        PrintConclusion();
    }

    private IEnumerator Co_RunTestGroup<T>(string groupName, System.Func<T> dataFactory)
    {
        Debug.Log($"<color=cyan>--- [{groupName}] Test Started ({dataCount} items) ---</color>");

        // Warm-up
        Debug.Log($"<color=grey>[{groupName}] Warming up...</color>");
        string warmupJson1 = null;
        string warmupJson2 = null;

        for (int i = 0; i < warmupIterations; i++)
        {
            T warmupData = dataFactory.Invoke();
            warmupJson1 = JsonHelper.Serialize(warmupData);
            warmupJson2 = JsonConvert.SerializeObject(warmupData);
        }

        // 출력 형식 비교
        if (compareOutputs)
        {
            Debug.Log($"<color=white>--- Output Format Comparison ---</color>");
            Debug.Log($"<color=cyan>JsonHelper output (first 300 chars):</color>\n{warmupJson1?.Substring(0, Math.Min(300, warmupJson1.Length))}...");
            Debug.Log($"<color=magenta>Newtonsoft output (first 300 chars):</color>\n{warmupJson2?.Substring(0, Math.Min(300, warmupJson2.Length))}...");
            Debug.Log($"<color=white>JsonHelper length: {warmupJson1?.Length ?? 0}</color>");
            Debug.Log($"<color=white>Newtonsoft length: {warmupJson2?.Length ?? 0}</color>");
        }

        System.GC.Collect();
        System.GC.WaitForPendingFinalizers();
        System.GC.Collect();
        yield return new WaitForSeconds(1f);

        Debug.Log($"<color=green>[{groupName}] Starting measurements...</color>");

        double totalJsonHelperTicks = 0;
        double totalNewtonsoftTicks = 0;

        for (int i = 1; i <= iterations; i++)
        {
            T testData = dataFactory.Invoke();

            // JsonHelper 측정
            var result1 = MeasureTime(() => JsonHelper.Serialize(testData), out long ticks1);
            totalJsonHelperTicks += ticks1;

            yield return null;

            // Newtonsoft 측정
            var result2 = MeasureTime(() => JsonConvert.SerializeObject(testData), out long ticks2);
            totalNewtonsoftTicks += ticks2;

            double ms1 = ticks1 / 10000.0;
            double ms2 = ticks2 / 10000.0;

            Debug.Log($"<b>Iteration {i}:</b> JsonHelper: {ms1:F4}ms | Newtonsoft: {ms2:F4}ms " +
                     $"(Lengths: {result1?.Length ?? 0} vs {result2?.Length ?? 0})");

            yield return new WaitForSeconds(testInterval);
        }

        ReportFinal(groupName, totalJsonHelperTicks, totalNewtonsoftTicks);
    }

    private List<TestData> CreateListData()
    {
        var list = new List<TestData>();
        for (int i = 0; i < dataCount; i++)
            list.Add(new TestData { id = i, name = $"User_{i}" });
        return list;
    }

    private Dictionary<int, TestData> CreateDictData()
    {
        var dict = new Dictionary<int, TestData>();
        for (int i = 0; i < dataCount; i++)
            dict.Add(i, new TestData { id = i, name = $"User_{i}" });
        return dict;
    }

    private T MeasureTime<T>(System.Func<T> func, out long ticks)
    {
        System.GC.Collect();
        System.GC.WaitForPendingFinalizers();

        Stopwatch sw = Stopwatch.StartNew();
        T result = func.Invoke();
        sw.Stop();

        ticks = sw.ElapsedTicks;

        if (result == null)
        {
            Debug.LogError("⚠️ Serialization returned null!");
        }

        return result;
    }

    private void ReportFinal(string groupName, double totalTicksA, double totalTicksB)
    {
        double avgTicksA = totalTicksA / iterations;
        double avgTicksB = totalTicksB / iterations;

        double avgMsA = avgTicksA / 10000.0;
        double avgMsB = avgTicksB / 10000.0;

        // avgMsA가 0에 가까울 때 처리
        double ratio;
        string comparison;

        if (avgMsA < 0.001) // 0.001ms 미만
        {
            ratio = avgMsB / 0.001; // 최소값으로 계산
            comparison = $"JsonHelper is at least {ratio:F0}x faster (too fast to measure accurately)";
        }
        else
        {
            ratio = avgMsB / avgMsA;
            comparison = $"JsonHelper is {ratio:F2}x faster than Newtonsoft";
        }

        string report = $"<color=yellow><b>╔══════════════════════════════════════╗</b></color>\n" +
                        $"<color=yellow><b>║  [{groupName}] Performance Result</b></color>\n" +
                        $"<color=yellow><b>╠══════════════════════════════════════╣</b></color>\n" +
                        $"<color=white>  Iterations: {iterations}</color>\n" +
                        $"<color=cyan>  JsonHelper (JsonUtility):</color>\n" +
                        $"<color=cyan>    └─ {avgMsA:F4}ms ({avgTicksA:F0} ticks)</color>\n" +
                        $"<color=magenta>  Newtonsoft:</color>\n" +
                        $"<color=magenta>    └─ {avgMsB:F4}ms ({avgTicksB:F0} ticks)</color>\n" +
                        $"<color=green>  Result: {comparison}</color>\n" +
                        $"<color=yellow><b>╚══════════════════════════════════════╝</b></color>";

        Debug.Log(report);
    }

    private void PrintConclusion()
    {
        string conclusion = "\n<color=yellow><b>╔════════════════════════════════════════════════╗</b></color>\n" +
                           "<color=yellow><b>║           TEST CONCLUSION                      ║</b></color>\n" +
                           "<color=yellow><b>╠════════════════════════════════════════════════╣</b></color>\n" +
                           "<color=white>  <b>JsonUtility (JsonHelper) 특징:</b></color>\n" +
                           "<color=green>  ✓ 매우 빠른 성능 (네이티브 구현)</color>\n" +
                           "<color=green>  ✓ Unity에 최적화됨</color>\n" +
                           "<color=green>  ✓ 메모리 효율적</color>\n" +
                           "<color=red>  ✗ Dictionary 직접 지원 안 됨</color>\n" +
                           "<color=red>  ✗ 제한된 타입 지원</color>\n" +
                           "<color=red>  ✗ 커스터마이징 어려움</color>\n\n" +
                           "<color=white>  <b>Newtonsoft 특징:</b></color>\n" +
                           "<color=green>  ✓ 모든 타입 지원</color>\n" +
                           "<color=green>  ✓ 강력한 커스터마이징</color>\n" +
                           "<color=green>  ✓ 표준 JSON 호환성</color>\n" +
                           "<color=red>  ✗ 상대적으로 느림</color>\n" +
                           "<color=red>  ✗ Reflection 사용으로 오버헤드</color>\n\n" +
                           "<color=cyan>  <b>추천 사용 시나리오:</b></color>\n" +
                           "<color=white>  • 단순 데이터 → JsonUtility</color>\n" +
                           "<color=white>  • 복잡한 구조/호환성 필요 → Newtonsoft</color>\n" +
                           "<color=yellow><b>╚════════════════════════════════════════════════╝</b></color>";

        Debug.Log(conclusion);
    }
}