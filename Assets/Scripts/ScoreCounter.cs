using TMPro;
using UnityEngine;

public class ScoreCounter : MonoBehaviour
{
    public static ScoreCounter instance;
    public int score = 0;
    public TMP_Text scoreText;

    float pop;

    private void Awake()
    {
        instance = this;
    }

    void Start()
    {
        scoreText.text = "Score: 0";
        GameHud.Outlined(scoreText);
        scoreText.textWrappingMode = TMPro.TextWrappingModes.NoWrap; // big scores used to wrap onto the level label
    }

    public void AddPoints(int points)
    {
        score += points;
        scoreText.text = "Score: " + score;
        pop = 1f;
    }

    void Update()
    {
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 5f);
        scoreText.transform.localScale = Vector3.one * (1f + 0.25f * pop * pop);
    }
}
