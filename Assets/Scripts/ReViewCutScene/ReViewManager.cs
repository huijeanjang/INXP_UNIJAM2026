using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class ReViewManager : MonoBehaviour
{
    [SerializeField] private GameObject settigPanel; // 설정 패널 참조

    [Header("Scene Names")]
    [SerializeField] private string LobbySceneName = "LobbyScene";
    [SerializeField] private string CutSceneName = "CutScene";
    [SerializeField] private string ReViewSceneName = "ReViewScene";

    [Header("Cutscene Buttons")]
    [SerializeField] private Button[] cutSceneButtons;   // 버튼 5개 (인트로 + 스테이지 4개)
    [SerializeField] private Sprite unlockedSprite; // 해금 스프라이트 (모든 버튼 공통)
    [SerializeField] private Sprite lockedSprite;   // 미해금 스프라이트 (모든 버튼 공통)

    [Header("Curtain (해금 단계만큼 이동)")]
    [SerializeField] private Image curtainImage;              // 커튼 이미지 참조
    [Tooltip("단계별 커튼 x 위치. 0: 기본, 1~3: 스테이지 2~4 해금, 4: 마지막 스테이지 클리어(랭크모드 해금)")]
    [SerializeField] private float[] curtainPosX = { 0f, 300f, 700f, 1100f, 1350f };
    [SerializeField] private float curtainMoveDuration = 2f;  // 이동 시간

    [Header("Description Popup")]
    [SerializeField] private GameObject descriptionPanel; // 설명 팝업 패널
    [SerializeField] private TMP_Text titleText;          // 제목(스테이지 이름) 텍스트
    [Tooltip("cutSceneButtons 와 같은 순서 (0: 인트로, 1~4: 스테이지 1~4)")]
    [SerializeField] private string[] titles = new string[1 + GameData.StageCount];
    [SerializeField] private Image descriptionImage;      // 설명 이미지
    [Tooltip("cutSceneButtons 와 같은 순서 (0: 인트로, 1~4: 스테이지 1~4)")]
    [SerializeField] private Sprite[] descriptionSprites = new Sprite[1 + GameData.StageCount];
    [SerializeField] private TMP_Text summaryText;        // 스토리 요약 텍스트
    [Tooltip("cutSceneButtons 와 같은 순서 (0: 인트로, 1~4: 스테이지 1~4)")]
    [SerializeField, TextArea(3, 8)] private string[] summaries = new string[1 + GameData.StageCount];

    private int _selectedStageIndex; // 팝업에서 "보기" 누르면 재생할 스테이지 번호
    private Tween _curtainTween;

    void Start()
    {
        GameManager.Instance.soundManager.PlayBGM(SoundManager.BGM.Title);
        settigPanel.SetActive(false); // 설정 패널 초기화 - 숨김
        descriptionPanel.SetActive(false); // 설명 팝업 초기화 - 숨김

        InitializeCutSceneButtons();
        AdjustCurtainImagePosition(); // 커튼 이미지 위치 조정
    }

    private void OnDestroy()
    {
        _curtainTween?.Kill();
    }

    /// <summary>
    /// 진입 시 커튼을 해금된 스테이지 수만큼 이동 (LobbyManager와 동일한 연출)
    /// </summary>
    private void AdjustCurtainImagePosition()
    {
        if (curtainImage == null) return;

        curtainImage.rectTransform.anchoredPosition = Vector2.zero; // 커튼 초기 위치

        // 해금 단계 계산: 연속으로 해금된 스테이지 수(0번 제외) + 모든 스테이지 해금 후 랭크모드 해금 시 1단계 추가
        var gameData = GameManager.Instance.GameData;
        int step = 0;
        bool allStagesUnlocked = true;
        for (int i = 1; i < gameData.stageUnlocked.Count; i++) // 0번 스테이지는 기본 해금이므로 제외
        {
            if (!gameData.stageUnlocked[i]) { allStagesUnlocked = false; break; }
            step++;
        }
        if (allStagesUnlocked && gameData.rankModeUnlocked) step++; // 마지막 스테이지 클리어 단계

        if (curtainPosX == null || curtainPosX.Length == 0) return;
        step = Mathf.Clamp(step, 0, curtainPosX.Length - 1);
        Vector2 targetPos = new Vector2(curtainPosX[step], 0f);

        _curtainTween?.Kill();
        _curtainTween = curtainImage.rectTransform.DOAnchorPos(targetPos, curtainMoveDuration).SetEase(Ease.OutExpo);
    }
    private void InitializeCutSceneButtons()
    {
        for (int i = 0; i < cutSceneButtons.Length; i++)
        {
            Button button = cutSceneButtons[i];
            if (button == null) continue;

            bool isUnlocked = IsButtonUnlocked(i);

            // 잠금 여부는 해금/미해금 스프라이트로 표현
            Sprite sprite = isUnlocked ? unlockedSprite : lockedSprite;
            if (button.image != null && sprite != null)
                button.image.sprite = sprite;

            // 미해금 버튼이 Disabled Color로 어두워지지 않도록 Normal Color와 동일하게 맞춤
            ColorBlock colors = button.colors;
            colors.disabledColor = colors.normalColor;
            button.colors = colors;

            button.interactable = isUnlocked; // 클릭은 해금된 버튼만
        }
    }

    private bool IsButtonUnlocked(int buttonIndex)
    {
        if (buttonIndex == 0) return true; // 인트로

        // 해당 스테이지를 클리어(1별 이상)했으면 언락
        return GameManager.Instance.IsStageCleared(buttonIndex - 1);
    }

    public void onGoToCutScene(int stageIndex)
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);

        int buttonIndex = stageIndex + 1;
        if (!IsButtonUnlocked(buttonIndex))
        {
            Debug.Log("해금되지 않은 스테이지입니다.");
            return;
        }

        // 바로 이동하지 않고 설명 팝업을 띄움
        _selectedStageIndex = stageIndex;
        if (titleText != null)
            titleText.text = buttonIndex < titles.Length ? titles[buttonIndex] : string.Empty;
        if (descriptionImage != null)
        {
            Sprite sprite = buttonIndex < descriptionSprites.Length ? descriptionSprites[buttonIndex] : null;
            descriptionImage.sprite = sprite;
            descriptionImage.enabled = sprite != null; // 이미지 없으면 숨김 (흰 사각형 방지)
        }
        summaryText.text = buttonIndex < summaries.Length ? summaries[buttonIndex] : string.Empty;
        descriptionPanel.SetActive(true);
    }

    // 설명 팝업의 "보기" 버튼 → 선택한 컷씬 재생
    public void onPlaySelectedCutScene()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        GameManager.Instance.currentStageNum = _selectedStageIndex;
        GameManager.Instance.nextSceneAfterCutscene = ReViewSceneName;
        SceneLoader.Load(CutSceneName);
    }

    // 설명 팝업의 "닫기" 버튼
    public void onCloseDescription()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        descriptionPanel.SetActive(false);
    }

    public void onGoToLobby()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        SceneLoader.Load(LobbySceneName);
    }

    public void onSettingButton()
    {
        GameManager.Instance.soundManager.PlaySFX(SoundManager.SFX.ButtonClick);
        settigPanel.SetActive(!settigPanel.activeSelf);
    }
}
