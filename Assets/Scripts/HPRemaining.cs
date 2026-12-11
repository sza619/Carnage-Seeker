using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Lives counter, plus the feedback for getting hurt and dying.</summary>
public class HPRemaining : MonoBehaviour
{
    public static bool IsDying { get; private set; }

    public TMP_Text livesText;
    public GameObject deathEffect;

    SpriteRenderer player;
    int shownHealth;

    private void Start()
    {
        IsDying = false;
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<SpriteRenderer>();
        shownHealth = PlayerStats.playerHealth;
        livesText.text = "x" + shownHealth;
    }

    void OnDestroy() => IsDying = false;

    void Update()
    {
        int health = PlayerStats.playerHealth;
        if (IsDying || health == shownHealth) return;

        bool hurt = health < shownHealth;
        shownHealth = health;
        livesText.text = "x" + health;

        if (health == 0)
            StartCoroutine(Die());
        else if (hurt)
            StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        CameraFollow.Shake(0.15f);
        for (int i = 0; i < 3; i++)
        {
            player.color = new Color(1f, 0.25f, 0.25f);
            yield return new WaitForSeconds(0.1f);
            player.color = Color.white;
            yield return new WaitForSeconds(0.1f);
        }
    }

    IEnumerator Die()
    {
        IsDying = true;
        GameSettings.FinishRun(ScoreCounter.instance.score, Time.timeSinceLevelLoad);
        SFX.PlaySound("playerDeath");
        CameraFollow.Shake(0.4f);
#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
        player.GetComponent<PlayerMovement>().enabled = false;
        player.GetComponent<Shooting>().enabled = false;
        player.GetComponent<Collider2D>().enabled = false;
        player.enabled = false;
        Instantiate(deathEffect, player.transform.position, Quaternion.identity);

        yield return new WaitForSeconds(1.2f); // let the death sound and explosion play out
        SceneManager.LoadScene("DeathScene");
    }
}
