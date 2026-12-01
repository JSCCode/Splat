using UnityEngine;

/// <summary>
/// Partículas baratas da gosma (sem ParticleSystem): respingos ao grudar,
/// estouro ao morrer (com tremida de tela), "puf" ao lançar e rastro no voo.
/// </summary>
public class Respingos : MonoBehaviour
{
    public Gosma gosma;
    public Color cor = new Color(1f, 0.48f, 0.78f);
    public int tamanhoDoEstoque = 80;
    [Tooltip("Material dos sprites. Vazio = material padrão.")]
    public Material material;

    private struct Gota
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector2 vel;
        public float vida, vidaTotal, tamanho, gravidade, alfa;
        public bool ativa;
    }

    private Gota[] gotas;
    private int proxima;
    private float relogioRastro;

    private void Start()
    {
        if (gosma == null) gosma = GetComponentInParent<Gosma>();
        var pai = new GameObject("Respingos").transform; // fora da gosma para não seguir o movimento dela
        gotas = new Gota[tamanhoDoEstoque];
        for (int i = 0; i < gotas.Length; i++)
        {
            var sr = new GameObject("Gota").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(pai, false);
            sr.sprite = GeradorDeSprites.Circulo();
            sr.sortingOrder = 9;
            if (material != null) sr.sharedMaterial = material;
            sr.enabled = false;
            gotas[i] = new Gota { t = sr.transform, sr = sr };
        }

        if (gosma != null)
        {
            gosma.Grudou += AoGrudar;
            gosma.Morreu += AoMorrer;
            gosma.Lancou += AoLancar;
        }
    }

    private void OnDestroy()
    {
        if (gosma == null) return;
        gosma.Grudou -= AoGrudar;
        gosma.Morreu -= AoMorrer;
        gosma.Lancou -= AoLancar;
    }

    private void AoGrudar(Vector2 normal)
    {
        Vector2 ponto = (Vector2)gosma.transform.position - normal * 0.45f;
        Emitir(ponto, normal, 9, 2.5f, 6f, 75f, 0.12f, 0.45f);
    }

    private void AoMorrer()
    {
        Emitir(gosma.transform.position, Vector2.up, 22, 4f, 11f, 180f, 0.14f, 0.8f);
        CameraAjuste.Tremer(0.35f);
    }

    private void AoLancar()
    {
        Vector2 v = gosma.Rb.linearVelocity;
        Vector2 tras = v.sqrMagnitude > 0.01f ? -v.normalized : Vector2.down;
        Emitir(gosma.transform.position, tras, 6, 1.5f, 4f, 40f, 0.1f, 0.35f);
    }

    private void Update()
    {
        if (gotas == null) return;

        // Rastro enquanto voa
        if (gosma != null && !gosma.Grudada && !gosma.Morta && gosma.Rb.linearVelocity.sqrMagnitude > 4f)
        {
            relogioRastro -= Time.deltaTime;
            if (relogioRastro <= 0f)
            {
                relogioRastro = 0.035f;
                Soltar(gosma.transform.position, Vector2.zero, 0.22f, 0.35f, 0f, 0.35f);
            }
        }

        float dt = Time.deltaTime;
        for (int i = 0; i < gotas.Length; i++)
        {
            if (!gotas[i].ativa) continue;
            ref Gota g = ref gotas[i];
            g.vida -= dt;
            if (g.vida <= 0f)
            {
                g.ativa = false;
                g.sr.enabled = false;
                continue;
            }
            g.vel += Vector2.down * g.gravidade * dt;
            g.t.position += (Vector3)(g.vel * dt);
            float k = g.vida / g.vidaTotal;
            g.t.localScale = Vector3.one * g.tamanho * Mathf.Lerp(0.2f, 1f, k);
            g.sr.color = new Color(cor.r, cor.g, cor.b, Mathf.Clamp01(k * 1.4f) * g.alfa);
        }
    }

    private void Emitir(Vector2 origem, Vector2 direcao, int quantidade, float velMin, float velMax, float espalhamento, float tamMin, float tamMax)
    {
        float angBase = Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg;
        for (int i = 0; i < quantidade; i++)
        {
            float ang = (angBase + Random.Range(-espalhamento, espalhamento)) * Mathf.Deg2Rad;
            var vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(velMin, velMax);
            Soltar(origem, vel, Random.Range(tamMin, tamMax), Random.Range(0.35f, 0.7f), 20f, 1f);
        }
    }

    private void Soltar(Vector2 posicao, Vector2 vel, float tamanho, float vida, float gravidade, float alfa)
    {
        ref Gota g = ref gotas[proxima];
        proxima = (proxima + 1) % gotas.Length;
        g.ativa = true;
        g.t.position = posicao;
        g.vel = vel;
        g.vida = g.vidaTotal = vida;
        g.tamanho = tamanho;
        g.gravidade = gravidade;
        g.alfa = alfa;
        g.sr.enabled = true;
        g.sr.color = new Color(cor.r, cor.g, cor.b, alfa);
        g.t.localScale = Vector3.one * tamanho;
    }
}
