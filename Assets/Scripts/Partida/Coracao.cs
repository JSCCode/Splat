using UnityEngine;

/// <summary>
/// Coração: dá +1 vida ao ser tocado pela gosma em voo. Fica num caminho
/// alternativo e arriscado da fase. Some depois de pego (não volta se a gosma morrer).
/// O sprite em forma de coração é gerado por código.
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public class Coracao : MonoBehaviour
{
    public Color cor = new Color(1f, 0.32f, 0.52f);
    public float pulsacao = 0.15f;
    [Tooltip("Material do sprite. Vazio = material padrão de sprite.")]
    public Material material;

    private Vector3 escalaBase;
    private bool coletado;

    private void Awake()
    {
        escalaBase = transform.localScale;
        GetComponent<CircleCollider2D>().isTrigger = true;

        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = CriarSpriteCoracao();
        sr.color = cor;
        sr.sortingOrder = 6;
        if (material != null) sr.sharedMaterial = material;
    }

    private void Update()
    {
        // "Batimento": dois pulsos rápidos e uma pausa.
        float t = Mathf.Repeat(Time.time, 1.2f);
        float batida = Mathf.Max(Mathf.Exp(-40f * (t - 0.1f) * (t - 0.1f)), 0.7f * Mathf.Exp(-40f * (t - 0.35f) * (t - 0.35f)));
        transform.localScale = escalaBase * (1f + pulsacao * batida);
    }

    // O sprite só é criado ao dar Play; no editor, mostra onde o coração está.
    private void OnDrawGizmos()
    {
        Gizmos.color = cor;
        Gizmos.DrawWireSphere(transform.position, 0.5f * transform.lossyScale.x);
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (coletado || outro.GetComponentInParent<Gosma>() == null) return;
        coletado = true;
        if (GerenciadorFase.Atual != null) GerenciadorFase.Atual.ColetarCoracao();
        else Partida.GanharVida();
        Destroy(gameObject);
    }

    private static Sprite CriarSpriteCoracao()
    {
        const int tam = 64;
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int py = 0; py < tam; py++)
        for (int px = 0; px < tam; px++)
        {
            // Curva implícita do coração: (x² + y² - 1)³ - x²y³ <= 0
            float x = (px + 0.5f) / tam * 2.6f - 1.3f;
            float y = (py + 0.5f) / tam * 2.6f - 1.4f;
            float f = Mathf.Pow(x * x + y * y - 1f, 3f) - x * x * y * y * y;
            float a = Mathf.Clamp01(-f * 40f + 0.5f); // borda suave
            tex.SetPixel(px, py, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), tam);
    }
}
