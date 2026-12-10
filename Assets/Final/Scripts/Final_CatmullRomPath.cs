// [기말] ⑥ 곡선: 자식 Transform들을 제어점으로 쓰는 Centripetal Catmull-Rom 곡선
// - 제어점을 지나가는 부드러운 곡선 (수업의 Bézier는 제어점을 지나지 않음)
// - alpha = 0.5(centripetal)로 매개변수 간격을 거리의 제곱근으로 잡아, 제어점이 몰린 곳에서 고리(loop)가 생기지 않음
// - 호 길이(arc length) 표를 만들어 Evaluate(u)가 '거리 비율'로 위치를 돌려줌 → 카메라가 일정한 속도로 움직임
// Scene 뷰에서 제어점(노란 공)과 곡선(하늘색 선)이 보이며, 제어점을 옮기면 곡선이 바로 바뀜
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class Final_CatmullRomPath : MonoBehaviour
{
    [Range(0f, 1f)] public float alpha = 0.5f;      // 0: uniform, 0.5: centripetal, 1: chordal
    [Range(4, 64)] public int samplesPerSegment = 24;
    public Color gizmoColor = new Color(0.45f, 0.85f, 1f, 1f);

    readonly List<Vector3> samples = new List<Vector3>();
    readonly List<float> lengths = new List<float>();   // samples[i]까지의 누적 길이
    public float TotalLength { get; private set; }

    public int ControlPointCount => transform.childCount;

    public Vector3 GetControlPoint(int i) => transform.GetChild(i).position;

    // 네 점 p0~p3 사이에서 p1→p2 구간의 점 (Barry-Goldman 피라미드 식)
    static Vector3 CentripetalCR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float s, float a)
    {
        float t0 = 0f;
        float t1 = t0 + Mathf.Max(Mathf.Pow(Vector3.Distance(p0, p1), a), 1e-4f);
        float t2 = t1 + Mathf.Max(Mathf.Pow(Vector3.Distance(p1, p2), a), 1e-4f);
        float t3 = t2 + Mathf.Max(Mathf.Pow(Vector3.Distance(p2, p3), a), 1e-4f);
        float t = Mathf.Lerp(t1, t2, s);
        Vector3 A1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
        Vector3 A2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
        Vector3 A3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
        Vector3 B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2;
        Vector3 B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3;
        return (t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2;
    }

    public void Rebuild()
    {
        samples.Clear(); lengths.Clear(); TotalLength = 0f;
        int n = ControlPointCount;
        if (n < 2) return;
        var p = new List<Vector3>(n + 2);
        for (int i = 0; i < n; i++) p.Add(GetControlPoint(i));
        p.Insert(0, 2f * p[0] - p[1]);                  // 양 끝은 바깥으로 한 점씩 늘려 곡선이 끝 제어점을 지나게 함
        p.Add(2f * p[p.Count - 1] - p[p.Count - 2]);

        for (int seg = 0; seg < n - 1; seg++)
        {
            int count = (seg == n - 2) ? samplesPerSegment + 1 : samplesPerSegment;
            for (int k = 0; k < count; k++)
            {
                Vector3 q = CentripetalCR(p[seg], p[seg + 1], p[seg + 2], p[seg + 3], (float)k / samplesPerSegment, alpha);
                if (samples.Count > 0) TotalLength += Vector3.Distance(samples[samples.Count - 1], q);
                samples.Add(q);
                lengths.Add(TotalLength);
            }
        }
    }

    // u: 0~1 거리 비율 → 곡선 위 위치 (호 길이로 다시 매개변수화)
    public Vector3 Evaluate(float u)
    {
        if (samples.Count == 0) Rebuild();
        if (samples.Count == 0) return transform.position;
        float d = Mathf.Clamp01(u) * TotalLength;
        int lo = 0, hi = lengths.Count - 1;
        while (hi - lo > 1)                              // 이진 탐색
        {
            int mid = (lo + hi) / 2;
            if (lengths[mid] < d) lo = mid; else hi = mid;
        }
        float span = lengths[hi] - lengths[lo];
        float w = span > 1e-6f ? (d - lengths[lo]) / span : 0f;
        return Vector3.Lerp(samples[lo], samples[hi], w);
    }

    public Vector3 Tangent(float u)
    {
        float e = 0.002f;
        Vector3 a = Evaluate(Mathf.Clamp01(u - e)), b = Evaluate(Mathf.Clamp01(u + e));
        Vector3 t = b - a;
        return t.sqrMagnitude > 1e-8f ? t.normalized : transform.forward;
    }

    void OnEnable() { Rebuild(); }

    void Update()
    {
        // 편집 중 제어점을 옮기면 바로 다시 계산 (Play 중에는 고정)
        if (!Application.isPlaying) Rebuild();
    }

    void OnDrawGizmos()
    {
        if (samples.Count == 0) Rebuild();
        Gizmos.color = gizmoColor;
        for (int i = 1; i < samples.Count; i++) Gizmos.DrawLine(samples[i - 1], samples[i]);
        Gizmos.color = new Color(1f, 0.85f, 0.3f, 1f);
        for (int i = 0; i < ControlPointCount; i++) Gizmos.DrawSphere(GetControlPoint(i), 0.12f);
    }
}
