using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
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
    [SerializeField] private GameObject writeNameCloseButton; // 닉네임 창 닫기 버튼 (변경할 때만 표시, 최초 등록 땐 숨김)

    [Header("Title flow")]
    public GameObject mainButtons;
    public GameObject loginButtons;

    [Header("Background")] // 연결 필요
    [SerializeField] private Image backgroundImage;          // 타이틀 배경 Image (Img_Background_Main_0)
    [SerializeField] private Sprite defaultBackgroundSprite; // 1. 기본 배경
    [SerializeField] private Sprite clearedBackgroundSprite; // 2. 모든 스테이지 클리어 후 배경

    [Header("Text")]
    public TextMeshProUGUI dashboardText;


    [Header("Scene Names")]
    [SerializeField] private string lobbySceneName = "LobbyScene";
    [SerializeField] private string CutSceneName = "CutScene";

    [Header("숨김 테스트 로그인 (연타)")]
    [SerializeField] private TapCounter testLoginTap = new TapCounter();

    [Header("자동 로그인")]
    [Tooltip("타임아웃 시간")]
    [SerializeField, Min(0f)] private float backendInitTimeout = 5f;

    private NicknamePanel _nicknamePanel;

    // 구글 로그인 콜백은 메인 스레드가 아닐 수 있으므로 토큰만 받아두고 Update에서 처리
    private volatile string _pendingGoogleToken;

    private void Awake()
    {
        _nicknamePanel = new NicknamePanel(writeNamePanel, inputName, writeNameCloseButton, ShowAlert);
    }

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
        _nicknamePanel.Close();
        GameManager.Instance.soundManager.PlayBGM(SoundManager.BGM.Title);
        GameManager.Instance.currentStageNum = -1; // 타이틀 진입 시 스테이지 번호 초기화
        ApplyTitleBackground();

        StartCoroutine(CoApplyInitialTitleUi());
    }

    /// <summary>모든 스테이지 클리어(랭크모드 해금) 여부에 따라 타이틀 배경 교체</summary>
    private void ApplyTitleBackground()
    {
        if (backgroundImage == null)
        {
            Debug.LogWarning("TitleManager: backgroundImage가 인스펙터에 연결되지 않았습니다.");
            return;
        }

        bool allCleared = GameManager.Instance.GameData.rankModeUnlocked;
        Sprite target = allCleared ? clearedBackgroundSprite : defaultBackgroundSprite;
        if (target != null)
            backgroundImage.sprite = target;
    }

    private IEnumerator CoApplyInitialTitleUi()
    {
        // 자동 로그인 확인 중에는 로그인/메인 버튼 모두 숨김
        SetTitleButtonsVisible(main: false, login: false);
        yield return null;

        // 게임 최초 실행 시 SaveLoadManager.Start()의 로드가 이 Start보다 늦을 수 있어 한 프레임 뒤 다시 적용
        ApplyTitleBackground();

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
            _nicknamePanel.Open();
            return;
        }

        ApplyTitleUiLoggedIn();
    }

    private void ShowLoginButtons()
    {
        _nicknamePanel.Close();
        SetTitleButtonsVisible(main: false, login: true);
    }

    private void SetTitleButtonsVisible(bool main, bool login)
    {
        if (mainButtons != null)
            mainButtons.SetActive(main);
        if (loginButtons != null)
            loginButtons.SetActive(login);
    }

    private void ShowAlert(string message)
    {
        if (confirmPopup != null)
            confirmPopup.ShowAlert(message);
        else
            Debug.LogWarning("TitleManager: confirmPopup 미연결 - " + message);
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

        _nicknamePanel.Open();
    }

    /// <summary>닉네임 패널 닫기 버튼 — 변경 없이 패널만 닫음 (최초 등록 중에는 닫기 불가)</summary>
    public void OnCloseWriteNamePanelButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        _nicknamePanel.TryClose();
    }

    // WriteNamePanel 확인: 닉네임 없으면 등록, 있으면 변경
    public void OnWriteNameConfirmButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        if (!_nicknamePanel.TryApply(out bool isFirstRegistration))
            return;

        if (isFirstRegistration)
            ApplyTitleUiLoggedIn();
        else
            _nicknamePanel.Close();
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
    public void OnResetButton() // 리셋 버튼 클릭 - 확인 창을 먼저 띄움
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        if (confirmPopup == null)
        {
            Debug.LogWarning("TitleManager: confirmPopup이 인스펙터에 연결되지 않았습니다.");
            return;
        }

        confirmPopup.Show(TitleMessages.ResetDataConfirm, ResetPlayData);
    }

    // 확인 창에서 확인을 눌렀을 때: 서버 점수/랭킹 초기화 → 기기 데이터 초기화 (닉네임, 볼륨 설정은 유지)
    private void ResetPlayData()
    {
        // 서버 초기화가 실패하면 기기 데이터도 건드리지 않음 (서버와 기기 기록이 어긋나지 않도록)
        if (BackendLogin.IsLoggedIn() && !BackendRank.Instance.ResetMyScores())
        {
            confirmPopup.ShowAlert(TitleMessages.ResetDataFail);
            return;
        }

        GameData before = GameManager.Instance.GameData;
        string playerName = before.playerName;
        float bgmVolume = before.backGroundMusicVolume;
        float sfxVolume = before.effectSoundVolume;

        GameManager.Instance.ResetAllData();

        GameData after = GameManager.Instance.GameData;
        after.playerName = playerName;
        after.backGroundMusicVolume = bgmVolume;
        after.effectSoundVolume = sfxVolume;
        SaveLoadManager.Instance?.SaveGame();

        ApplyTitleBackground(); // 초기화로 해금이 풀렸으므로 기본 배경으로 복귀
        confirmPopup.ShowAlert(TitleMessages.ResetDataDone);
    }

    public void OnGoogleLoginButton() //구글 로그인 버튼 클릭
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        // 실제 뒤끝 로그인은 Update(메인 스레드)에서 처리
        AccountService.RequestGoogleLogin(token => _pendingGoogleToken = token);
    }

    // 테스트 로컬 로그인 (숨김 버튼) - 연타 횟수를 채워야 실행, 연타 중에는 효과음 없음
    public void OnTestLoginButton()
    {
        if (!testLoginTap.Tap())
            return;

        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        if (AccountService.TestLogin())
            OnLoginSucceeded();
    }

    /// <summary>
    /// 로그아웃 버튼 (설정창 LogoutButton에 연결됨)
    /// UI는 구글 로그아웃 결과를 기다리지 않고 바로 로그인 화면으로 전환
    /// </summary>
    public void SignOutGoogleLogin()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        AccountService.Logout();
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
        if (AccountService.IsTestAccount)
        {
            Debug.LogWarning("TitleManager: 테스트 계정은 탈퇴 불가");
            confirmPopup.ShowAlert(TitleMessages.WithdrawTestAccount);
            return;
        }

        confirmPopup.Show(TitleMessages.WithdrawConfirm, WithdrawAccount);
    }

    // 확인 창에서 확인을 눌렀을 때
    private void WithdrawAccount()
    {
        if (!AccountService.Withdraw())
        {
            confirmPopup.ShowAlert(TitleMessages.WithdrawFail);
            return;
        }

        ApplyUiAfterLogout();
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

        _nicknamePanel.Close();

        if (mainButtons != null)
            mainButtons.SetActive(true);

        if (loginButtons != null)
            loginButtons.SetActive(false);
    }
}
