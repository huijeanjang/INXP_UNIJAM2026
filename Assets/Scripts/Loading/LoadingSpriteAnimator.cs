using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로딩 화면 배경 이미지를 일정 간격으로 번갈아 보여주는 간단한 프레임 애니메이션.
/// - 일시정지(timeScale 0) 상태에서 로딩씬으로 넘어올 수 있으므로 unscaled 시간을 사용한다.
/// </summary>
[RequireComponent(typeof(Image))]
public class LoadingSpriteAnimator : MonoBehaviour
{
    private const float MaxStepPerFrame = 0.05f; // 한 프레임에 반영할 최대 시간(초)

    // 주의: [SerializeField] 필드에 readonly를 붙이면 Unity가 직렬화하지 않아 인스펙터 연결이 사라진다 (IDE 제안 무시)
    [SerializeField] private Image target;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(0.02f)] private float frameInterval = 0.35f; // 프레임 전환 간격(초)

    private int _index;
    private float _timer;

    private void Reset()
    {
        target = GetComponent<Image>();
    }

    private void OnEnable()
    {
        _index = 0;
        _timer = 0f;
        Apply();
    }

    private void Update()
    {
        if (frames == null || frames.Length < 2)
        {
            return;
        }

        _timer += Mathf.Min(Time.unscaledDeltaTime, MaxStepPerFrame);
        if (_timer < frameInterval)
        {
            return;
        }

        _timer = 0f;
        _index = (_index + 1) % frames.Length;
        Apply();
    }

    private void Apply()
    {
        if (target == null || frames == null || frames.Length == 0)
        {
            return;
        }

        target.sprite = frames[_index];
    }
}
