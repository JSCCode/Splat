using UnityEngine;

/// <summary>
/// Squash & stretch barato: só muda a escala e a rotação do sprite (objeto filho).
/// Estica na mira e no voo, achata ao grudar.
/// </summary>
public class VisualGosma : MonoBehaviour
{
    public Gosma gosma;
    public LancadorGosma lancador;

    [Header("Intensidade")]
    public float esticarNaMira = 0.35f;
    public float esticarNoVoo = 0.3f;
    public float achatarAoGrudar = 0.4f;

    [Header("Tempo")]
    [Tooltip("Quanto maior, mais rápido a forma acompanha o alvo.")]
    public float suavidade = 14f;
    [Tooltip("Velocidade com que o achatamento do impacto volta ao normal.")]
    public float recuperacao = 2.5f;
    [Tooltip("Velocidade de voo que gera o esticamento máximo.")]
    public float velocidadeDeReferencia = 18f;

    private float achatamento;
    private Vector2 escala = Vector2.one;
    private Vector3 escalaBase;
    private SpriteRenderer sprite;

    private void Awake()
    {
        escalaBase = transform.localScale;
        if (gosma == null) gosma = GetComponentInParent<Gosma>();
        if (lancador == null) lancador = GetComponentInParent<LancadorGosma>();

        // Corpo com sombreado e reflexo, gerado por código.
        var corpo = GetComponent<SpriteRenderer>();
        if (corpo != null) corpo.sprite = GeradorDeSprites.Bola();
    }

    private void OnEnable()
    {
        if (gosma != null) gosma.Grudou += AoGrudar;
    }

    private void OnDisable()
    {
        if (gosma != null) gosma.Grudou -= AoGrudar;
    }

    private void AoGrudar(Vector2 normal) => achatamento = achatarAoGrudar;

    private void LateUpdate()
    {
        if (gosma == null) return;

        // Some enquanto está morta, esperando para reaparecer.
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) sprite.enabled = !gosma.Morta;
        if (gosma.Morta) return;

        Vector2 direcao;
        float k; // >0 estica na direção, <0 achata

        if (lancador != null && lancador.Mirando && lancador.ArrastoAtual.sqrMagnitude > 0.0001f)
        {
            direcao = lancador.ArrastoAtual.normalized;
            k = esticarNaMira * Mathf.Clamp01(lancador.ArrastoAtual.magnitude / gosma.arrastoMaximo);
        }
        else if (!gosma.Grudada)
        {
            Vector2 v = gosma.Rb.linearVelocity;
            direcao = v.sqrMagnitude > 0.01f ? v.normalized : Vector2.up;
            k = esticarNoVoo * Mathf.Clamp01(v.magnitude / velocidadeDeReferencia);
        }
        else
        {
            direcao = gosma.NormalDaSuperficie;
            k = -achatamento;
        }

        achatamento = Mathf.MoveTowards(achatamento, 0f, recuperacao * Time.deltaTime);

        // Mantém a área: estica de um lado, afina do outro.
        var alvo = new Vector2(1f + k, 1f / (1f + k));
        escala = Vector2.Lerp(escala, alvo, 1f - Mathf.Exp(-suavidade * Time.deltaTime));

        float angulo = Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg;
        transform.localRotation = Quaternion.Euler(0f, 0f, angulo);
        transform.localScale = new Vector3(escalaBase.x * escala.x, escalaBase.y * escala.y, escalaBase.z);

        // Achatada contra a superfície: desloca o sprite para encostar nela.
        // (O sprite tem 1 unidade de diâmetro, então o raio é metade da escala.)
        float raio = 0.5f * escalaBase.x;
        Vector2 deslocamento = k < 0f ? -direcao * raio * (1f - escala.x) : Vector2.zero;
        transform.localPosition = deslocamento;
    }
}
