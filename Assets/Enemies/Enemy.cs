using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Enemy : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private int maxHealth = 1;

    [Header("Perseguição")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float detectionRange = 8f;
    [SerializeField] private string playerTag = "Player";

    [Header("Ataque por contato")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private int contactDamage = 1;
    [SerializeField] private float attackCooldown = 1f;

    [Header("Gravidade / queda")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float killHeightY = -20f;

    private int currentHealth;
    private Transform playerTransform;
    private PlayerHealth playerHealth;
    private float attackTimer;

    private float verticalVelocity;
    private float groundOffset; // distância do pivot até a base do collider

    // Ligado pelo ScytheThrow durante o puxão: enquanto true, a perseguição e a gravidade
    // pausam pra não brigar com o movimento do gancho (que também mexe em transform.position).
    public bool IsBeingPulled { get; set; }

    void Awake()
    {
        currentHealth = maxHealth;
        groundOffset = GetComponent<Collider>().bounds.extents.y;
    }

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }

        GameManager.Instance?.RegisterEnemy();
    }

    void OnDestroy()
    {
        GameManager.Instance?.UnregisterEnemy();
    }

    void Update()
    {
        attackTimer -= Time.deltaTime;

        if (IsBeingPulled) return;

        // Cair pra fora do mapa = eliminado (OnDestroy avisa o GameManager).
        if (transform.position.y < killHeightY)
        {
            Debug.Log(name + " caiu pra fora do mapa");
            Destroy(gameObject);
            return;
        }

        ApplyGravity();

        if (playerTransform == null) return;
        if (playerHealth != null && playerHealth.IsDead) return;

        ChaseAndAttack();
    }

    void ApplyGravity()
    {
        // Raycast pra baixo pra achar o chão logo abaixo do inimigo.
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundOffset + 0.2f, groundMask, QueryTriggerInteraction.Ignore))
        {
            // Assenta em cima do chão e zera a queda.
            Vector3 pos = transform.position;
            pos.y = hit.point.y + groundOffset;
            transform.position = pos;
            verticalVelocity = 0f;
        }
        else
        {
            // Sem chão por perto: cai.
            verticalVelocity += gravity * Time.deltaTime;
            transform.position += Vector3.up * verticalVelocity * Time.deltaTime;
        }
    }

    void ChaseAndAttack()
    {
        // Direção só no plano horizontal (não persegue "pra cima").
        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        // Só reage se o jogador estiver dentro do raio de detecção.
        if (distance > detectionRange) return;

        if (distance > attackRange)
        {
            Vector3 direction = toPlayer.normalized;
            transform.position += direction * moveSpeed * Time.deltaTime;
        }
        else if (attackTimer <= 0f && playerHealth != null)
        {
            attackTimer = attackCooldown;
            playerHealth.TakeDamage(contactDamage);
            Debug.Log(name + " atacou o jogador");
        }
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        Debug.Log($"{name} tomou {amount} de dano ({currentHealth}/{maxHealth})");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log(name + " morreu");
        Destroy(gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
