// [기말] ⑥ 카메라 경로 + 영상 촬영 순서
// 영상 순서 (Play만 누르면 자동, 총 2분)
//   ① 확인 구간 (약 30초): 채점 대상마다 카메라가 가까이 가서 3초씩 비추고, 화면 아래에 이름표 문구를 자막처럼 크게 보여 줌
//   ② 감상 구간 (90초): 이름표를 끄고 Catmull-Rom 곡선 경로를 따라 천천히 한 바퀴
//   이후: 감상 구간 반복
// 곡선 경로: path.Evaluate(u) (호 길이 기준이라 속도가 일정함), 시작과 끝은 SmoothStep으로 가감속
// 시선: 바라볼 대상(lookTargets)과 그 대상으로 넘어가는 지점(lookAt)을 정해 두 대상 사이를 SmoothStep으로 섞음
// 키: V = 영상 순서 처음부터, Space = 멈춤/계속, N = 다음 컷
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class Final_PathCamera : MonoBehaviour
{
    [Serializable]
    public class Shot
    {
        public string note;                       // Inspector에서 알아보기 위한 이름
        public Transform target;                  // 비출 대상 (Renderer 범위의 가운데를 봄)
        public Final_NameTag[] tags;              // 이 컷에서 자막으로 보여 줄 이름표
        public float yaw = 0f;                    // 대상 기준 카메라 방향 (0 = 남쪽에서 북쪽을 봄)
        public float pitch = 18f;                 // 내려다보는 각도
        public float distance = 0f;               // 0이면 대상 크기로 자동 계산
        public bool useFixedPose = false;         // 넓은 컷: 고정 위치에서 lookPoint를 봄
        public Vector3 fixedPosition;
        public Vector3 lookPoint;
    }

    [Header("곡선 경로 (감상 구간)")]
    public Final_CatmullRomPath path;
    public Transform[] lookTargets;
    public float[] lookAt;
    [Range(0f, 10f)] public float rotationDamping = 3f;

    [Header("확인 구간 컷")]
    public Shot[] shots;
    public float shotSeconds = 3f;                // 컷 하나 길이
    public float moveSeconds = 0.7f;              // 컷 사이 이동 시간
    public float orbitDegrees = 14f;              // 컷 동안 대상 둘레를 도는 각도

    [Header("영상 순서")]
    public bool videoSequenceOnStart = true;
    public float showcaseDuration = 90f;

    [Header("영상 순서를 끈 경우")]
    public float duration = 58f;
    public bool playOnStart = true;
    public bool loop = true;

    // 이전 버전 호환 (쓰지 않음)
    [HideInInspector] public float checkDuration = 30f;
    [HideInInspector] public bool showPhaseHint = false;

    Final_NameTagOverlay overlay;
    float time;
    bool playing;
    int phase;                                    // 0 = 확인(컷), 1 = 감상(경로), -1 = 경로만
    int shotIndex;
    Vector3 fromPos; Quaternion fromRot;

    void Start()
    {
        overlay = FindAnyObjectByType<Final_NameTagOverlay>();
        if (path != null) path.Rebuild();
        if (videoSequenceOnStart) BeginSequence();
        else { phase = -1; playing = playOnStart; time = 0f; ApplyPath(true); }
    }

    public void BeginSequence()
    {
        playing = true;
        if (shots != null && shots.Length > 0) StartShot(0, true);
        else StartShowcase();
    }

    void StartShot(int i, bool snap)
    {
        phase = 0; shotIndex = i; time = 0f;
        fromPos = transform.position; fromRot = transform.rotation;
        if (snap) { ShotPose(shots[i], 0f, out fromPos, out fromRot); transform.SetPositionAndRotation(fromPos, fromRot); }
        if (overlay != null)
        {
            overlay.visible = true;
            overlay.focus = new List<Final_NameTag>(shots[i].tags ?? new Final_NameTag[0]);
        }
    }

    void StartShowcase()
    {
        phase = 1; time = 0f;
        if (overlay != null) { overlay.visible = false; overlay.focus = null; }
        ApplyPath(true);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && GetComponent<Camera>().enabled)
        {
            if (kb.vKey.wasPressedThisFrame) BeginSequence();
            if (kb.spaceKey.wasPressedThisFrame) playing = !playing;
            if (kb.nKey.wasPressedThisFrame && phase == 0) NextShot();
        }
        if (!playing) return;
        time += Time.deltaTime;

        if (phase == 0)
        {
            Shot s = shots[shotIndex];
            float move = Mathf.Min(moveSeconds, shotSeconds * 0.5f);
            ShotPose(s, Mathf.Clamp01(time / shotSeconds), out Vector3 p, out Quaternion r);
            float w = shotIndex == 0 ? 1f : Mathf.SmoothStep(0f, 1f, time / move);    // 컷 사이를 부드럽게 이동
            transform.SetPositionAndRotation(Vector3.Lerp(fromPos, p, w), Quaternion.Slerp(fromRot, r, w));
            if (time >= shotSeconds) NextShot();
            return;
        }

        float dur = phase == 1 ? showcaseDuration : duration;
        if (time >= dur)
        {
            if (phase == 1 || loop) time = 0f;
            else { time = dur; playing = false; }
        }
        ApplyPath(false);
    }

    void NextShot()
    {
        if (shotIndex + 1 < shots.Length) StartShot(shotIndex + 1, false);
        else StartShowcase();
    }

    // 컷의 카메라 자세: 대상 범위의 가운데를 보며, 컷 동안 orbitDegrees만큼 돌고 조금 다가감
    void ShotPose(Shot s, float k, out Vector3 pos, out Quaternion rot)
    {
        if (s.useFixedPose || s.target == null)
        {
            pos = s.fixedPosition + new Vector3(0f, -0.3f * k, 0.6f * k);
            rot = Quaternion.LookRotation((s.lookPoint - pos).normalized, Vector3.up);
            return;
        }
        Bounds b = TargetBounds(s.target);
        float d = s.distance > 0f ? s.distance : Mathf.Clamp(b.extents.magnitude * 2.3f, 1.4f, 9f);
        d *= 1f - 0.08f * k;
        float yaw = s.yaw - orbitDegrees * 0.5f + orbitDegrees * k;
        pos = b.center + Quaternion.Euler(s.pitch, yaw, 0f) * new Vector3(0f, 0f, -d);
        rot = Quaternion.LookRotation((b.center - pos).normalized, Vector3.up);
    }

    static Bounds TargetBounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(false);
        bool has = false; Bounds b = new Bounds(t.position, Vector3.one * 0.5f);
        foreach (var r in rs)
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    float PathProgress(float dur) => dur > 0f ? Mathf.Clamp01(time / dur) : 0f;

    void ApplyPath(bool snap)
    {
        if (path == null) return;
        float u = Mathf.SmoothStep(0f, 1f, PathProgress(phase == 1 ? showcaseDuration : duration));
        Vector3 pos = path.Evaluate(u);
        Vector3 target = LookPoint(u, pos);
        Quaternion want = Quaternion.LookRotation((target - pos).normalized, Vector3.up);
        transform.position = pos;
        transform.rotation = snap ? want : Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-rotationDamping * Time.deltaTime));
    }

    Vector3 LookPoint(float u, Vector3 pos)
    {
        int n = lookTargets != null ? lookTargets.Length : 0;
        if (n == 0 || lookAt == null || lookAt.Length != n) return pos + path.Tangent(u) * 5f;
        if (u <= lookAt[0]) return Pos(0);
        for (int i = 0; i < n - 1; i++)
        {
            if (u < lookAt[i + 1])
            {
                float w = Mathf.SmoothStep(0f, 1f, (u - lookAt[i]) / Mathf.Max(1e-4f, lookAt[i + 1] - lookAt[i]));
                return Vector3.Lerp(Pos(i), Pos(i + 1), w);
            }
        }
        return Pos(n - 1);
    }

    Vector3 Pos(int i) => lookTargets[i] != null ? lookTargets[i].position : transform.position + transform.forward;
}
