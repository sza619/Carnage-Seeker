using UnityEngine;

/// <summary>
/// One place for player input. Touch controls (see TouchControls) write into it on phones;
/// keyboard and mouse are read directly everywhere else.
/// </summary>
public static class GameInput
{
    // Aim assist: snaps a thumb-aimed shot to an enemy this close to the aim direction
    const float AssistAngle = 22f;
    const float AssistRange = 9f;
    const float FireThreshold = 0.25f;

    public static bool TouchMode;
    public static Vector2 MoveStick;
    public static Vector2 AimStick;
    static int reloadFrame = -1, powerFrame = -1, botPowerFrame = -1;

    // Bot mode (see BotPlayer): while the bot drives, these replace the player's input
    public static bool BotDriving;
    public static Vector2 BotMove, BotAim;
    public static bool BotFire;
    public static void BotPressPower() => botPowerFrame = Time.frameCount + 1;

    /// <summary>True while the person is touching a stick or using keys/mouse: they take over from the bot.</summary>
    public static bool HumanActive => TouchMode
        ? MoveStick.sqrMagnitude > 0.01f || AimStick.sqrMagnitude > 0.01f
        : Input.GetAxisRaw("Horizontal") != 0f || Input.GetAxisRaw("Vertical") != 0f || Input.GetMouseButton(0);

    // Button presses count for the frame after the touch, so every script sees them
    public static void PressReload() => reloadFrame = Time.frameCount + 1;
    public static void PressPower() => powerFrame = Time.frameCount + 1;

    public static void Clear()
    {
        MoveStick = AimStick = Vector2.zero;
        reloadFrame = powerFrame = botPowerFrame = -1;
    }

    public static Vector2 Move => BotDriving ? BotMove : TouchMode
        ? MoveStick
        : Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);

    public static bool Fire => BotDriving ? BotFire : TouchMode ? AimStick.magnitude > FireThreshold : Input.GetButton("Fire1");
    public static bool Reload => BotDriving ? false : TouchMode ? reloadFrame == Time.frameCount : Input.GetKeyDown(KeyCode.R);
    // The POWER button still works for the person while the bot drives
    public static bool Power => (BotDriving && botPowerFrame == Time.frameCount)
        || (TouchMode ? powerFrame == Time.frameCount : Input.GetButtonDown("Fire2"));

    /// <summary>World point the player is aiming at, or false to keep the current facing.</summary>
    public static bool TryGetAimPoint(Vector2 from, Camera cam, out Vector2 point)
    {
        if (BotDriving)
        {
            point = from + BotAim.normalized * AssistRange;
            return BotAim != Vector2.zero;
        }
        if (!TouchMode)
        {
            point = cam.ScreenToWorldPoint(Input.mousePosition);
            return true;
        }

        bool aiming = AimStick.magnitude > FireThreshold;
        Vector2 dir = aiming ? AimStick.normalized : MoveStick.normalized;
        point = from + dir * AssistRange;
        if (dir == Vector2.zero)
            return false;
        if (!aiming)
            return true;

        float best = AssistAngle;
        foreach (var enemy in Enemy.Alive)
        {
            Vector2 to = (Vector2)enemy.transform.position - from;
            float angle = Vector2.Angle(dir, to);
            if (to.magnitude < AssistRange && angle < best)
            {
                best = angle;
                point = enemy.transform.position;
            }
        }
        return true;
    }
}
