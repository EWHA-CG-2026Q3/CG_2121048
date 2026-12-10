// 이름표를 화면에 그리는 관리자. Play 중 L 키로 켜고 끔.
// - focus가 비어 있으면: 화면 안의 모든 이름표를 물체 위에 그림 (겹치면 아래로 밀어 냄)
// - focus가 있으면(영상 확인 구간의 컷): 그 컷의 이름표만 물체 위에 그리고, 화면 아래에 자막처럼 크게 한 번 더 보여 줌
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Final_NameTagOverlay : MonoBehaviour
{
    public bool visible = true;
    public float maxDistance = 30f;
    public bool showSubtitle = true;
    public Color boxColor = new Color(0.05f, 0.05f, 0.12f, 0.78f);

    [System.NonSerialized] public List<Final_NameTag> focus;

    GUIStyle style, subStyle;
    Texture2D bg;
    readonly List<Rect> placed = new List<Rect>();

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.lKey.wasPressedThisFrame) visible = !visible;
    }

    static Camera RenderingCamera()
    {
        Camera best = null;
        foreach (var c in Camera.allCameras)
            if (c.enabled && c.targetTexture == null && (best == null || c.depth >= best.depth)) best = c;
        return best;
    }

    void EnsureStyles()
    {
        if (style != null) return;
        bg = new Texture2D(1, 1); bg.SetPixel(0, 0, boxColor); bg.Apply();
        style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
        style.normal.background = bg;
        style.normal.textColor = new Color(1f, 0.95f, 0.8f);
        style.padding = new RectOffset(10, 10, 5, 5);
        subStyle = new GUIStyle(style) { fontStyle = FontStyle.Bold };
        subStyle.normal.textColor = Color.white;
        subStyle.padding = new RectOffset(24, 24, 10, 10);
    }

    void OnGUI()
    {
        if (!visible) return;
        Camera cam = RenderingCamera();
        if (cam == null) return;
        EnsureStyles();
        style.fontSize = Mathf.Max(12, Mathf.RoundToInt(Screen.height / 1080f * 22f));
        subStyle.fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height / 1080f * 34f));

        IEnumerable<Final_NameTag> source = focus != null ? (IEnumerable<Final_NameTag>)focus : Final_NameTag.All;
        var list = new List<(float, Final_NameTag, Vector3)>();
        foreach (var tag in source)
        {
            if (tag == null || !tag.isActiveAndEnabled) continue;
            Vector3 w = tag.transform.position + tag.worldOffset;
            Vector3 sp = cam.WorldToScreenPoint(w);
            if (sp.z <= 0.2f || sp.z > maxDistance) continue;
            list.Add((sp.z, tag, sp));
        }
        list.Sort((a, b) => a.Item1.CompareTo(b.Item1));

        placed.Clear();
        foreach (var (_, tag, sp) in list)
        {
            var content = new GUIContent(tag.Text);
            Vector2 size = style.CalcSize(content);
            Rect r = new Rect(sp.x - size.x * 0.5f, Screen.height - sp.y - size.y, size.x, size.y);
            r.x = Mathf.Clamp(r.x, 8f, Screen.width - size.x - 8f);
            r.y = Mathf.Clamp(r.y, 8f, Screen.height * 0.7f);
            for (int guard = 0; guard < 12; guard++)
            {
                bool hit = false;
                foreach (var p in placed) if (p.Overlaps(r)) { r.y = p.yMax + 2f; hit = true; }
                if (!hit) break;
            }
            placed.Add(r);
            GUI.Label(r, content, style);
        }

        // 자막: 이 컷의 채점 항목을 화면 아래 가운데에 크게
        if (focus != null && showSubtitle && focus.Count > 0)
        {
            float y = Screen.height * 0.9f;
            for (int i = focus.Count - 1; i >= 0; i--)
            {
                if (focus[i] == null) continue;
                var c = new GUIContent(focus[i].Text);
                Vector2 s = subStyle.CalcSize(c);
                Rect r = new Rect((Screen.width - s.x) * 0.5f, y - s.y, s.x, s.y);
                GUI.Label(r, c, subStyle);
                y -= s.y + 6f;
            }
        }
    }
}
