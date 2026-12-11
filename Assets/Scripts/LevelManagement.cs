using System;
using UnityEngine;

/// <summary>Every few kills: new planet surface and a full heal.</summary>
public class LevelManagement : MonoBehaviour
{
    const int KillsPerLevel = 4;

    public static event Action<int> LevelChanged;

    public Sprite[] sprites;

    int level = 0;

    void Update()
    {
        int reached = ScoreCounter.instance.score / KillsPerLevel;
        if (reached == level || HPRemaining.IsDying) return;

        level = reached;
        GetComponent<SpriteRenderer>().sprite = sprites[level % sprites.Length];
        PlayerStats.playerHealth = PlayerStats.playerMaxHealth;
        LevelChanged?.Invoke(level + 1);
    }
}
