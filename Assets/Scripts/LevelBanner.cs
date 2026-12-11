using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>Briefly announces the next level in the middle of the screen.</summary>
public class LevelBanner : MonoBehaviour
{
    TMP_Text text;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        text.alpha = 0f;
        LevelManagement.LevelChanged += Show;
    }

    void OnDestroy() => LevelManagement.LevelChanged -= Show;

    void Show(int level)
    {
        StopAllCoroutines();
        StartCoroutine(Play(level));
    }

    IEnumerator Play(int level)
    {
        text.text = "LEVEL " + level + "\n<size=45%>HEALTH RESTORED</size>";
        for (float t = 0f; t < 2f; t += Time.deltaTime)
        {
            text.alpha = Mathf.Clamp01(Mathf.Min(t * 5f, (2f - t) * 2f));
            yield return null;
        }
        text.alpha = 0f;
    }
}
