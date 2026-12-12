using TMPro;
using UnityEngine;

public class HighScoreText : MonoBehaviour
{
    void Start()
    {
        int best = GameSettings.HighScore;
        GetComponent<TMP_Text>().text = best > 0 ? "BEST: " + best : "";
    }
}
