using UnityEngine;
using Utils;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class CutsceneManager : MonoBehaviour
{

    public static CutsceneManager Instance { get; private set; }
    [SerializeField] private GameObject itemCutsceneBG; // 아이템 컷씬 배경

    [SerializeField] private CutsceneData[] itemCutsceneDatas;   // 아이템 컷씬 데이터 배열 (인덱스: 스테이지 번호)
    [SerializeField] private CutsceneData[] cutsceneDatas; // 스테이지별 컷씬 데이터 배열(인덱스: 스테이지 번호+1)

    [SerializeField] private CutscenePlayer player;

    [Header("BGM")]
    [SerializeField] private float bgmFadeInDuration = 2f; // 컷씬 첫 BGM 페이드 인 시간 (0이면 바로 재생)

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        Time.timeScale = 1f;
        int stageIndex = GameManager.Instance.currentStageNum;
        itemCutsceneBG.SetActive(false);

        // 인트로(0번)는 아이템 컷씬 없으므로 스킵
        if (stageIndex == -1 || itemCutsceneDatas[stageIndex] == null)
        {
            PlayStageCutscene(stageIndex, fadeInBGM: true);
        }
        else
        {
            PlayItemCutscene(stageIndex);
        }
    }

    private void PlayItemCutscene(int stageIndex)
    {
        itemCutsceneBG.SetActive(true); // 아이템 컷씬 배경 활성화
        GameManager.Instance.soundManager.PlayBGMFadeIn(itemCutsceneDatas[stageIndex].targetBGM, bgmFadeInDuration); // 컷씬 첫 BGM은 페이드 인
        CustomLog.Info("아이템 컷씬 스테이지: " + stageIndex + " 재생 BGM: " + itemCutsceneDatas[stageIndex].targetBGM);
        player.Play(itemCutsceneDatas[stageIndex].frames, () => PlayStageCutscene(stageIndex), isItemCutscene: true);
    }

    public void PlayStageCutscene(int stageIndex, bool fadeInBGM = false)
    {
        itemCutsceneBG.SetActive(false); // 아이템 컷씬 배경 비활성화
        if (fadeInBGM)
            GameManager.Instance.soundManager.PlayBGMFadeIn(cutsceneDatas[stageIndex + 1].targetBGM, bgmFadeInDuration); // 컷씬 첫 BGM은 페이드 인
        else
            GameManager.Instance.soundManager.PlayBGM(cutsceneDatas[stageIndex + 1].targetBGM);
        CustomLog.Info("재생되는 컷: " + cutsceneDatas[stageIndex + 1].name + " 재생 BGM: " + cutsceneDatas[stageIndex + 1].targetBGM);

        var data = cutsceneDatas[stageIndex + 1]; // stageIndex는 0부터 시작하므로 +1 (0번 컷씬은 인트로)
        player.Play(data.frames, EndCutscene, isItemCutscene: false); // 끝나면 콜백으로 End 호출
    }

    public void EndCutscene()
    {
        SceneLoader.Load(GameManager.Instance.nextSceneAfterCutscene); // 컷씬이 끝나고 씬 이동
    }


}
#if UNITY_EDITOR
[CustomEditor(typeof(CutsceneManager))]
public class CutsceneManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);

        if (GUILayout.Button("씬 리로드"))
        {
            EditorSceneManager.LoadScene(EditorSceneManager.GetActiveScene().name);
        }
    }
}
#endif