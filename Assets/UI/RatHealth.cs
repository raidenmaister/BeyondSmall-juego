using UnityEngine;

public class RatHealth : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private string enemyName = "Rata";
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth = 100f;

    public string EnemyName => enemyName;
    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public float HealthPercent => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
    public bool IsDead => currentHealth <= 0f;

    public System.Action<float, float> OnHealthChanged;
    public System.Action OnDeath;
    /// <summary>Cualquier bicho que muere (estadisticas de la partida).</summary>
    public static System.Action<RatHealth> AlguienMurio;
    /// <summary>Permite a la IA reducir o anular el daño (armadura, enterrada...).</summary>
    public System.Func<float, float> DamageFilter;
    /// <summary>
    /// True mientras pega un arma que atraviesa caparazones (tenazas). Los DamageFilter solo ignoran su ARMADURA
    /// con esto; las inmunidades y mecanicas (gusano enterrado, Rey Rata sumergido, atragantarlo) siguen valiendo.
    /// </summary>
    public static bool RompeCorazas;
    /// <summary>Inmunidad global (Campana: jefes sellados hasta que llegue su mision). Ni las tenazas la atraviesan.</summary>
    public static System.Func<RatHealth, bool> Inmune;

    private void Awake()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
    }

    /// <summary>Devuelve el daño que entro de verdad (0 si la armadura o el estado lo anulo).</summary>
    public float TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return 0f;
        if (Inmune != null && Inmune(this)) return 0f;
        if (DamageFilter != null) amount = DamageFilter(amount);
        if (amount <= 0f) return 0f;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        MusicaJuego.Amenaza();          // hay pelea: musica de combate

        if (IsDead)
        {
            OnDeath?.Invoke();
            AlguienMurio?.Invoke(this);
        }
        return amount;
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>Escala la vida sin avisar a nadie (dificultad); no despierta jefes ni dispara eventos.</summary>
    public void EscalarVida(float k)
    {
        if (k <= 0f || Mathf.Approximately(k, 1f)) return;
        maxHealth *= k; currentHealth *= k;
    }

    /// <summary>Restaura la vida guardada sin disparar eventos.</summary>
    public void FijarVida(float actual)
    {
        currentHealth = Mathf.Clamp(actual, 0.01f, maxHealth);
    }

    public void SetHealth(float current, float max)
    {
        maxHealth = Mathf.Max(1f, max);
        currentHealth = Mathf.Clamp(current, 0f, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
}
