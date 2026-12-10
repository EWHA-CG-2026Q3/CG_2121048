// [기말] 코드 메시: 달빛 석탑 (층마다 줄어드는 n각 석탑)
// - 정점, 삼각형 목록, UV를 모두 코드로 만든다.
// - 면마다 정점을 따로 만들어(정점 분할) 모서리가 각지게 보인다.
// - UV는 면마다 그 면의 평면 좌표(미터)로 계산해, 면의 크기가 달라도 돌 텍스처 크기가 같게 보인다.
// - RecalculateNormals + RecalculateTangents로 Normal Map이 제대로 보인다.
// - sides(각 수), tiers(층 수)를 Inspector에서 바꾸면 형태가 바로 바뀐다.
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_MoonStonePagodaMesh : MonoBehaviour
{
    [Header("개수 (Inspector에서 바꾸면 형태가 바뀜)")]
    [Range(3, 12)] public int sides = 6;       // 몇 각형 탑인가
    [Range(1, 7)] public int tiers = 4;        // 몇 층인가

    [Header("크기 (m)")]
    public float baseRadius = 0.9f;            // 1층 몸통 반지름
    public float plinthHeight = 0.22f;         // 받침돌 높이
    public float plinthExtra = 0.25f;          // 받침돌이 몸통보다 넓은 정도
    public float tierHeight = 0.55f;           // 1층 몸통 높이
    [Range(0.5f, 0.95f)] public float shrink = 0.78f;     // 층이 오를수록 줄어드는 비율
    [Range(0.6f, 1f)] public float bodyTaper = 0.9f;      // 몸통 윗면 / 아랫면 반지름
    public float roofOverhang = 0.35f;         // 지붕이 몸통 밖으로 나오는 비율
    public float roofThickness = 0.08f;        // 지붕 가장자리 두께
    public float roofRise = 0.2f;              // 지붕 경사 높이
    public float spireHeight = 0.6f;           // 꼭대기 첨탑 높이

    [Header("UV")]
    public float metersPerTile = 0.6f;         // 텍스처 한 장이 덮는 길이 (m)

    [Header("결과 (읽기 전용)")]
    public int vertexCount;
    public int triangleCount;

    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> tris = new List<int>();
    Mesh mesh;
    bool dirty = true;

    void OnEnable() { dirty = true; Rebuild(); }
    void OnValidate()
    {
        dirty = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => { if (this != null && dirty) Rebuild(); };
#endif
    }
    void Update() { if (dirty) Rebuild(); }

    void OnDestroy()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
    }

    // 반지름 r, 높이 y인 n각형 링의 i번째 꼭짓점 (정면이 평평한 면이 되도록 반 칸 돌림)
    Vector3 Ring(float r, float y, int i)
    {
        float a = (i % sides) * Mathf.PI * 2f / sides + Mathf.PI / sides;
        return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
    }

    // 바깥에서 볼 때 시계 방향으로 놓인 다각형 하나를 '자기만의 정점'으로 추가 (정점 분할)
    void AddFace(params Vector3[] p)
    {
        Vector3 n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;     // 면의 바깥 방향
        Vector3 e = (p[p.Length - 1] - p[0]);                                // 면 위의 가로 축
        if (e.sqrMagnitude < 1e-8f) e = p[2] - p[1];
        e.Normalize();
        Vector3 f = Vector3.Cross(n, e).normalized;                          // 면 위의 세로 축
        if (Vector3.Dot(f, p[1] - p[0]) < 0f) f = -f;
        int start = verts.Count;
        for (int k = 0; k < p.Length; k++)
        {
            Vector3 d = p[k] - p[0];
            verts.Add(p[k]);
            uvs.Add(new Vector2(Vector3.Dot(d, e), Vector3.Dot(d, f)) / metersPerTile);   // 면 평면 좌표 → UV
        }
        for (int k = 1; k < p.Length - 1; k++)           // 부채꼴 삼각형
        {
            tris.Add(start); tris.Add(start + k); tris.Add(start + k + 1);
        }
    }

    // 아래 링(rb, yb)과 위 링(rt, yt) 사이 옆면 n장
    void AddSides(float rb, float yb, float rt, float yt)
    {
        for (int i = 0; i < sides; i++)
            AddFace(Ring(rb, yb, i), Ring(rt, yt, i), Ring(rt, yt, i + 1), Ring(rb, yb, i + 1));
    }

    // 같은 높이 y의 고리 모양 수평면 (facingUp: 위를 향하면 true)
    void AddAnnulus(float rIn, float rOut, float y, bool facingUp)
    {
        for (int i = 0; i < sides; i++)
        {
            if (facingUp) AddFace(Ring(rIn, y, i), Ring(rIn, y, i + 1), Ring(rOut, y, i + 1), Ring(rOut, y, i));
            else          AddFace(Ring(rIn, y, i), Ring(rOut, y, i), Ring(rOut, y, i + 1), Ring(rIn, y, i + 1));
        }
    }

    public void Rebuild()
    {
        dirty = false;
        sides = Mathf.Clamp(sides, 3, 12);
        tiers = Mathf.Clamp(tiers, 1, 7);
        metersPerTile = Mathf.Max(0.05f, metersPerTile);
        verts.Clear(); uvs.Clear(); tris.Clear();

        // 받침돌: 바닥면(아래를 향함) + 옆면 + 윗면 고리
        float rp = baseRadius + plinthExtra;
        var bottom = new Vector3[sides];
        for (int i = 0; i < sides; i++) bottom[i] = Ring(rp, 0f, i);          // 아래에서 보면 i 증가가 시계 방향
        AddFace(bottom);
        AddSides(rp, 0f, rp, plinthHeight);
        AddAnnulus(baseRadius, rp, plinthHeight, true);

        // 층마다: 몸통 → 지붕 아랫면 → 지붕 가장자리 → 지붕 경사면
        float y = plinthHeight;
        float r = baseRadius;
        for (int t = 0; t < tiers; t++)
        {
            float h = tierHeight * Mathf.Pow(shrink, t * 0.5f);
            float rTop = r * bodyTaper;
            float rEave = r * (1f + roofOverhang);
            float rNext = (t == tiers - 1) ? r * 0.28f : r * shrink;
            float yBody = y + h;
            float yEave = yBody + roofThickness;
            float yNext = yEave + roofRise * Mathf.Pow(shrink, t * 0.5f);

            AddSides(r, y, rTop, yBody);                    // 몸통
            AddAnnulus(rTop, rEave, yBody, false);          // 지붕 아랫면
            AddSides(rEave, yBody, rEave, yEave);           // 지붕 가장자리 띠
            AddSides(rEave, yEave, rNext, yNext);           // 지붕 경사면 (다음 층 몸통 아래와 맞닿음)

            y = yNext;
            r = rNext;
        }

        // 첨탑: 마지막 링에서 꼭짓점 하나로 모이는 삼각형 n장
        Vector3 apex = new Vector3(0f, y + spireHeight, 0f);
        for (int i = 0; i < sides; i++)
            AddFace(Ring(r, y, i), apex, Ring(r, y, i + 1));

        if (mesh == null)
        {
            mesh = new Mesh { name = "Final_MoonStonePagoda (code)" };
            mesh.hideFlags = HideFlags.DontSave;
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();      // 면마다 정점을 나눴으므로 면 법선이 그대로 나옴 → 각진 모서리
        mesh.RecalculateTangents();     // Normal Map용 접선
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;

        vertexCount = verts.Count;
        triangleCount = tris.Count / 3;
    }
}
