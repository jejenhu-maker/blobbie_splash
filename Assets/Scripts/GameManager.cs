using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public enum GameState { Playing, LevelComplete, AllLevelsComplete, Lost }

[System.Serializable]
public class LevelDef
{
    public float goalSize = 5f;
    public int aiCount = 4;
    public float aiMinSize = 0.8f;
    public float aiMaxSize = 1.8f;
    public int foodCount = 25;
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Levels")]
    public LevelDef[] levels;
    [Tooltip("1-indexed. Auto-clamped to levels.Length on StartLevel.")]
    public int currentLevel = 1;
    [Tooltip("Seconds to show 'Level Complete!' banner before advancing.")]
    public float levelTransitionDelay = 1.8f;

    [Header("References")]
    public BlobbieGrowth blobbie;
    public Vector3 playerSpawnPoint = new Vector3(0f, 0.5f, 0f);
    public FoodSpawner foodSpawner;
    public AiSpawner aiSpawner;

    [Header("Legacy / Timer")]
    [Tooltip("Optional per-level time limit. 0 = none.")]
    public float timeLimit = 0f;

    public UnityEvent OnLevelStart;
    public UnityEvent OnLevelComplete;
    public UnityEvent OnAllLevelsComplete;
    public UnityEvent OnLose;
    public UnityEvent<float> OnTimeChanged;
    public UnityEvent<int> OnLevelNumberChanged;

    public GameState State { get; private set; } = GameState.Playing;
    public float TimeRemaining { get; private set; }
    public float GoalSize => GetActiveLevel().goalSize;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (blobbie == null) blobbie = FindAnyObjectByType<BlobbieGrowth>();
        if (blobbie != null) blobbie.OnDied.AddListener(Lose);

        StartCoroutine(StartFirstLevelNextFrame());
    }

    IEnumerator StartFirstLevelNextFrame()
    {
        // Wait one frame so all spawners have run their own Start (which seeds initial entities)
        // before we wipe them. Without this we'd clear immediately-spawned content and double-spawn.
        yield return null;
        StartLevel(currentLevel);
    }

    void Update()
    {
        if (State != GameState.Playing) return;
        if (timeLimit > 0f)
        {
            TimeRemaining -= Time.deltaTime;
            OnTimeChanged?.Invoke(TimeRemaining);
            if (TimeRemaining <= 0f) Lose();
        }
    }

    LevelDef GetActiveLevel()
    {
        if (levels == null || levels.Length == 0)
            return new LevelDef();
        int idx = Mathf.Clamp(currentLevel - 1, 0, levels.Length - 1);
        return levels[idx];
    }

    public void StartLevel(int n)
    {
        if (levels == null || levels.Length == 0) return;
        currentLevel = Mathf.Clamp(n, 1, levels.Length);
        var def = GetActiveLevel();

        if (foodSpawner != null)
        {
            foodSpawner.targetCount = def.foodCount;
            foodSpawner.ClearAndReseed();
        }
        if (aiSpawner != null)
        {
            aiSpawner.targetCount = def.aiCount;
            aiSpawner.minStartSize = def.aiMinSize;
            aiSpawner.maxStartSize = def.aiMaxSize;
            aiSpawner.ClearAndReseed();
        }

        if (blobbie != null)
        {
            blobbie.ResetToStart();
            blobbie.transform.position = playerSpawnPoint;
            var rb = blobbie.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;
        }

        TimeRemaining = timeLimit;
        State = GameState.Playing;
        OnLevelNumberChanged?.Invoke(currentLevel);
        OnLevelStart?.Invoke();
    }

    public void WinLevel()
    {
        if (State != GameState.Playing) return;
        if (currentLevel < (levels?.Length ?? 0))
        {
            State = GameState.LevelComplete;
            OnLevelComplete?.Invoke();
            StartCoroutine(AdvanceAfterDelay(levelTransitionDelay));
        }
        else
        {
            State = GameState.AllLevelsComplete;
            OnAllLevelsComplete?.Invoke();
        }
    }

    IEnumerator AdvanceAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartLevel(currentLevel + 1);
    }

    public void Lose()
    {
        if (State != GameState.Playing) return;
        State = GameState.Lost;
        OnLose?.Invoke();
    }

    public void RestartFromLevel1()
    {
        StopAllCoroutines();
        StartLevel(1);
    }

    /// <summary>Backwards-compatible: full scene reload.</summary>
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
