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
    int shownHealth, shownMax;

    private void Start()
    {
        IsDying = false;
        GameHud.Outlined(livesText);
        player = GameObject.FindGameObjectWithTag("Player").GetComponent<SpriteRenderer>();
        shownHealth = PlayerStats.playerHealth;
        Show();
        PlayerStats.ShieldHit += OnShieldHit;
    }

    void OnDestroy()
    {
        IsDying = false;
        PlayerStats.ShieldHit -= OnShieldHit;
    }

    void Show()
    {
        shownMax = PlayerStats.playerMaxHealth;
        livesText.text = "x" + shownHealth + "<size=60%><color=#FFFFFF88>/" + shownMax + "</color></size>";
    }

    void Update()
    {
        int health = PlayerStats.playerHealth;
        if (IsDying || (health == shownHealth && shownMax == PlayerStats.playerMaxHealth)) return;

        bool hurt = health < shownHealth;
        shownHealth = health;
        Show();

        if (health == 0)
            StartCoroutine(Die());
        else if (hurt)
            StartCoroutine(Flash());
    }

    void OnShieldHit()
    {
        SFX.Play(SFX.Shield);
        Juice.Ring(player.transform.position, new Color(0.4f, 0.75f, 1f), 1.3f, 2.2f, 0.3f);
        Haptics.Pulse(20);
    }

    IEnumerator Flash()
    {
        SFX.Play(SFX.Hurt, 0.7f);
        CameraFollow.Shake(0.15f);
        Haptics.Pulse(50);
        for (int i = 0; i < 4; i++)
        {
            player.color = new Color(1f, 0.25f, 0.25f, 0.8f);
            yield return new WaitForSeconds(0.1f);
            player.color = Color.white;
            yield return new WaitForSeconds(0.1f);
        }
    }

    IEnumerator Die()
    {
        IsDying = true;
        GameSettings.FinishRun(ScoreCounter.instance.score, LevelManagement.RunTime, LevelManagement.Level, LevelManagement.BankedCoins, BotPlayer.UsedThisRun);
        SFX.PlaySound("playerDeath");
        SFX.Play(SFX.BigExplode, 0.7f);
        CameraFollow.Shake(0.4f);
        Haptics.Pulse(300);
        player.GetComponent<PlayerMovement>().enabled = false;
        player.GetComponent<Shooting>().enabled = false;
        player.GetComponent<Collider2D>().enabled = false;
        player.enabled = false;
        Instantiate(deathEffect, player.transform.position, Quaternion.identity);
        Juice.Explosion(player.transform.position, GameSettings.CurrentSkin.color, 1.6f);

        yield return new WaitForSeconds(1.4f); // let the death sound and explosion play out
        SceneManager.LoadScene("DeathScene");
    }
}
