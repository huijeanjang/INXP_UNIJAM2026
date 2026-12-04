using System;
using UnityEngine;

/// <summary>
/// 일정 간격 안에 N번 연타했는지 판정 (숨김 버튼 등)
/// </summary>
[Serializable]
public class TapCounter
{
    [Tooltip("필요한 연타 횟수")]
    [SerializeField, Min(1)] private int requiredCount = 7;
    [Tooltip("연타 사이 허용 간격(초), 넘기면 횟수 초기화")]
    [SerializeField, Min(0.05f)] private float maxInterval = 0.5f;

    private int _count;
    private float _lastTapTime = float.NegativeInfinity;

    /// <summary>탭 1회 기록 - 연타 횟수를 채운 순간 true (횟수는 다시 0부터)</summary>
    public bool Tap()
    {
        float now = Time.unscaledTime;
        if (now - _lastTapTime > maxInterval)
            _count = 0;

        _lastTapTime = now;
        _count++;

        if (_count < requiredCount)
            return false;

        _count = 0;
        return true;
    }
}
