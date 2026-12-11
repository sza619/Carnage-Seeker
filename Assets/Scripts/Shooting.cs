using System.Collections;
using UnityEngine;

public class Shooting : MonoBehaviour
{
    const float OverdriveTime = 4f;
    const float TripleSpread = 12f;

    public float bulletForce = 20f;
    public GameObject bluebulletPrefab;
    [SerializeField]
    private GameObject activatePowerUp;
    public Transform firePoint;

    int shotsFired;
    float timeToFire;
    float reloadStart;
    float overdriveStart = -100f;
    Camera cam;
    Color trailColor;
    Material trailMaterial;

    // Read by the HUD and the on-screen controls
    public int ClipSize => PlayerStats.playerClipSize;
    public int AmmoLeft => Mathf.Max(0, ClipSize - shotsFired);
    public bool IsReloading { get; private set; }
    public float ReloadProgress => Mathf.Clamp01((Time.time - reloadStart) / PlayerStats.playerReloadTime);
    public bool IsPoweredUp => Time.time - overdriveStart < OverdriveTime;
    public bool CanPowerUp => !IsPoweredUp && PowerUps.OverdriveCharge >= PlayerStats.playerOverdriveKills;
    /// <summary>Fills up with kills, then drains while overdrive is running.</summary>
    public float PowerProgress => IsPoweredUp
        ? 1f - (Time.time - overdriveStart) / OverdriveTime
        : Mathf.Clamp01(PowerUps.OverdriveCharge / (float)PlayerStats.playerOverdriveKills);

    void Start()
    {
        cam = Camera.main;
        trailColor = GameSettings.CurrentSkin.color;
        trailMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    void Update()
    {
        if (PauseMenus.GameIsPaused || UpgradeScreen.IsOpen) return;

        if (GameInput.Power && CanPowerUp)
        {
            GameObject effect = Instantiate(activatePowerUp, transform.position, Quaternion.identity, transform);
            effect.GetComponent<ParticleSystem>().Play();
            Destroy(effect, OverdriveTime);
            overdriveStart = Time.time;
            PowerUps.OverdriveCharge = 0;
            SFX.Play(SFX.PowerUp);
            Juice.Ring(transform.position, UIKit.Orange, 0.5f, 4f, 0.5f);
            Haptics.Pulse(60);
        }

        if (IsReloading) return;

        if (shotsFired >= ClipSize || (GameInput.Reload && shotsFired > 0))
        {
            StartCoroutine(Reload());
            return;
        }

        float rate = PlayerStats.playerFireRate * (PowerUps.Rapid ? 2.2f : 1f) * (IsPoweredUp ? 1.5f : 1f);
        if (GameInput.Fire && Time.time > timeToFire)
        {
            timeToFire = Time.time + 1f / rate;
            Shoot();
            // Ammo is free while overdrive or rapid fire is running
            if (!IsPoweredUp && !PowerUps.Rapid) shotsFired++;
        }
    }

    void Shoot()
    {
        SFX.PlaySound("firing");
        Vector2 aim = AimDirection();
        Juice.Flash(firePoint.position, new Color(0.6f, 1f, 1f, 0.9f), 0.45f);
        CameraFollow.Kick(-aim * 0.06f);

        if (PowerUps.Triple)
        {
            Fire(Quaternion.Euler(0, 0, TripleSpread) * aim);
            Fire(Quaternion.Euler(0, 0, -TripleSpread) * aim);
        }
        Fire(aim);
    }

    void Fire(Vector2 direction)
    {
        float dmg = PlayerStats.playerDamage * (IsPoweredUp ? 2.5f : 1f);
        bool crit = Random.Range(0, 100) < PlayerStats.playerCritChance;
        if (crit) dmg *= Random.Range(2f, 2.5f);

        GameObject bullet = Instantiate(bluebulletPrefab, firePoint.position, firePoint.rotation);
        var b = bullet.GetComponent<Bullet>();
        b.damage = dmg;
        b.crit = crit;
        if (IsPoweredUp) bullet.GetComponent<SpriteRenderer>().color = new Color(1f, 0.8f, 0.3f);
        bullet.GetComponent<Rigidbody2D>().AddForce(direction * bulletForce, ForceMode2D.Impulse);

        // The bullet prefab already carries a TrailRenderer: restyle it in the robot's colour
        var trail = bullet.GetComponent<TrailRenderer>();
        if (!trail) trail = bullet.AddComponent<TrailRenderer>();
        trail.material = trailMaterial;
        trail.time = 0.1f;
        trail.widthMultiplier = 0.12f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.startColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0.7f);
        trail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0f);
        trail.sortingOrder = 4;
    }

    // The barrel sits on the robot's right arm, so shooting straight ahead passes to the side
    // of whatever the player aims at. Converge on the aim point instead.
    Vector2 AimDirection()
    {
        if (GameInput.TryGetAimPoint(transform.position, cam, out Vector2 aim)
            && Vector2.Distance(aim, transform.position) > 1.2f)
            return (aim - (Vector2)firePoint.position).normalized;
        return firePoint.up;
    }

    IEnumerator Reload()
    {
        IsReloading = true;
        reloadStart = Time.time;
        yield return new WaitForSeconds(PlayerStats.playerReloadTime);
        shotsFired = 0;
        IsReloading = false;
    }
}
