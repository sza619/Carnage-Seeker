using UnityEngine;

public class SFX : MonoBehaviour
{
    public static AudioClip firing, enemyDeath, playerDeath;
    static AudioSource audioSrc;

    void Awake()
    {
        firing = Resources.Load<AudioClip>("player_shoot");
        enemyDeath = Resources.Load<AudioClip>("enemy_death");
        playerDeath = Resources.Load<AudioClip>("player_death");
        audioSrc = GetComponent<AudioSource>();
    }

    public static void PlaySound(string clip)
    {
        if (audioSrc == null || !GameSettings.SfxOn) return;
        switch (clip)
        {
            case "firing":
                audioSrc.PlayOneShot(firing);
                break;
            case "enemyDeath":
                audioSrc.PlayOneShot(enemyDeath);
                break;
            case "playerDeath":
                audioSrc.PlayOneShot(playerDeath);
                break;
        }
    }
}
