using OZ.UI.Contracts;
using UnityEngine;

public class SceneGameLink : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlayerController player;
    [SerializeField] private InputManager input;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerUILink playerUI;
    [SerializeField] private GateUILink gateUI;
    [SerializeField, Min(0)] private int bossQuestReward = 800;

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool initialized;

    private void OnEnable()
    {
        if (gameManager == null)
        {
            Debug.LogError("SceneGameLink에 GameManager를 연결하세요.", this);
            return;
        }
        if (player == null)
        {
            Debug.LogError("SceneGameLink에 Player를 연결하세요.", this);
            return;
        }
        if (input == null)
        {
            Debug.LogError("SceneGameLink에 InputManager를 연결하세요.", this);
            return;
        }
        UIState.GameplayInputBlockedChanged += SetInputBlocked;
        gameManager.SetPlayerTarget(player.transform);
        gameManager.InitializationCompleted += Initialize;
        gameManager.StageChanging += SuspendPlayer;
        gameManager.StageStarted += RestorePlayer;
        gameManager.StageCleared += CompleteBossQuest;
        gameManager.GameCompleted += ShowDemoEnd;
        if (gameManager.IsReady) Initialize();
        if (initialized) SetInputBlocked(UIState.IsGameplayInputBlocked);
    }

    private void OnDisable()
    {
        UIState.GameplayInputBlockedChanged -= SetInputBlocked;
        if (gameManager != null)
        {
            gameManager.InitializationCompleted -= Initialize;
            gameManager.StageChanging -= SuspendPlayer;
            gameManager.StageStarted -= RestorePlayer;
            gameManager.StageCleared -= CompleteBossQuest;
            gameManager.GameCompleted -= ShowDemoEnd;
        }
        if (input != null) input.enabled = false;
    }

    private void Initialize()
    {
        if (initialized) return;
        spawnPosition = player.transform.position;
        spawnRotation = player.transform.rotation;
        initialized = true;
        ReturnToTitle();
    }

    // UI Links의 UIRequestEvents에서 시작·재도전·타이틀 요청을 연결합니다.
    public void SelectClass()
    {
        if (!initialized) return;
        GameUI.Screens.ShowClassSelect(null);
    }

    public void StartGame(int selectedClass)
    {
        if (!initialized) return;
        playerUI.SetClass((PlayerClass)selectedClass);
        NewGame();
    }

    public void NewGame()
    {
        if (initialized) gameManager.NewGame();
    }

    public void RestartStage()
    {
        if (initialized) gameManager.RestartStage();
    }

    public void NextStage()
    {
        if (initialized) gameManager.NextStage();
    }

    private void SuspendPlayer()
    {
        player.gameObject.SetActive(false);
        input.enabled = false;
    }

    private void RestorePlayer()
    {
        GameUI.Screens.CloseAll();
        GameUI.HUD.Visible = true;
        player.gameObject.SetActive(true);
        playerHealth.ResetHealth(); // 체력 가득 + Dead 상태 해제.
        var body = player.GetComponent<Rigidbody>();
        var stage = gameManager.StageManager.CurrentStage;
        var layout = stage != null ? stage.GetComponent<StageLayout>() : null;
        var stageSpawn = layout != null ? layout.PlayerSpawn : null;
        body.position = stageSpawn != null ? stageSpawn.position : spawnPosition;
        body.rotation = stageSpawn != null ? stageSpawn.rotation : spawnRotation;
        player.transform.SetPositionAndRotation(body.position, body.rotation);
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        if (layout != null) layout.Begin(player.transform);
        else GameUI.Map.SetMap(null);
        SetInputBlocked(UIState.IsGameplayInputBlocked);

        gateUI.BeginStage(gameManager.StageNumber, gameManager.GateCount);
        GameUI.Quest.SetReward("boss", bossQuestReward);
        if (gameManager.AreGatesActive) gateUI.GateOpened();
        BgmVolumeController.Instance?.PlayGame();
        // 봉쇄가 확정되는 곳에서 gateUI.GateSealed()를 호출합니다.
    }

    private void CompleteBossQuest()
    {
        // 자동 퀘스트가 숨겨졌거나 제거된 경우에도 완료 행을 만들어 보상을 통지합니다.
        GameUI.Quest.Set("boss", "보스 처치", state: QuestState.Done, order: -10);
    }

    private void ShowDemoEnd()
    {
        GameUI.Screens.CloseAll();
        GameUI.HUD.Visible = false;
        GameUI.Screens.ShowDemoEnd();
    }

    public void ReturnToTitle()
    {
        if (!initialized) return;
        player.gameObject.SetActive(false);
        input.enabled = false;
        gameManager.EndStage();
        GameUI.Screens.CloseAll();
        GameUI.HUD.Visible = false;
        GameUI.Screens.ShowTitle(false);
        BgmVolumeController.Instance?.PlayTitle();
    }

    private void SetInputBlocked(bool blocked)
    {
        // 씬 종료 중에는 UI가 파괴된 입력 컴포넌트보다 늦게 OnDisable될 수 있다.
        if (this == null || input == null || player == null)
        {
            UIState.GameplayInputBlockedChanged -= SetInputBlocked;
            return;
        }
        bool canPlay = initialized && player.gameObject.activeInHierarchy && !blocked;
        input.enabled = canPlay;
        player.enabled = canPlay;
        if (!canPlay && player.gameObject.activeInHierarchy) player.Stop();
    }
}
