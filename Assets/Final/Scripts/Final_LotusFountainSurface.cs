// [기말] ⑥ 곡면 메시: 연꽃 분수 (3차 Bézier 단면 곡선을 축 둘레로 돌린 회전 곡면)
// 수업 S23의 Bilinear Patch(네 점을 직선 보간)와 다른 점
//  1) 단면을 3차 Bézier 곡선 B(t) = (1-t)^3 P0 + 3(1-t)^2 t P1 + 3(1-t) t^2 P2 + t^3 P3 로 만들고
//  2) 그 곡선을 Y축 둘레로 돌려 (r cosθ, y, r sinθ) 회전 곡면을 만든 뒤
//  3) 반지름에 꽃잎 함수 f(θ) = 1 + depth·(2|cos(kθ/2)|^p − 1) 를 곱해 가장자리를 k장의 꽃잎으로 물결지게 하고
//  4) Play 중에는 제어점 P2가 시간에 따라 숨 쉬듯 움직여 곡면 전체가 천천히 오므렸다 펴짐
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_LotusFountainSurface : MonoBehaviour
{
    [Header("단면 Bézier 제어점 (x = 반지름, y = 높이)")]
    public Vector2 p0 = new Vector2(0.18f, 0.00f);
    public Vector2 p1 = new Vector2(0.95f, 0.02f);
    public Vector2 p2 = new Vector2(1.20f, 0.30f);
    public Vector2 p3 = new Vector2(1.55f, 0.55f);

    [Header("분할 수")]
    [Range(8, 128)] public int radialSegments = 72;
    [Range(4, 64)] public int profileSegments = 28;

    [Header("꽃잎")]
    [Range(3, 16)] public int petalCount = 8;
    [Range(0f, 0.4f)] public float petalDepth = 0.12f;
    [Range(0.5f, 6f)] public float petalSharpness = 2f;
    public float petalTipLift = 0.12f;           // 꽃잎 끝을 위로 들어 올리는 정도

    [Header("시간에 따라 움직이는 제어점")]
    public bool animate = true;
    public float breatheAmount = 0.06f;          // P2가 움직이는 폭
    public float breatheSpeed = 0.7f;

    Mesh mesh;
    Vector3[] verts;
    Vector2[] uvs;
    int[] tris;
    bool dirty = true;

    void OnEnable() { Rebuild(0f); }
    void OnValidate()
    {
        dirty = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => { if (this != null && dirty) Rebuild(0f); };
#endif
    }
    void OnDestroy()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
    }

    static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
    {
        float s = 1f - t;
        return s * s * s * a + 3f * s * s * t * b + 3f * s * t * t * c + t * t * t * d;
    }

    void Update()
    {
        bool moving = animate && Application.isPlaying;
        if (dirty || moving) Rebuild(moving ? Time.time : 0f);
    }

    public void Rebuild(float time)
    {
        dirty = false;
        int cols = radialSegments + 1, rows = profileSegments + 1;
        int count = cols * rows;
        if (verts == null || verts.Length != count)
        {
            verts = new Vector3[count];
            uvs = new Vector2[count];
            tris = new int[radialSegments * profileSegments * 6];
            int k = 0;
            for (int j = 0; j < profileSegments; j++)
                for (int i = 0; i < radialSegments; i++)
                {
                    int a = j * cols + i, b = a + 1, c = a + cols, d = c + 1;
                    tris[k++] = a; tris[k++] = b; tris[k++] = c;     // 그릇 안쪽(위)을 보는 면 (시계 방향)
                    tris[k++] = b; tris[k++] = d; tris[k++] = c;
                }
            if (mesh != null) mesh.Clear();
        }

        // 시간에 따라 움직이는 제어점 P2 (숨 쉬기)
        Vector2 q2 = p2 + new Vector2(0.6f, 1f) * (breatheAmount * Mathf.Sin(time * breatheSpeed));

        for (int j = 0; j < rows; j++)
        {
            float t = (float)j / profileSegments;
            Vector2 prof = Bezier(p0, p1, q2, p3, t);
            float rimWeight = Mathf.SmoothStep(0.35f, 1f, t);          // 꽃잎은 가장자리 쪽에만
            for (int i = 0; i < cols; i++)
            {
                float u = (float)i / radialSegments;
                float th = u * Mathf.PI * 2f;
                float wave = 2f * Mathf.Pow(Mathf.Abs(Mathf.Cos(petalCount * th * 0.5f)), petalSharpness) - 1f;   // -1~1
                float f = 1f + petalDepth * wave * rimWeight;
                float r = prof.x * f;
                float y = prof.y + petalTipLift * Mathf.Max(0f, wave) * rimWeight * t;
                verts[j * cols + i] = new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);
                uvs[j * cols + i] = new Vector2(u * petalCount, t);                  // 꽃잎마다 텍스처 한 번
            }
        }

        if (mesh == null) { mesh = new Mesh { name = "Final_LotusFountain (code surface)" }; mesh.hideFlags = HideFlags.DontSave; }
        mesh.vertices = verts;
        mesh.uv = uvs;
        if (mesh.triangles.Length != tris.Length) mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDrawGizmosSelected()
    {
        // 단면 제어점을 Scene 뷰에 표시 (θ = 0 방향의 단면)
        Vector2[] c = { p0, p1, p2, p3 };
        Gizmos.color = new Color(1f, 0.8f, 0.3f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 w = transform.TransformPoint(new Vector3(c[i].x, c[i].y, 0f));
            Gizmos.DrawSphere(w, 0.04f);
            if (i > 0) Gizmos.DrawLine(transform.TransformPoint(new Vector3(c[i - 1].x, c[i - 1].y, 0f)), w);
        }
    }
}
