using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public enum State { Playing, Won, Lost }

    // Ponto de acesso único: inimigos, HUD etc. usam GameManager.Instance sem precisar de referência manual.
    public static GameManager Instance { get; private set; }

    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private float levelTime = 60f;

    private int enemiesAlive;
    private bool anyEnemyRegistered;
    private float timeRemaining;

    public State CurrentState { get; private set; } = State.Playing;
    public int EnemiesAlive => enemiesAlive;
    public float TimeRemaining => timeRemaining;

    void Awake()
    {
        Instance = this;
        timeRemaining = levelTime;
        Time.timeScale = 1f; // garante estado normal ao (re)carregar a cena
    }

    void Start()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDeath += HandlePlayerDeath;
        }
    }

    void OnDestroy()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDeath -= HandlePlayerDeath;
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Update()
    {
        if (CurrentState != State.Playing) return;

        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            Lose("Tempo esgotado - a fase te consumiu");
        }
    }

    // Chamado pelo Enemy.Start / Enemy.OnDestroy.
    public void RegisterEnemy()
    {
        enemiesAlive++;
        anyEnemyRegistered = true;
    }

    public void UnregisterEnemy()
    {
        enemiesAlive--;

        if (CurrentState == State.Playing && anyEnemyRegistered && enemiesAlive <= 0)
        {
            Win();
        }
    }

    void Win()
    {
        CurrentState = State.Won;
        Debug.Log("VITÓRIA - todos os inimigos foram eliminados");
        EndGame();
    }

    void Lose(string reason)
    {
        CurrentState = State.Lost;
        Debug.Log("DERROTA - " + reason);
        EndGame();
    }

    void HandlePlayerDeath()
    {
        if (CurrentState == State.Playing)
        {
            Lose("Jogador morreu");
        }
    }

    void EndGame()
    {
        Time.timeScale = 0f; // congela o jogo por trás do painel de fim
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Ligado ao botão "Reiniciar" da UI (via HUD).
    public void RestartLevel()
    {
        Time.timeScale = 1f; // precisa restaurar ANTES de recarregar, senão a nova cena nasce congelada
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
