using System.Collections;
using UnityEngine;
using TMPro;
using System.Linq;
using BackEnd;

public class TitleManager : MonoBehaviour
{

    [Header("로그인 시 닉네임 패널 띄우기")]
    [SerializeField] private bool forceShowWriteNamePanelOnLogin;

    [Header("Panels")] // 연결 필요
    [SerializeField] private GameObject settingPanel;
    [SerializeField] private GameObject dashboardPanel;
    [SerializeField] private GameObject writeNamePanel;
    [SerializeField] private TMP_InputField inputName;
    [SerializeField] private ConfirmPopup confirmPopup;

    [Header("탈퇴 문구")]
    [SerializeField, TextArea] private string withdrawConfirmMessage = "정말 탈퇴하시겠어요?\n모든 플레이 기록과 랭킹이 삭제되며 되돌릴 수 없어요";
    [SerializeField, TextArea] private string withdrawFailMessage = "탈퇴에 실패했어요\n잠시 후 다시 시도해주세요";

    [Header("Title flow")]
    public GameObject mainButtons;
    public GameObject loginButtons;

    [Header("Text")]
    public TextMeshProUGUI dashboardText;


    [Header("Scene Names")]
    [SerializeField] private string lobbySceneName = "LobbyScene";
    [SerializeField] private string CutSceneName = "CutScene";

    [SerializeField, Min(1)] private int testLoginTapCount = 7;
    [SerializeField, Min(0.05f)] private float testLoginTapInterval = 0.5f;

    [Header("자동 로그인")]
    [Tooltip("타임아웃 시간")]
    [SerializeField, Min(0f)] private float backendInitTimeout = 5f;

    private int _testLoginTapCounter;
    private float _lastTestLoginTapTime = float.NegativeInfinity;

    // 구글 로그인 콜백은 메인 스레드가 아닐 수 있으므로 토큰만 받아두고 Update에서 처리
    private volatile string _pendingGoogleToken;

    private void Update()
    {
        string googleToken = _pendingGoogleToken;
        if (googleToken != null)
        {
            _pendingGoogleToken = null;
            if (BackendLogin.Instance.GoogleFederationLogin(googleToken))
                OnLoginSucceeded();
        }
    }

    private void Start()
    {
        settingPanel.SetActive(false);
        if (writeNamePanel != null)
            writeNamePanel.SetActive(false);
        GameManager.Instance.soundManager.PlayBGM(SoundManager.BGM.Title);
        GameManager.Instance.currentStageNum = -1; // 타이틀 진입 시 스테이지 번호 초기화

        StartCoroutine(CoApplyInitialTitleUi());
    }

    private IEnumerator CoApplyInitialTitleUi()
    {
        // 자동 로그인 확인 중에는 로그인/메인 버튼 모두 숨김 
        SetTitleButtonsVisible(main: false, login: false);
        yield return null;

        // 타임아웃 시간 동안 대기
        float waitUntil = Time.realtimeSinceStartup + backendInitTimeout;
        while (!Backend.IsInitialized && Time.realtimeSinceStartup < waitUntil)
            yield return null;

        if (BackendLogin.IsLoggedIn())
        {
            // 로비 등에서 타이틀로 돌아온 경우: 이미 로그인 상태
            ApplyLoggedInFlow();
            yield break;
        }

        if (Backend.IsInitialized)
        {
            yield return null; // 화면을 먼저 그린 뒤 동기 호출
            if (BackendLogin.Instance.TryAutoLogin())
            {
                OnLoginSucceeded(); // 자동 로그인 성공 → 게임 시작 버튼(또는 닉네임 등록)
                yield break;
            }
        }

        ShowLoginButtons(); // 자동 로그인 불가 → 로그인 버튼
    }

    /// <summary>모든 로그인(구글/테스트/자동) 성공 후 공통 처리</summary>
    private void OnLoginSucceeded()
    {
        BackendGameData.Instance.EnsureUserDataForCurrentUser();
        ApplyLoggedInFlow();
    }

    /// <summary>로그인된 상태의 타이틀 UI: 닉네임이 없으면 닉네임 등록, 있으면 게임 시작 버튼</summary>
    private void ApplyLoggedInFlow()
    {
        if (ShouldShowWriteNamePanelAfterLogin())
        {
            SetTitleButtonsVisible(main: false, login: false);
            OpenWriteNamePanel();
            return;
        }

        ApplyTitleUiLoggedIn();
    }

    private void ShowLoginButtons()
    {
        CloseWriteNamePanel();
        SetTitleButtonsVisible(main: false, login: true);
    }

    private void SetTitleButtonsVisible(bool main, bool login)
    {
        if (mainButtons != null)
            mainButtons.SetActive(main);
        if (loginButtons != null)
            loginButtons.SetActive(login);
    }

    private void OpenWriteNamePanel()
    {
        if (writeNamePanel == null)
        {
            Debug.LogWarning("TitleManager: writeNamePanel이 인스펙터에 연결되지 않았습니다.");
            return;
        }

        writeNamePanel.SetActive(true);
        if (inputName != null)
        {
            string existingNickname = BackendLogin.IsLoggedIn()
                ? BackendLogin.GetBackendNickname()
                : string.Empty;
            inputName.text = string.IsNullOrEmpty(existingNickname) ? string.Empty : existingNickname;
            inputName.Select();
            inputName.ActivateInputField();
        }
    }

    private void CloseWriteNamePanel()
    {
        if (writeNamePanel != null)
            writeNamePanel.SetActive(false);
    }

    /// <summary>닉네임 변경 버튼 — 패널을 엽니다. 기존 닉네임이 있으면 입력란에 표시합니다.</summary>
    public void OnChangeNicknameButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        if (!BackendLogin.IsLoggedIn())
        {
            Debug.LogWarning("TitleManager: 로그인 후 닉네임을 변경할 수 있습니다.");
            return;
        }

        OpenWriteNamePanel();
    }

    /// <summary>닉네임 패널 닫기 버튼 — 변경 없이 패널만 닫습니다.</summary>
    public void OnCloseWriteNamePanelButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        CloseWriteNamePanel();
    }

    private bool TryApplyNicknameInput()
    {
        if (!BackendLogin.IsLoggedIn())
        {
            Debug.LogWarning("TitleManager: 로그인 후 닉네임을 변경할 수 있습니다.");
            return false;
        }

        string nickname = inputName.text == null ? string.Empty : inputName.text.Trim();
        if (string.IsNullOrEmpty(nickname))
            return false;

        var bro = BackendLogin.Instance.UpdateNickname(nickname);
        if (!bro.IsSuccess())
            return false;

        GameManager.Instance.GameData.playerName = nickname;
        SaveLoadManager.Instance?.SaveGame();
        return true;
    }

    public void OnStartGameButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        if (GameManager.Instance.GameData.stageHighScore[0] != -1) // 최초 플레이 감지
        {
            StartGame();
        }
        else
        {
            // 최초 플레이 인트로 컷씬 재생
            GameManager.Instance.nextSceneAfterCutscene = lobbySceneName; // 컷씬 이후 로비로 이동
            SceneLoader.Load(CutSceneName); // 컷씬 씬으로 이동
        }
    }
    /// <summary>
    /// 게임 시작
    /// </summary>
    private void StartGame()
    {
        SceneLoader.Load(lobbySceneName);
    }

    public void OnSettingButton() // 설정 버튼 클릭
    {

        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        settingPanel.SetActive(true);
    }

    public void OnCloseSettingButton() // 설정 닫기 버튼 클릭
    {

        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        settingPanel.SetActive(false);
    }
    public void OnDashboardButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        if (dashboardPanel == null)
        {
            Debug.LogWarning("TitleManager: dashboardPanel이 인스펙터에 할당되지 않았습니다. 대시보드 패널 오브젝트를 연결해주세요.");
            return;
        }
        dashboardPanel.SetActive(true);
    }

    /// <summary>
    /// 로컬 highScores로 대시보드 텍스트를 채웁니다.
    /// </summary>
    private void ShowLocalDashboard()
    {
        if (dashboardPanel == null || dashboardText == null) return;

        if (GameManager.Instance.highScores == null || GameManager.Instance.highScores.Count == 0)
        {
            // 게임 데이터 로드 시도
            SaveLoadManager.Instance.LoadGame();

            // 로드 후에도 비어있는지 다시 확인
            if (GameManager.Instance.highScores == null || GameManager.Instance.highScores.Count == 0)
            {
                dashboardText.text = "\n아직 아무도 플레이하지 않았어요.\t\t\t";
                dashboardPanel.SetActive(true);
                return;
            }
        }
        // highScores를 점수 기준으로 내림차순 정렬
        var sortedScores = GameManager.Instance.highScores
            .OrderByDescending(x => x.Value)
            .ToList();

        // dashboardText에 대입
        string dashboardContent = "";
        int rank = 1;

        foreach (var score in sortedScores)
        {
            int dashLength = 20 - score.Key.Length - score.Value.ToString().Length;
            dashboardContent += rank + ". [ " + score.Key + " ] " + new string('-', dashLength) + " " + score.Value + " 점\n";
            rank++;
        }
        dashboardText.text = dashboardContent.TrimEnd();
    }

    /*public void OnCloseDashboardButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        if (dashboardPanel != null)
            dashboardPanel.SetActive(false);
    }*/
    public void OnQuitButton() // 종료 버튼 클릭
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick); // 버튼 클릭 효과음 재생
        Application.Quit();
    }
    public void OnResetButton() // 리셋 버튼 클릭
    {
        GameManager.Instance.ResetAllData();
    }

    public void OnGoogleLoginButton() //구글 로그인 버튼 클릭
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        TheBackend.ToolKit.GoogleLogin.Android.GoogleLogin(GoogleLoginCallback);
    }

    private void GoogleLoginCallback(bool isSuccess, string errorMessage, string token) // 구글 로그인 콜백
    {
        if (isSuccess == false)
        {
            Debug.LogError(errorMessage);
            return;
        }

        // 실제 뒤끝 로그인은 Update(메인 스레드)에서 처리
        _pendingGoogleToken = token;
    }

    // WriteNamePanel 확인: 닉네임 없으면 등록, 있으면 변경
    public void OnWriteNameConfirmButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        bool hadNickname = BackendLogin.HasBackendNickname();

        if (!TryApplyNicknameInput())
            return;

        if (hadNickname)
            CloseWriteNamePanel();
        else
            ApplyTitleUiLoggedIn();
    }

    // 테스트 로컬 로그인 (숨김 버튼)
    public void OnTestLoginButton()
    {
        float now = Time.unscaledTime;
        if (now - _lastTestLoginTapTime > testLoginTapInterval)
            _testLoginTapCounter = 0;

        _lastTestLoginTapTime = now;
        _testLoginTapCounter++;

        if (_testLoginTapCounter < testLoginTapCount)
            return;

        _testLoginTapCounter = 0;
        TestLogin();
    }

    private void TestLogin()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        if (!BackendLogin.Instance.CustomLogin("user1", "1234"))
            return;

        OnLoginSucceeded();
    }

    /// <summary>
    /// 로그아웃 버튼 (설정창 LogoutButton에 연결됨)
    /// 뒤끝 로그아웃 + 로그인 종류 기록 삭제 → 다음 실행 시 자동 로그인되지 않음
    /// 구글 로그아웃은 결과를 기다리지 않고 UI를 바로 로그인 화면으로 전환
    /// </summary>
    public void SignOutGoogleLogin()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        SignOutGoogleIfNeeded();
        BackendLogin.Instance.Logout();

        ApplyUiAfterLogout();
    }

    /// <summary>탈퇴 버튼 (설정창 WithdrawButton에 연결 필요) - 확인 창을 먼저 띄움</summary>
    public void OnWithdrawButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        if (!BackendLogin.IsLoggedIn())
        {
            Debug.LogWarning("TitleManager: 로그인 상태가 아니라 탈퇴할 수 없음");
            return;
        }

        if (confirmPopup == null)
        {
            Debug.LogWarning("TitleManager: confirmPopup이 인스펙터에 연결되지 않았습니다.");
            return;
        }

        // 테스트 계정(user1)은 탈퇴 막음
        if (BackendLogin.GetSavedLoginType() == BackendLogin.LoginType.Custom)
        {
            Debug.LogWarning("TitleManager: 테스트 계정은 탈퇴 불가");
            confirmPopup.ShowAlert("테스트 계정은 탈퇴할 수 없어요");
            return;
        }

        confirmPopup.Show(withdrawConfirmMessage, WithdrawAccount);
    }

    // 확인 창에서 확인을 눌렀을 때: 뒤끝 탈퇴 → 구글 로그아웃 → 기기 데이터 초기화 → 로그인 화면
    private void WithdrawAccount()
    {
        // 구글 로그아웃 여부 판단에 필요하므로 탈퇴(기록 삭제) 전에 미리 확인
        bool wasGoogleLogin = BackendLogin.GetSavedLoginType() == BackendLogin.LoginType.Google;

        if (!BackendLogin.Instance.WithdrawAccount())
        {
            confirmPopup.ShowAlert(withdrawFailMessage);
            return;
        }

        if (wasGoogleLogin)
            SignOutGoogle();

        GameManager.Instance.ResetAllData();

        ApplyUiAfterLogout();
    }

    // 구글 계정 선택 상태도 해제해야 다음 로그인 때 계정을 다시 고를 수 있음
    private void SignOutGoogleIfNeeded()
    {
        if (BackendLogin.GetSavedLoginType() == BackendLogin.LoginType.Google)
            SignOutGoogle();
    }

    private void SignOutGoogle()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        TheBackend.ToolKit.GoogleLogin.Android.GoogleSignOut(GoogleSignOutCallback);
#endif
    }

    private void GoogleSignOutCallback(bool isSuccess, string error)
    {
        // UI는 이미 전환했으므로 결과만 기록 (메인 스레드가 아닐 수 있어 Unity API 호출 금지)
        if (isSuccess)
            Debug.Log("구글 로그아웃 성공");
        else
            Debug.LogWarning("구글 로그아웃 에러 응답 발생 : " + error);
    }

    private void ApplyUiAfterLogout()
    {
        if (settingPanel != null)
            settingPanel.SetActive(false);
        if (dashboardPanel != null)
            dashboardPanel.SetActive(false);

        ShowLoginButtons();
    }

    private bool ShouldShowWriteNamePanelAfterLogin()
    {
        if (forceShowWriteNamePanelOnLogin)
            return true;
        return !BackendLogin.HasBackendNickname();
    }

    private void SyncLocalPlayerNameFromBackend()
    {
        string nickname = BackendLogin.GetBackendNickname();
        if (string.IsNullOrEmpty(nickname))
            return;

        GameManager.Instance.GameData.playerName = nickname;
        SaveLoadManager.Instance?.SaveGame();
    }

    private void ApplyTitleUiLoggedIn()
    {
        SyncLocalPlayerNameFromBackend();

        if (writeNamePanel != null)
            writeNamePanel.SetActive(false);

        if (mainButtons != null)
            mainButtons.SetActive(true);

        if (loginButtons != null)
            loginButtons.SetActive(false);
    }
}
