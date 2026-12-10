// 초롱 안 불빛이 촛불처럼 살짝 흔들리게 (장식)
using UnityEngine;

[RequireComponent(typeof(Light))]
public class Final_LanternFlicker : MonoBehaviour
{
    public float baseIntensity = 2.2f;
    public float amount = 0.18f;
    public float speed = 2.3f;
    Light lamp;
    float seed;

    void Awake() { lamp = GetComponent<Light>(); seed = Random.value * 10f; }
    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
        lamp.intensity = baseIntensity * (1f + amount * n);
    }
}
