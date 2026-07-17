using UnityEngine;
using UnityEngine.InputSystem;

public class Crossbow : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private float fireRange = 50f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private float fireCooldown = 0.5f;
    [SerializeField] private int damage = 1;
    [SerializeField] private float bulletMinLifetime = 1f;
    [SerializeField] private float bulletMaxLifetime = 2f;

    private float cooldownTimer;

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (Mouse.current.leftButton.wasPressedThisFrame && cooldownTimer <= 0f)
        {
            Fire();
            cooldownTimer = fireCooldown;
        }
    }

    void Fire()
    {
        if (!Physics.Raycast(firePoint.position, firePoint.forward, out RaycastHit hit, fireRange, hitMask))
        {
            Debug.Log("Tiro da besta não acertou nada");
            return;
        }

        // Se acertou um inimigo, causa dano nele (a bala visual ainda é cravada abaixo).
        Enemy enemy = hit.collider.GetComponent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }

        // Pequeno afastamento da superfície pra evitar z-fighting visual.
        Vector3 position = hit.point + hit.normal * 0.01f;

        // Orienta pela direção do disparo (não pela normal da superfície), pra parecer
        // que a bala cravou seguindo o ângulo em que foi atirada.
        Quaternion rotation = Quaternion.LookRotation(firePoint.forward);

        GameObject bullet = Instantiate(bulletPrefab, position, rotation);
        Destroy(bullet, Random.Range(bulletMinLifetime, bulletMaxLifetime));
    }
}
