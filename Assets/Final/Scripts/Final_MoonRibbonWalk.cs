// 달빛 리본 산책로: Final_CatmullRomPath 곡선을 따라 바닥에 깔리는 빛나는 띠 메시
// 곡선의 접선(T)과 위쪽(Y)의 외적으로 옆 방향을 구해 좌우로 width/2씩 벌린 정점 두 줄을 만든다.
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_MoonRibbonWalk : MonoBehaviour
{
    public Final_CatmullRomPath path;
    public float width = 0.55f;
    public float lift = 0.03f;                  // 바닥에서 살짝 띄움 (Z-fighting 방지)
    [Range(16, 600)] public int segments = 240;
    public float sway = 0.06f;                  // 리본 폭이 물결처럼 바뀌는 정도

    Mesh mesh;

    void OnEnable() { Rebuild(); }
    void Update() { if (!Application.isPlaying) Rebuild(); }
    void OnDestroy()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
    }

    public void Rebuild()
    {
        if (path == null) return;
        path.Rebuild();
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float len = Mathf.Max(path.TotalLength, 0.01f);
        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            Vector3 p = path.Evaluate(u);
            Vector3 t = path.Tangent(u); t.y = 0f; t = t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, t).normalized;          // 곡선의 오른쪽
            float w = width * 0.5f * (1f + sway * Mathf.Sin(u * len * 2.3f));
            Vector3 c = transform.InverseTransformPoint(p + Vector3.up * lift);
            Vector3 s = transform.InverseTransformVector(side * w);
            v.Add(c - s); v.Add(c + s);
            uv.Add(new Vector2(0f, u * len)); uv.Add(new Vector2(1f, u * len));   // v는 미터 단위 거리
            if (i > 0)
            {
                int a = (i - 1) * 2;
                tri.Add(a); tri.Add(a + 2); tri.Add(a + 1);
                tri.Add(a + 1); tri.Add(a + 2); tri.Add(a + 3);
            }
        }
        if (mesh == null) { mesh = new Mesh { name = "Final_MoonRibbon (code)" }; mesh.hideFlags = HideFlags.DontSave; }
        mesh.Clear();
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
