using UnityEngine;
using UnityEngine.InputSystem;

// 중간 프로젝트의 카메라 전환(F1~F4)을 기말용으로 옮긴 것.
// 바뀐 점: 프로젝트가 Input System 전용이라 Keyboard.current로 읽고,
//          F5 = ⑥ 곡선 경로 카메라(Final_PathCamera) 모드를 더함. 시작 모드를 Inspector에서 고름.
public class Final_MoonGardenV3ViewModes : MonoBehaviour
{
    public Camera detailCamera;   // F1
    public Camera walkCamera;     // F2 (Player + SceneWalker)
    public Camera wideCamera;     // F3
    public Camera gardenCamera;   // F4
    public Camera pathCamera;     // F5 (기말: 곡선 경로 카메라)
    public MonoBehaviour sceneWalker;
    [Range(1, 5)] public int startMode = 5;

    public int CurrentMode { get; private set; }

    void Start() { SetMode(startMode); }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.f1Key.wasPressedThisFrame) SetMode(1);
        if (kb.f2Key.wasPressedThisFrame) SetMode(2);
        if (kb.f3Key.wasPressedThisFrame) SetMode(3);
        if (kb.f4Key.wasPressedThisFrame) SetMode(4);
        if (kb.f5Key.wasPressedThisFrame) SetMode(5);
    }

    public void SetMode(int mode)
    {
        if (mode == 5 && pathCamera == null) mode = 4;
        CurrentMode = mode;
        SetCamera(detailCamera, mode == 1);
        SetCamera(walkCamera, mode == 2);
        SetCamera(wideCamera, mode == 3);
        SetCamera(gardenCamera, mode == 4);
        SetCamera(pathCamera, mode == 5);
        if (sceneWalker != null) sceneWalker.enabled = (mode == 2);
        if (mode != 2)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void SetCamera(Camera cam, bool active)
    {
        if (cam == null) return;
        cam.enabled = active;
        var audio = cam.GetComponent<AudioListener>();
        if (audio != null) audio.enabled = active;
    }
}
