using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Textos")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text enemiesText;
    [SerializeField] private TMP_Text timeText;

    [Header("Painel de fim")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitleText;
    [SerializeField] private Button restartButton;

    void Start()
    {
        if (endPanel != null) endPanel.SetActive(false);

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(() => GameManager.Instance.RestartLevel());
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (healthText != null && playerHealth != null)
        {
            healthText.text = $"Vida: {playerHealth.CurrentHealth}/{playerHealth.MaxHealth}";
        }

        if (enemiesText != null)
        {
            enemiesText.text = $"Inimigos: {gm.EnemiesAlive}";
        }

        if (timeText != null)
        {
            timeText.text = $"Tempo: {Mathf.CeilToInt(gm.TimeRemaining)}";
        }

        UpdateEndPanel(gm.CurrentState);
    }

    void UpdateEndPanel(GameManager.State state)
    {
        if (endPanel == null) return;

        bool ended = state != GameManager.State.Playing;
        endPanel.SetActive(ended);

        if (ended && endTitleText != null)
        {
            endTitleText.text = state == GameManager.State.Won ? "VITÓRIA" : "DERROTA";
        }
    }
}
