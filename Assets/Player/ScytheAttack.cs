using UnityEngine;
using UnityEngine.InputSystem;

public class ScytheAttack : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float reachDistance = 1.5f;
    [SerializeField] private Vector3 hitboxSize = new Vector3(1f, 1f, 1.5f);
    [SerializeField] private float attackCooldown = 0.6f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private int damage = 1;

    // Centro da caixa: à frente da câmera, na altura dos olhos, seguindo pra onde se olha.
    Vector3 HitboxCenter => cameraTransform.position + cameraTransform.forward * reachDistance;

    private float cooldownTimer;

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (Keyboard.current.fKey.wasPressedThisFrame && cooldownTimer <= 0f)
        {
            cooldownTimer = attackCooldown;
            Debug.Log("Ataque de foice executado");
            DoHitboxCheck();
        }
    }

    // Chamado direto pelo input por enquanto. Depois que a animação existir,
    // troque a chamada acima por um Animator.SetTrigger e deixe um Animation Event
    // chamar este método no exato frame do golpe.
    public void DoHitboxCheck()
    {
        Collider[] hits = Physics.OverlapBox(HitboxCenter, hitboxSize / 2f, cameraTransform.rotation, enemyLayers);

        foreach (Collider hit in hits)
        {
            Debug.Log("Foice acertou: " + hit.name);

            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (cameraTransform == null) return;
        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.TRS(HitboxCenter, cameraTransform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, hitboxSize);
    }
}
