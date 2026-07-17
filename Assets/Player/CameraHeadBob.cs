using UnityEngine;

// Fica na própria Main Camera (filha do Player).
public class CameraHeadBob : MonoBehaviour
{
    [SerializeField] private float bobFrequency = 10f;
    [SerializeField] private float bobAmplitude = 0.05f;
    [SerializeField] private float smoothSpeed = 12f;
    [SerializeField] private float minSpeedToBob = 0.5f;

    private Player player;
    private float bobTimer;
    private float currentBobOffset;

    void Start()
    {
        player = GetComponentInParent<Player>();
    }

    void Update()
    {
        bool shouldBob = player.IsGrounded
            && !player.IsSliding
            && !player.IsDashing
            && !player.IsGrappling
            && player.HorizontalVelocity.magnitude > minSpeedToBob;

        float targetOffset = 0f;

        if (shouldBob)
        {
            bobTimer += Time.deltaTime * bobFrequency;
            targetOffset = Mathf.Sin(bobTimer) * bobAmplitude;
        }
        else
        {
            // Zera o timer parado/fora do chão/em outra mecânica, pra sempre recomeçar
            // o balanço do zero na próxima vez que voltar a andar.
            bobTimer = 0f;
        }

        currentBobOffset = Mathf.Lerp(currentBobOffset, targetOffset, smoothSpeed * Time.deltaTime);

        // Nunca lê a própria posição anterior como base - sempre parte da altura "oficial"
        // que o Player define (em pé ou agachado), evitando conflito com o SetCrouch dele.
        Vector3 pos = transform.localPosition;
        pos.y = player.CurrentCameraBaseY + currentBobOffset;
        transform.localPosition = pos;
    }
}
