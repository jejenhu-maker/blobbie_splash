using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("HUD")]
    public TMP_Text sizeLabel;
    public TMP_Text goalLabel;
    public TMP_Text levelLabel;
    public TMP_Text timeLabel;
    public Slider progressBar;

    [Header("Banners / Panels")]
    public GameObject levelCompleteBanner;
    public TMP_Text levelCompleteText;
    public GameObject championPanel;
    public Button championRestartButton;
    public GameObject losePanel;
    public Button restartButton;

    [Header("Refs")]
    public BlobbieGrowth blobbie;
    public GameManager game;

    void Start()
    {
        if (blobbie == null) blobbie = FindAnyObjectByType<BlobbieGrowth>();
        if (game == null) game = FindAnyObjectByType<GameManager>();

        if (blobbie != null) blobbie.OnSizeChanged.AddListener(UpdateSize);
        if (game != null)
        {
            game.OnLevelStart.AddListener(OnLevelStart);
            game.OnLevelComplete.AddListener(ShowLevelComplete);
            game.OnAllLevelsComplete.AddListener(ShowChampion);
            game.OnLose.AddListener(ShowLose);
            game.OnTimeChanged.AddListener(UpdateTime);
            game.OnLevelNumberChanged.AddListener(UpdateLevelNumber);
        }

        if (restartButton != null) restartButton.onClick.AddListener(() => game?.RestartFromLevel1());
        if (championRestartButton != null) championRestartButton.onClick.AddListener(() => game?.RestartFromLevel1());

        if (levelCompleteBanner != null) levelCompleteBanner.SetActive(false);
        if (championPanel != null) championPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
        if (timeLabel != null && game != null && game.timeLimit <= 0f) timeLabel.gameObject.SetActive(false);

        if (blobbie != null) UpdateSize(blobbie.CurrentSize);
        if (game != null)
        {
            UpdateLevelNumber(game.currentLevel);
            UpdateGoal(game.GoalSize);
        }
    }

    void OnLevelStart()
    {
        if (levelCompleteBanner != null) levelCompleteBanner.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
        if (game != null) UpdateGoal(game.GoalSize);
        if (blobbie != null) UpdateSize(blobbie.CurrentSize);
    }

    void UpdateSize(float size)
    {
        if (sizeLabel != null) sizeLabel.text = $"Size: {size:0.0}";
        if (progressBar != null && game != null && game.GoalSize > 0f)
            progressBar.value = Mathf.Clamp01(size / game.GoalSize);
    }

    void UpdateGoal(float goal)
    {
        if (goalLabel != null) goalLabel.text = $"Goal: Grow to {goal:0.#}";
    }

    void UpdateLevelNumber(int n)
    {
        if (levelLabel != null) levelLabel.text = $"Level {n}";
    }

    void UpdateTime(float t)
    {
        if (timeLabel == null) return;
        int s = Mathf.CeilToInt(Mathf.Max(0f, t));
        timeLabel.text = $"Time: {s}s";
    }

    void ShowLevelComplete()
    {
        if (levelCompleteBanner == null) return;
        if (levelCompleteText != null && game != null)
            levelCompleteText.text = $"Level {game.currentLevel} Complete!";
        levelCompleteBanner.SetActive(true);
    }

    void ShowChampion() { if (championPanel != null) championPanel.SetActive(true); }
    void ShowLose() { if (losePanel != null) losePanel.SetActive(true); }
}
