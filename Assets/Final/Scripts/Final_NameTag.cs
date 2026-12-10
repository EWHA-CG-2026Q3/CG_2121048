// 채점용 이름표: [구분] 항목 이름: 내가 만든 것
// Play 중 L 키로 켜고 끔 (Final_NameTagOverlay가 화면에 그림)
using System.Collections.Generic;
using UnityEngine;

public class Final_NameTag : MonoBehaviour
{
    public string category = "기말";          // 중간 또는 기말
    public string itemName = "코드 메시";      // 보고서 점검표의 항목 이름과 같게
    public string madeThing = "달빛 석탑";     // 내가 만든 것
    public Vector3 worldOffset = new Vector3(0f, 1.2f, 0f);

    public static readonly List<Final_NameTag> All = new List<Final_NameTag>();
    public string Text => "[" + category + "] " + itemName + ": " + madeThing;

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
