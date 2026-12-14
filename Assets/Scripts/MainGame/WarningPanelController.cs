using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

public class WarningPanelController : MonoBehaviour
{
    [Header("Panels")] // 연결 필요
    [SerializeField] private GameObject warningPanel;
    [SerializeField] private GameObject warningImage1;
    [SerializeField] private GameObject warningImage2;
    [SerializeField] private float warningFadeDuration = 2.0f; // 페이드 전환 시간 (천천히)
    [SerializeField] private float warningDisplayDuration = 3.0f; // 각 이미지가 보이는 시간 (천천히) 

    [Header("남은 칸 수 안내")] // 연결 필요, noticeImage는 WarningPanel 자식으로
    [SerializeField] private Image noticeImage;
    [SerializeField] private NoticeStep[] noticeSteps =
    {
        new NoticeStep { threshold = 20 },
        new NoticeStep { threshold = 10 },
    };
    [SerializeField] private float noticePopDuration = 0.2f;     // 커지면서 나타나는 시간
    [SerializeField] private float noticeDisplayDuration = 1.5f; // 떠 있는 시간
    [SerializeField] private float noticeFadeDuration = 0.4f;    // 사라지는 시간
    [SerializeField] private float noticePopStartScale = 0.8f;

    [System.Serializable]
    private class NoticeStep
    {
        [Tooltip("남은 칸 수가 이 값 이하로 내려가는 순간 표시")]
        public int threshold;
        public Sprite sprite;
    }

    private enum PanelMode { None, Notice, Warning }

    private Sequence _warningAnimationSequence; // 경고 패널 애니메이션 시퀀스
    private Sequence _noticeSequence;
    private PanelMode _mode = PanelMode.None;
    private Image _panelBackground; // WarningPanel의 어두운 배경 (안내 때는 끔)
    private int _lastRemaining = -1;

    private void Awake()
    {
        if (warningPanel != null) _panelBackground = warningPanel.GetComponent<Image>();
        if (noticeImage != null) noticeImage.raycastTarget = false; // 뒤쪽 터치 막지 않도록

        // 프리팹에 패널이 켜진 채 저장돼 있어도 스테이지 시작은 항상 꺼진 상태로
        CloseWarningPanel();
    }

    private void OnEnable()
    {
        // 다시 켜질 때는 현재 값만 기억하고 안내는 띄우지 않음
        _lastRemaining = GetRemaining();
        HideIfIdle();
    }

    private void LateUpdate()
    {
        HideIfIdle();

        int remaining = GetRemaining();
        if (remaining < 0) return;

        if (_lastRemaining >= 0 && remaining < _lastRemaining)
        {
            NoticeStep crossed = FindCrossedStep(_lastRemaining, remaining);
            if (crossed != null) ShowNotice(crossed);
        }

        _lastRemaining = remaining;
    }

    // 안내/경고를 띄운 적이 없는데 패널이 켜져 있으면 바로 끔
    private void HideIfIdle()
    {
        if (_mode != PanelMode.None) return;
        if (warningPanel == null || !warningPanel.activeSelf) return;

        Debug.LogWarning("[WarningPanelController] 띄운 적 없는 경고 패널이 켜져 있어서 끔");
        CloseWarningPanel();
    }

    private void Start()
    {
        // GameSceneManager의 이벤트에 구독
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.OnGameChanged += OnGameChanged;
        }

        // ItemQueueManager의 경고 이벤트에 구독
        if (ItemQueueManager.Instance != null)
        {
            ItemQueueManager.Instance.OnWarningThresholdReached += OnWarningThresholdReached;
        }

    }

    private void OnDestroy()
    {
        StopWarningAnimation();
        KillNoticeSequence();

        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.OnGameChanged -= OnGameChanged;
        }

        // ItemQueueManager 이벤트 구독 해제
        if (ItemQueueManager.Instance != null)
        {
            ItemQueueManager.Instance.OnWarningThresholdReached -= OnWarningThresholdReached;
        }
    }


    /// 아이템 큐에 아이템 49개 쌓이면 경고 패널 표시
    private void OnWarningThresholdReached()
    {
        if (warningPanel == null) return;

        // 안내가 떠 있었으면 정리하고 경고로 전환
        HideNoticeImage();
        _mode = PanelMode.Warning;
        SetPanelBackground(true);

        warningPanel.SetActive(true);
        StartWarningAnimation();
    }

    /// 남은 칸 수 안내 상자 표시 (같은 WarningPanel을 배경 없이 사용)
    private void ShowNotice(NoticeStep step)
    {
        if (warningPanel == null || noticeImage == null) return;
        if (_mode == PanelMode.Warning) return; // 49개 경고가 우선

        KillNoticeSequence();
        _mode = PanelMode.Notice;

        // 배경, 경고 이미지는 숨기고 안내 이미지만
        SetPanelBackground(false);
        warningImage1?.SetActive(false);
        warningImage2?.SetActive(false);
        warningPanel.SetActive(true);

        if (step.sprite != null) noticeImage.sprite = step.sprite;

        Transform target = noticeImage.transform;
        noticeImage.gameObject.SetActive(true);
        target.localScale = Vector3.one * noticePopStartScale;
        SetNoticeAlpha(0f);

        _noticeSequence = DOTween.Sequence();
        _noticeSequence
            .Append(target.DOScale(1f, noticePopDuration).SetEase(Ease.OutBack))
            .Join(noticeImage.DOFade(1f, noticePopDuration))
            .AppendInterval(noticeDisplayDuration)
            .Append(noticeImage.DOFade(0f, noticeFadeDuration))
            .OnComplete(EndNotice);
    }

    private void EndNotice()
    {
        HideNoticeImage();
        if (_mode != PanelMode.Notice) return;

        _mode = PanelMode.None;
        warningPanel?.SetActive(false);
        SetPanelBackground(true);
        warningImage1?.SetActive(true);
        warningImage2?.SetActive(true);
    }

    private void HideNoticeImage()
    {
        KillNoticeSequence();
        if (noticeImage == null) return;

        noticeImage.transform.localScale = Vector3.one;
        SetNoticeAlpha(1f);
        noticeImage.gameObject.SetActive(false);
    }

    private void KillNoticeSequence()
    {
        if (_noticeSequence == null) return;
        _noticeSequence.Kill();
        _noticeSequence = null;
    }

    private void SetNoticeAlpha(float alpha)
    {
        Color c = noticeImage.color;
        c.a = alpha;
        noticeImage.color = c;
    }

    private void SetPanelBackground(bool visible)
    {
        if (_panelBackground != null) _panelBackground.enabled = visible;
    }

    private static int GetRemaining()
    {
        return ItemQueueManager.Instance != null ? ItemQueueManager.Instance.RemainingCapacity : -1;
    }

    // before -> after 사이에 넘어간 단계 중 threshold가 가장 작은 것
    private NoticeStep FindCrossedStep(int before, int after)
    {
        NoticeStep result = null;
        foreach (var step in noticeSteps)
        {
            if (step == null) continue;
            bool crossed = before > step.threshold && after <= step.threshold;
            if (crossed && (result == null || step.threshold < result.threshold))
                result = step;
        }
        return result;
    }

    // 경고 패널 이미지 반복 깜빡임 (DOTween 사용, 천천히)
    private void StartWarningAnimation()
    {
        StopWarningAnimation();

        if (warningImage1 == null || warningImage2 == null) return;

        // 각 GameObject에서 Image 컴포넌트 가져오기
        Image image1 = warningImage1.GetComponent<Image>();
        Image image2 = warningImage2.GetComponent<Image>();

        if (image1 == null || image2 == null) return;

        // 초기 상태 설정: image1 보이기, image2 숨기기
        image1.color = new Color(1f, 1f, 1f, 1f);
        image2.color = new Color(1f, 1f, 1f, 0f);

        // 두 GameObject 모두 활성화 (alpha로만 제어)
        warningImage1.SetActive(true);
        warningImage2.SetActive(true);

        // DOTween 시퀀스로 천천히 깜빡임
        _warningAnimationSequence = DOTween.Sequence();

        // image1이 보이는 상태에서 시작
        _warningAnimationSequence
            .Append(image1.DOFade(0f, warningFadeDuration)) // image1 천천히 페이드아웃
            .AppendInterval(warningDisplayDuration) // 딜레이
            .Append(image2.DOFade(1f, warningFadeDuration)) // image2 천천히 페이드인
            .AppendInterval(warningDisplayDuration) // image2 보이는 시간
            .Append(image2.DOFade(0f, warningFadeDuration)) // image2 천천히 페이드아웃
            .AppendInterval(warningDisplayDuration) // 딜레이
            .Append(image1.DOFade(1f, warningFadeDuration)) // image1 천천히 페이드인
            .AppendInterval(warningDisplayDuration) // image1 보이는 시간
            .SetLoops(-1); // 무한 반복
    }

    // 경고 패널 애니메이션 중지
    private void StopWarningAnimation()
    {
        // DOTween 시퀀스 중지
        if (_warningAnimationSequence != null)
        {
            _warningAnimationSequence.Kill();
            _warningAnimationSequence = null;
        }

        // Image 컴포넌트의 모든 애니메이션 중지 및 초기 상태 복원
        Image image1 = warningImage1?.GetComponent<Image>();

        if (image1 is not null)
        {
            image1.DOKill();
            image1.color = new Color(1f, 1f, 1f, 1f);
        }

        Image image2 = warningImage2?.GetComponent<Image>();

        if (image2 is null) return;

        image2.DOKill();
        image2.color = new Color(1f, 1f, 1f, 0f);
    }

    public void CloseWarningPanel()
    {
        StopWarningAnimation();
        HideNoticeImage();
        _mode = PanelMode.None;
        SetPanelBackground(true);
        warningPanel?.SetActive(false);
    }

    public void OnGameChanged()
    {
        CloseWarningPanel();
    }



}
