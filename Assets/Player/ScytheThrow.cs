using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class ScytheThrow : MonoBehaviour
{
    [SerializeField] private Transform throwOrigin;
    [SerializeField] private float throwRange = 25f;
    [SerializeField] private float throwRadius = 0.4f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private float throwCooldown = 1f;

    [Header("Mão (UI)")]
    [SerializeField] private Image handImage;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite throwSprite;
    [SerializeField] private float throwSpriteMinDuration = 0.2f;

    [Header("Tags")]
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private string grapplePointTag = "GrapplePoint";

    [Header("Puxar inimigo")]
    [SerializeField] private float enemyPullSpeed = 12f;
    [SerializeField] private float enemyStopDistance = 0.5f;
    [SerializeField] private float enemyHoldDistance = 2f;
    [SerializeField] private float enemyHoldHeight = 1f;

    [Header("Puxar o player (gancho)")]
    [SerializeField] private float grappleSpeed = 20f;
    [SerializeField] private float grappleStopDistance = 2.5f;
    [SerializeField] private float grappleSteerStrength = 6f;
    [SerializeField] private float grappleMomentumRetention = 0.7f;

    private CharacterController controller;
    private Player player;
    private float cooldownTimer;
    private bool isPulling;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        player = GetComponent<Player>();
    }

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (Mouse.current.rightButton.wasPressedThisFrame && cooldownTimer <= 0f && !isPulling)
        {
            cooldownTimer = throwCooldown;
            Throw();
            StartCoroutine(AnimateHandSprite());
        }
    }

    IEnumerator AnimateHandSprite()
    {
        if (handImage == null) yield break;

        handImage.sprite = throwSprite;

        yield return new WaitForSeconds(throwSpriteMinDuration);

        // Se acertou um gancho/inimigo, mantém a mão de arremesso até o puxão terminar.
        while (isPulling)
        {
            yield return null;
        }

        handImage.sprite = idleSprite;
    }

    void Throw()
    {
        if (!Physics.SphereCast(throwOrigin.position, throwRadius, throwOrigin.forward, out RaycastHit hit, throwRange, hitMask))
        {
            Debug.Log("Arremesso da foice não acertou nada");
            return;
        }

        if (hit.collider.CompareTag(enemyTag))
        {
            Debug.Log("Foice fisgou o inimigo: " + hit.collider.name);
            StartCoroutine(PullEnemy(hit.collider.transform));
        }
        else if (hit.collider.CompareTag(grapplePointTag))
        {
            Debug.Log("Foice fisgou o ponto de gancho: " + hit.collider.name);
            StartCoroutine(PullPlayer(hit.point));
        }
        else
        {
            Debug.Log("Arremesso acertou " + hit.collider.name + ", mas não é puxável");
        }
    }

    IEnumerator PullEnemy(Transform enemy)
    {
        isPulling = true;

        // Pausa a IA de perseguição do inimigo enquanto o gancho o controla, pra não brigarem.
        Enemy enemyComponent = enemy.GetComponent<Enemy>();
        if (enemyComponent != null) enemyComponent.IsBeingPulled = true;

        // Puxão estilo Roadhog/Ultrakill: o inimigo voa em linha reta 3D (incluindo o eixo Y)
        // até um ponto fixo à frente do player, na altura de enemyHoldHeight - nunca em direção
        // aos pés do player, o que era o que o fazia clipar no chão.
        while (enemy != null)
        {
            // Recalcula o alvo todo frame pra acompanhar se o player se mover/virar durante o puxão.
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 target = transform.position + forward * enemyHoldDistance + Vector3.up * enemyHoldHeight;

            if (Vector3.Distance(enemy.position, target) <= enemyStopDistance)
            {
                break;
            }

            enemy.position = Vector3.MoveTowards(enemy.position, target, enemyPullSpeed * Time.deltaTime);
            yield return null;
        }

        if (enemyComponent != null) enemyComponent.IsBeingPulled = false;

        isPulling = false;
        Debug.Log("Inimigo puxado até a frente do player");
    }

    IEnumerator PullPlayer(Vector3 destination)
    {
        isPulling = true;
        player.IsGrappling = true;

        Vector3 lastMoveDir = (destination - transform.position).normalized;

        while (Vector3.Distance(transform.position, destination) > grappleStopDistance)
        {
            Vector3 towardsDestination = (destination - transform.position).normalized * grappleSpeed;
            Vector3 steer = ReadSteerInput() * grappleSteerStrength;

            lastMoveDir = (towardsDestination + steer).normalized;
            controller.Move(lastMoveDir * grappleSpeed * Time.deltaTime);
            yield return null;
        }

        player.IsGrappling = false;

        // Solta um pouco antes do ponto (grappleStopDistance) e mantém parte da velocidade
        // que tinha no momento do release, em vez de simplesmente zerar tudo.
        Vector3 releaseVelocity = lastMoveDir * grappleSpeed * grappleMomentumRetention;
        player.SetVelocityForExternalControl(new Vector3(releaseVelocity.x, 0f, releaseVelocity.z), releaseVelocity.y);

        isPulling = false;
        Debug.Log("Player soltou o gancho com momentum");
    }

    Vector3 ReadSteerInput()
    {
        Vector2 input = Vector2.zero;
        Keyboard keyboard = Keyboard.current;

        if (keyboard.wKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed) input.y -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;

        return transform.right * input.x + transform.forward * input.y;
    }
}
