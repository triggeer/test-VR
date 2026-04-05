using UnityEngine;

public class VelocityBuffer : MonoBehaviour
{
    [Header("Настройки буфера")]
    [SerializeField] private int bufferSize = 5;

    private Vector3[] _positions;
    private float[]   _timestamps;
    private int       _index;
    private bool      _filled;

    void Awake()
    {
        _positions  = new Vector3[bufferSize];
        _timestamps = new float[bufferSize];
    }

    void Update()
    {
        _positions[_index]  = transform.position;
        _timestamps[_index] = Time.time;
        _index = (_index + 1) % bufferSize;
        if (_index == 0) _filled = true;
    }

    public Vector3 GetWeightedVelocity()
    {
        int count = _filled ? bufferSize : _index;
        if (count < 2) return Vector3.zero;

        Vector3 weighted  = Vector3.zero;
        float   totalW    = 0f;

        for (int i = 1; i < count; i++)
        {
            int cur  = (_index - i     + bufferSize) % bufferSize;
            int prev = (_index - i - 1 + bufferSize) % bufferSize;

            float dt = _timestamps[cur] - _timestamps[prev];
            if (dt <= 0f) continue;

            Vector3 vel    = (_positions[cur] - _positions[prev]) / dt;
            float   weight = (float)(i * i);

            weighted   += vel * weight;
            totalW     += weight;
        }

        return totalW > 0f ? weighted / totalW : Vector3.zero;
    }
}
