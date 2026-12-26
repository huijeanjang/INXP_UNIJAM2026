using UnityEngine;
using TMPro;
using Utils;
public class GameOverUIController : MonoBehaviour
{
    public TextMeshProUGUI gameResult; // 게임 결과 출력
    public TextMeshProUGUI alarm; // 기록 저장 여부 등 출력
    public TextMeshProUGUI alarmTitle; // 성공/실패 타이틀 출력 ("어린시절 추억 수집 성공!" 등)
    public GameObject DashboardPanel; // 대시보드 패널

    [Header("Star Rating")]
    [SerializeField] private StarRatingView starRating; // 별 표시 (스테이지 모드 전용)

    [Header("Alarm Texts")]
    [SerializeField] private string clearAlarmFormat = "아싸! {0} 추억을 충분히 모았어요!"; // 클리어(1별 이상), {0} = 스테이지별 시절 이름
    [SerializeField] private string[] stageEraNames = { "어린시절", "학창시절", "대학시절", "신입시절" }; // 인덱스 = stageIndex
    [SerializeField] private string failAlarmText = "조금만 더 모으면 될 거 같아요! 아자아자!";              // 클리어 실패
    [SerializeField] private string clearTitleFormat = "{0} 추억 수집 성공!"; // 클리어 타이틀, {0} = 스테이지별 시절 이름
    [SerializeField] private string failTitleFormat = "{0} 추억 수집 실패..."; // 실패 타이틀, {0} = 스테이지별 시절 이름
    [SerializeField] private string rankTitleText = "추억 수집 결과"; // 랭크모드 타이틀
    [SerializeField] private string rankHighScoreFormat = "최고 점수 {0}점"; // 랭크모드 알람, {0} = 랭크모드 최고 점수

    [Header("Rank Mode Layout (anchoredPosition.y, 랭크모드에서만 적용)")]
    [SerializeField] private float rankGameResultPosY = 70f;
    [SerializeField] private float rankAlarmTitlePosY = 250f;
    [SerializeField] private float rankAlarmPosY = -100f;

    // 기본 위치 (씬에 배치된 값, 랭크모드가 아닐 때 복원용)
    private float _defaultGameResultPosY;
    private float _defaultAlarmTitlePosY;
    private float _defaultAlarmPosY;

    [Header("Scene Names")]
    [SerializeField] private string CutSceneName = "CutScene";
    [SerializeField] private string LobbySceneName = "LobbyScene";

    [Header("Buttons")]
    [SerializeField] private GameObject GiveButton; // 선물하러 가기 버튼
    [SerializeField] private GameObject LobbyButton; // 로비로 버튼
    [SerializeField] private GameObject RestartButton; // 다시하기 버튼
    [SerializeField] private GameObject RankingButton; // 랭킹 보기 버튼 (랭크모드 전용)

    private void Awake()
    {
        // 기본 위치 저장
        if (gameResult != null) _defaultGameResultPosY = gameResult.rectTransform.anchoredPosition.y;
        if (alarmTitle != null) _defaultAlarmTitlePosY = alarmTitle.rectTransform.anchoredPosition.y;
        if (alarm != null) _defaultAlarmPosY = alarm.rectTransform.anchoredPosition.y;
    }

    private void Start()
    {
        CustomLog.Info("GameOverUIController 초기화");

        GiveButton.SetActive(false); // 선물하러 가기 버튼 비활성화
        RestartButton.SetActive(true); // 다시하기 버튼 활성화
        LobbyButton.SetActive(true); // 로비 버튼 활성화
        RankingButton.SetActive(false); // 랭킹 버튼 기본 비활성화
        DashboardPanel.SetActive(false); // 대시보드 패널 비활성화
    }
    private void OnEnable()
    {
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.OnGameOver += OnGameOverTextUpdate;
        }
    }

    private void OnDisable()
    {
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.OnGameOver -= OnGameOverTextUpdate;
        }
    }

    private void OnDestroy()
    {
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.OnGameOver -= OnGameOverTextUpdate;
        }
    }

    /// <summary>
    /// 게임 오버 이후 뜨는 텍스트 업데이트 + 다음 스테이지 해금
    /// </summary>
    public void OnGameOverTextUpdate()
    {
        int myScore = GameSceneManager.Instance.CurrentScore;

        // 랭킹모드일 시
        if (GameManager.Instance.IsRankMode)
        {
            ApplyResultLayout(isRankMode: true);
            gameResult.text = $"{myScore}점";
            if (starRating != null) starRating.gameObject.SetActive(false); // 랭크모드는 별 없음

            GameManager.Instance.UpdateRankModeScore(myScore); // 최고 점수 갱신 후 출력해야 이번 판 점수가 반영됨

            if (alarmTitle != null) alarmTitle.text = rankTitleText;
            alarm.text = string.Format(rankHighScoreFormat, GameManager.Instance.GameData.rankModeHighScore);

            GiveButton.SetActive(false);
            RestartButton.SetActive(true);
            LobbyButton.SetActive(true);
            RankingButton.SetActive(true);

            BackendRank.Instance.RankInsertCurrentRankModeHighScore();
            return;
        }

        RankingButton.SetActive(false);
        ApplyResultLayout(isRankMode: false); // 랭크모드가 아니면 반드시 기본 위치

        // 스테이지별 최고점수 기록 업데이트
        GameManager.Instance.UpdateStageHighScore(GameSceneManager.Instance.CurrentScore);

        int stageIndex = GameManager.Instance.currentStageNum;
        int maxScore = GameManager.Instance.GameData.stageHighScore[stageIndex];
        LobbyStageData stageData = GameManager.Instance.GetStageData(stageIndex);
        int starCount = GameManager.Instance.GetStarCount(stageIndex, myScore);
        bool isCleared = starCount >= 1; // 1별 = 클리어

        // 점수 출력
        gameResult.text = $"{myScore}점";
        CustomLog.Info($"점수 출력 - score:{myScore} stars:{starCount}");

        // 별 + 기준 점수 출력 (등장 연출 O)
        if (starRating != null)
        {
            starRating.gameObject.SetActive(true);
            starRating.Show(stageData, myScore, animate: true);
        }

        // 알람 텍스트 (클리어 여부만)
        alarm.text = isCleared ? GetClearAlarmText(stageIndex) : failAlarmText;

        // 알람 타이틀 (시절 이름 + 성공/실패)
        if (alarmTitle != null)
            alarmTitle.text = string.Format(isCleared ? clearTitleFormat : failTitleFormat, GetEraName(stageIndex));

        if (!isCleared)
        {
            CustomLog.Info("실패");
            return;
        }

        int nextStage = stageIndex + 1;

        // 클리어 + 다음 스테이지 있음 + 다음 스테이지 미해금 => 다음 스테이지 해금
        if (nextStage < GameData.StageCount && !GameManager.Instance.GameData.stageUnlocked[nextStage])
        {
            GameManager.Instance.UnlockNextStage(); //다음 스테이지 해금
            CustomLog.Info($"스테이지 {nextStage}이 해금되었습니다.");
            ShowGiveButton();
        }
        // 클리어 + 다음 스테이지 없음 + 랭크모드 미해금 => 랭킹모드 해금
        else if (nextStage >= GameData.StageCount && !GameManager.Instance.GameData.rankModeUnlocked)
        {
            GameManager.Instance.UnlockRankMode();
            CustomLog.Info("모든 스테이지 클리어, 랭크 모드 해금");
            ShowGiveButton();
        }

        // 클리어 + 최고 점수 갱신(또는 동점) => 뒤끝 랭킹에 반영
        if (myScore >= maxScore)
        {
            BackendRank.Instance.RankInsertCurrentStageHighScore();
        }
    }

    // 스테이지별 클리어 텍스트 ("아싸! 어린시절 추억을 충분히 모았어요!" 등)
    private string GetClearAlarmText(int stageIndex)
    {
        return string.Format(clearAlarmFormat, GetEraName(stageIndex));
    }

    // 스테이지 인덱스에 해당하는 시절 이름 ("어린시절" 등), 범위 밖이면 빈 문자열
    private string GetEraName(int stageIndex)
    {
        return (stageEraNames != null && stageIndex >= 0 && stageIndex < stageEraNames.Length)
            ? stageEraNames[stageIndex]
            : "";
    }

    // 결과창 텍스트 위치 (랭크모드 전용 위치 / 기본 위치)
    private void ApplyResultLayout(bool isRankMode)
    {
        SetPosY(gameResult, isRankMode ? rankGameResultPosY : _defaultGameResultPosY);
        SetPosY(alarmTitle, isRankMode ? rankAlarmTitlePosY : _defaultAlarmTitlePosY);
        SetPosY(alarm, isRankMode ? rankAlarmPosY : _defaultAlarmPosY);
    }

    private static void SetPosY(TextMeshProUGUI text, float y)
    {
        if (text == null) return;
        var pos = text.rectTransform.anchoredPosition;
        text.rectTransform.anchoredPosition = new Vector2(pos.x, y);
    }

    // 첫 클리어 시: 선물하러 가기 버튼만 표시
    private void ShowGiveButton()
    {
        GiveButton.SetActive(true); // 선물하러 가기 버튼 활성화
        RestartButton.SetActive(false); // 다시하기 버튼 비활성화
        LobbyButton.SetActive(false); // 로비 버튼 비활성화
    }

    public void OnGiveButton() // 선물하러 가기 버튼 클릭
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick); // 버튼 클릭 효과음 재생

        GameManager.Instance.nextSceneAfterCutscene = LobbySceneName; // 컷씬 이후 로비로 이동해야 함 지정
        SceneLoader.Load(CutSceneName);
    }
    public void OnLobbyButton() // 로비 버튼 클릭
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick); // 버튼 클릭 효과음 재생

        SceneLoader.Load(LobbySceneName);

    }

    public void OnRankingButton() // 랭킹 버튼 클릭 (랭크모드 전용)
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        DashboardPanel.SetActive(true); // 대시보드 패널 활성화

        Debug.Log($"[GameOverUIController] 랭크모드 최고 점수(로컬): {GameManager.Instance.GameData.rankModeHighScore}");
    }
}
