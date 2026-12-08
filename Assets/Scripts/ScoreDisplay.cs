using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(GameManager))]
public class ScoreDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreText;

    private GameManager gameManager;
    private Coroutine refreshRoutine;
    private int? displayedScore;

    private void Awake()
    {
        gameManager = GetComponent<GameManager>();
    }

    private void OnEnable()
    {
        gameManager.GameEnded += ShowFinalScore;
        RefreshScore();
        refreshRoutine = StartCoroutine(RefreshPeriodically());
    }

    private void OnDisable()
    {
        gameManager.GameEnded -= ShowFinalScore;
        StopRefreshing();
    }

    private IEnumerator RefreshPeriodically()
    {
        var interval = new WaitForSecondsRealtime(0.15f);
        while (true)
        {
            yield return interval;
            RefreshScore();
        }
    }

    private void ShowFinalScore()
    {
        RefreshScore();
        StopRefreshing();
    }

    private void StopRefreshing()
    {
        if (refreshRoutine == null) return;

        StopCoroutine(refreshRoutine);
        refreshRoutine = null;
    }

    private void RefreshScore()
    {
        int score = gameManager.GetScore();
        if (displayedScore == score) return;

        scoreText.text = score.ToString();
        displayedScore = score;
    }
}
