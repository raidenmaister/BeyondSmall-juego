using UnityEngine;

/// <summary>Proyectil lento y esquivable (acido de la oruga, telarana de la arana...).</summary>
public class EnemyProjectile : MonoBehaviour
{
    public Vector3 velocity;
    public float damage = 10f;
    public float slowMultiplier = 1f;
    public float slowSeconds = 0f;
    public string textoLento;     // lo que dice el efecto (null = telaraña)
    public float hitRadius = 1.0f;
    public float life = 4f;

    Transform player;
    PlayerHealth playerHealth;

    public static EnemyProjectile Spawn(Vector3 from, Vector3 target, float speed, float damage, Color color,
        float slowMultiplier = 1f, float slowSeconds = 0f, float size = 0.6f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "EnemyProjectile";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = from;
        go.transform.localScale = Vector3.one * size;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_EmissionColor")) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", color * 1.6f); }
        var rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.35f; trail.startWidth = size * 0.8f; trail.endWidth = 0f;
        trail.material = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = color; trail.endColor = new Color(color.r, color.g, color.b, 0f);

        var p = go.AddComponent<EnemyProjectile>();
        p.velocity = (target - from).normalized * speed;
        p.damage = damage; p.slowMultiplier = slowMultiplier; p.slowSeconds = slowSeconds;
        return p;
    }

    void Start()
    {
        var pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc != null) { player = pc.transform; playerHealth = pc.GetComponent<PlayerHealth>(); }
    }

    void Update()
    {
        Vector3 paso = velocity * Time.deltaTime;
        life -= Time.deltaTime;

        if (player != null)
        {
            Vector3 chest = player.position + Vector3.up * 1.0f;
            if ((chest - transform.position).sqrMagnitude <= hitRadius * hitRadius)
            {
                if (playerHealth != null && damage > 0f) playerHealth.TakeDamage(damage);
                if (slowSeconds > 0f) StatusEffects.Slow(slowMultiplier, slowSeconds, textoLento);
                Destroy(gameObject);
                return;
            }
        }

        // choca con el escenario (suelo, paredes, muebles). Antes se deshacia al bajar de y=0.1: bajo tierra
        // (la camara de la Reina Hormiga, el trono del Rey Rata) el acido y la basura morian al nacer.
        RaycastHit h;
        if (Choca(transform.position, paso, out h)) { Splat(h.point, h.normal.y > 0.5f); return; }
        transform.position += paso;
        if (life <= 0f)
        {
            bool suelo = Physics.Raycast(transform.position, Vector3.down, out h, 30f, ~0, QueryTriggerInteraction.Ignore);
            Splat(suelo ? h.point : transform.position, suelo);
        }
    }

    /// <summary>Lo primero solido en el camino que no sea un bicho (el que dispara) ni el jugador (ya se mira arriba).</summary>
    static bool Choca(Vector3 desde, Vector3 paso, out RaycastHit mejor)
    {
        mejor = default;
        float d = paso.magnitude;
        if (d < 0.0001f) return false;
        bool hay = false;
        foreach (var h in Physics.RaycastAll(desde, paso / d, d, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.GetComponentInParent<RatHealth>() != null || h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (!hay || h.distance < mejor.distance) { mejor = h; hay = true; }
        }
        return hay;
    }

    void Splat(Vector3 donde, bool mancha)
    {
        if (!mancha) { Destroy(gameObject); return; }
        // mancha en el suelo que se desvanece
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.position = donde + Vector3.up * 0.02f;
        go.transform.localScale = new Vector3(transform.localScale.x * 2.2f, 0.01f, transform.localScale.x * 2.2f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = GetComponent<Renderer>().sharedMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go, 2.5f);
        Destroy(gameObject);
    }
}
