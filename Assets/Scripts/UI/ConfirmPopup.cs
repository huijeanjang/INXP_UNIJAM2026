using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 공용 확인 창 (탈퇴, 데이터 삭제 등)
/// Show()로 문구와 확인 시 실행할 동작을 넘겨서 사용
/// </summary>
public class ConfirmPopup : MonoBehaviour
{
    [Header("UI")] // 연결 필요
    [SerializeField] private GameObject root; // 팝업 전체 (비우면 이 오브젝트)
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private Action _onConfirm;
    private Action _onCancel;

    private GameObject Root => root != null ? root : gameObject;

    private void Awake()
    {
        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirmClicked);
        if (cancelButton != null)
            cancelButton.onClick.AddListener(OnCancelClicked);
    }

    /// <summary>확인/취소 두 버튼 팝업 표시</summary>
    public void Show(string message, Action onConfirm, Action onCancel = null)
    {
        Open(message, onConfirm, onCancel, showCancel: true);
    }

    /// <summary>확인 버튼만 있는 알림 팝업 표시 (실패 안내 등)</summary>
    public void ShowAlert(string message, Action onClose = null)
    {
        Open(message, onClose, null, showCancel: false);
    }

    public void Hide()
    {
        _onConfirm = null;
        _onCancel = null;
        Root.SetActive(false);
    }

    private void Open(string message, Action onConfirm, Action onCancel, bool showCancel)
    {
        _onConfirm = onConfirm;
        _onCancel = onCancel;

        if (messageText != null)
            messageText.text = message;
        if (cancelButton != null)
            cancelButton.gameObject.SetActive(showCancel);

        Root.SetActive(true);
    }

    private void OnConfirmClicked()
    {
        GameManager.Instance?.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        // 콜백 안에서 다시 Show()를 부를 수 있으므로 먼저 닫고 실행
        Action callback = _onConfirm;
        Hide();
        callback?.Invoke();
    }

    private void OnCancelClicked()
    {
        GameManager.Instance?.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        Action callback = _onCancel;
        Hide();
        callback?.Invoke();
    }
}
