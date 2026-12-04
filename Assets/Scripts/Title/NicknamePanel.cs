using System;
using UnityEngine;
using TMPro;

/// <summary>
/// 닉네임 입력 창 (최초 등록 / 변경) 로직
/// UI 참조는 TitleManager 인스펙터에 연결된 것을 넘겨받아 사용
/// </summary>
public class NicknamePanel
{
    private const int MaxNicknameLength = 20; // 뒤끝 닉네임 최대 길이

    private readonly GameObject _panel;
    private readonly TMP_InputField _input;
    private readonly GameObject _closeButton; // 변경할 때만 표시, 최초 등록 땐 숨김
    private readonly Action<string> _showAlert;

    public NicknamePanel(GameObject panel, TMP_InputField input, GameObject closeButton, Action<string> showAlert)
    {
        _panel = panel;
        _input = input;
        _closeButton = closeButton;
        _showAlert = showAlert;
    }

    public void Open()
    {
        if (_panel == null)
        {
            Debug.LogWarning("NicknamePanel: writeNamePanel이 인스펙터에 연결되지 않았습니다.");
            return;
        }

        string existingNickname = BackendLogin.GetBackendNickname();

        // 최초 등록(닉네임 없음)일 땐 닫기 버튼을 숨겨 닉네임 없이 넘어가지 못하게 함
        if (_closeButton != null)
            _closeButton.SetActive(!string.IsNullOrEmpty(existingNickname));

        _panel.SetActive(true);

        if (_input != null)
        {
            _input.text = existingNickname;
            _input.Select();
            _input.ActivateInputField();
        }
    }

    public void Close()
    {
        if (_panel != null)
            _panel.SetActive(false);
    }

    /// <summary>닫기 버튼 - 최초 등록 중이면 닫지 않고 false</summary>
    public bool TryClose()
    {
        if (!BackendLogin.HasBackendNickname())
            return false;

        Close();
        return true;
    }

    /// <summary>
    /// 입력한 닉네임을 뒤끝에 반영, 실패 시 안내 팝업 표시
    /// 기존 닉네임과 같으면 서버 요청 없이 성공 처리 (뒤끝은 같은 닉네임도 중복으로 거절함)
    /// </summary>
    /// <param name="isFirstRegistration">기존 닉네임이 없던 최초 등록이었는지</param>
    public bool TryApply(out bool isFirstRegistration)
    {
        string currentNickname = BackendLogin.GetBackendNickname();
        isFirstRegistration = string.IsNullOrEmpty(currentNickname);

        if (!BackendLogin.IsLoggedIn())
        {
            Debug.LogWarning("NicknamePanel: 로그인 후 닉네임을 변경할 수 있습니다.");
            return false;
        }

        string nickname = _input == null || _input.text == null ? string.Empty : _input.text.Trim();
        if (string.IsNullOrEmpty(nickname))
        {
            _showAlert?.Invoke(TitleMessages.NicknameEmpty);
            return false;
        }

        if (nickname.Length > MaxNicknameLength)
        {
            _showAlert?.Invoke(TitleMessages.NicknameTooLong);
            return false;
        }

        if (nickname == currentNickname)
            return true;

        var bro = BackendLogin.Instance.UpdateNickname(nickname);
        if (!bro.IsSuccess())
        {
            _showAlert?.Invoke(GetFailMessage(bro.GetStatusCode()));
            return false;
        }

        GameManager.Instance.GameData.playerName = nickname;
        SaveLoadManager.Instance?.SaveGame();
        return true;
    }

    // 뒤끝 응답 코드별 안내 문구 (409: 중복, 400: 형식 오류)
    private static string GetFailMessage(string statusCode)
    {
        switch (statusCode)
        {
            case "409": return TitleMessages.NicknameDuplicated;
            case "400": return TitleMessages.NicknameInvalid;
            default: return TitleMessages.NicknameFail;
        }
    }
}
