using System.Collections;
using UnityEngine;

public class Shooting : MonoBehaviour
{
    const float PowerActiveTime = 3f;

    public float bulletForce = 20f;
    public GameObject bluebulletPrefab;
    [SerializeField]
    private GameObject activatePowerUp;
    public Transform firePoint;

    int shotsFired;
    float timeToFire;
    float reloadStart;
    float powerStart = -100f;
    Camera cam;

    // Read by the on-screen controls
    public int ClipSize => PlayerStats.playerClipSize;
    public int AmmoLeft => Mathf.Max(0, ClipSize - shotsFired);
    public bool IsReloading { get; private set; }
    public float ReloadProgress => Mathf.Clamp01((Time.time - reloadStart) / PlayerStats.playerReloadTime);
    public bool IsPoweredUp => Time.time - powerStart < PowerActiveTime;
    // The power-up costs a life, so never let it take the last one
    public bool CanPowerUp => PlayerStats.playerHealth > 1
        && Time.time - powerStart >= PowerActiveTime + PlayerStats.playerPowerUpCooldown;
    // Drains while active, refills during the cooldown
    public float PowerProgress => IsPoweredUp
        ? 1f - (Time.time - powerStart) / PowerActiveTime
        : Mathf.Clamp01((Time.time - powerStart - PowerActiveTime) / PlayerStats.playerPowerUpCooldown);

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (PauseMenus.GameIsPaused) return;

        if (GameInput.Power && CanPowerUp)
        {
            GameObject effect = Instantiate(activatePowerUp, transform.position, Quaternion.identity, transform);
            effect.GetComponent<ParticleSystem>().Play();
            Destroy(effect, PowerActiveTime);
            powerStart = Time.time;
            PlayerStats.playerHealth -= 1;
        }

        if (IsReloading) return;

        if (shotsFired >= ClipSize || (GameInput.Reload && shotsFired > 0))
        {
            StartCoroutine(Reload());
            return;
        }

        if (GameInput.Fire && Time.time > timeToFire)
        {
            timeToFire = Time.time + 1f / PlayerStats.playerFireRate;
            Shoot();
            if (IsPoweredUp) shotsFired = 0; // free ammo while powered up
            else shotsFired++;
        }
    }

    void Shoot()
    {
        SFX.PlaySound("firing");

        float dmg = PlayerStats.playerDamage;
        if (IsPoweredUp) dmg *= 3f;
        if (Random.Range(0, 100) < PlayerStats.playerCritChance) dmg *= Random.Range(2f, 3f);

        GameObject bullet = Instantiate(bluebulletPrefab, firePoint.position, firePoint.rotation);
        bullet.GetComponent<Bullet>().damage = (int)dmg;
        bullet.GetComponent<Rigidbody2D>().AddForce(AimDirection() * bulletForce, ForceMode2D.Impulse);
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
