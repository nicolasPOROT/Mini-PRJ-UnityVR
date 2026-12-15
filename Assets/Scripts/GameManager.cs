using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    private const float ComboWindow = 0.8f;
    private const float FinalScoreDuration = 2f;

    public int lifes;
    public GameObject[] lifeUI;
    public int difficulty;

    private int currentScore;
    private int comboHits;
    private float comboDeadline;

    public bool IsPlaying { get; private set; }
    public event Action GameEnded;

    private void Awake()
    {
        lifes = lifeUI.Length;
        foreach (GameObject life in lifeUI)
        {
            life.SetActive(true);
        }

        IsPlaying = lifes > 0;
    }

    private void Start()
    {
        if (DifficultyTransfert.Instance != null)
        {
            difficulty = DifficultyTransfert.Instance.difficultyLevel;
        }
    }

    public int GetScore() => currentScore;

    public void AddScore(int amount)
    {
        if (IsPlaying)
        {
            currentScore += amount;
        }
    }

    public void GainScore()
    {
        if (!IsPlaying) return;

        if (comboHits == 0 || Time.time >= comboDeadline)
        {
            comboHits = 0;
            comboDeadline = Time.time + ComboWindow;
        }

        comboHits++;
        // The second hit also doubles the point already awarded for the first.
        AddScore(comboHits == 1 ? 1 : comboHits == 2 ? 3 : 2);
    }

    public void LoseLife()
    {
        if (!IsPlaying) return;

        lifes--;
        lifeUI[lifes].SetActive(false);
        if (lifes == 0)
        {
            IsPlaying = false;
            GameEnded?.Invoke();
            StartCoroutine(ReturnToMenu());
        }
    }

    public void FruitFall()
    {
        if (difficulty >= 2)
        {
            LoseLife();
        }
    }

    private IEnumerator ReturnToMenu()
    {
        yield return new WaitForSecondsRealtime(FinalScoreDuration);
        SceneManager.LoadScene("MainMenu");
    }
}
