using System;
using UnityEngine;

/// <summary>
/// Física e regras da gosma: grudar, lançar, morrer e reaparecer.
/// A gosma é um único corpo físico; a deformação é só visual (VisualGosma).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class Gosma : MonoBehaviour
{
    [Header("Lançamento")]
    [Tooltip("Velocidade ganha por unidade de arrasto.")]
    public float forcaPorUnidade = 6f;
    [Tooltip("Arrasto máximo considerado (em unidades do mundo).")]
    public float arrastoMaximo = 3f;
    [Tooltip("Arrastos menores que isto cancelam o lançamento (evita cliques acidentais).")]
    public float arrastoMinimo = 0.35f;
    [Tooltip("Tempo após o lançamento em que a gosma não gruda na superfície que está deixando.")]
    public float tempoSemGrudar = 0.1f;

    [Header("Superfícies")]
    [Tooltip("Fração da velocidade mantida ao quicar numa superfície elástica.")]
    public float quique = 0.9f;

    [Header("Morte")]
    [Tooltip("Abaixo desta altura a gosma caiu no vazio.")]
    public float alturaMinima = -20f;
    [Tooltip("Se ligado, a própria gosma reaparece ao morrer. Desligue quando o GameManager controlar as vidas.")]
    public bool reaparecerAutomaticamente = true;
    [Tooltip("Segundos entre morrer e reaparecer.")]
    public float atrasoParaReaparecer = 0.5f;
    [Tooltip("Distância mínima (além do raio) entre um ponto seguro e qualquer espinho.")]
    public float folgaDoEspinho = 0.6f;

    public Rigidbody2D Rb { get; private set; }
    public bool Grudada { get; private set; }
    public bool Morta => morta;
    public Vector2 NormalDaSuperficie { get; private set; } = Vector2.up;
    public int Lancamentos { get; private set; }

    public event Action Lancou;
    public event Action<Vector2> Grudou;
    public event Action Morreu;

    private Vector2 velocidadeAnterior;
    private float horaDoLancamento = -1f;
    private Collider2D superficieDeixada;
    private Vector2 pontoSeguro;
    private Vector2 normalSegura = Vector2.up;
    private bool morta;

    private CircleCollider2D corpo;

    private void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        corpo = GetComponent<CircleCollider2D>();
        Rb.freezeRotation = true;
        Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        pontoSeguro = transform.position;
    }

    private void FixedUpdate()
    {
        velocidadeAnterior = Rb.linearVelocity;
    }

    private void Update()
    {
        if (!Grudada && !morta && transform.position.y < alturaMinima)
            Morrer();
    }

    // ---------- Lançamento ----------

    /// <summary>Converte o arrasto do jogador (em unidades) na velocidade de lançamento.
    /// Retorna zero se o arrasto for pequeno demais.</summary>
    public Vector2 CalcularVelocidade(Vector2 arrasto)
    {
        if (arrasto.magnitude < arrastoMinimo) return Vector2.zero;
        return Vector2.ClampMagnitude(arrasto, arrastoMaximo) * forcaPorUnidade;
    }

    /// <summary>Lança a gosma. Só funciona se ela estiver grudada.</summary>
    public bool Lancar(Vector2 velocidade)
    {
        if (!Grudada || morta || velocidade == Vector2.zero) return false;

        Grudada = false;
        Rb.bodyType = RigidbodyType2D.Dynamic;
        Rb.linearVelocity = velocidade;
        horaDoLancamento = Time.time;
        Lancamentos++;
        Lancou?.Invoke();
        return true;
    }

    // ---------- Colisões ----------

    private void OnCollisionEnter2D(Collision2D colisao) => TratarColisao(colisao, true);
    private void OnCollisionStay2D(Collision2D colisao) => TratarColisao(colisao, false);

    private void TratarColisao(Collision2D colisao, bool primeiroContato)
    {
        if (Grudada || morta) return;

        var superficie = colisao.collider.GetComponentInParent<Superficie>();
        if (superficie == null) return;

        Vector2 normal = colisao.GetContact(0).normal;

        switch (superficie.tipo)
        {
            case TipoSuperficie.Espinho:
                Morrer();
                break;

            case TipoSuperficie.Normal:
                // Logo após o lançamento, ignora a superfície de onde saiu.
                bool recemLancada = Time.time - horaDoLancamento < tempoSemGrudar;
                if (recemLancada && colisao.collider == superficieDeixada) return;
                Grudar(normal, colisao.collider);
                break;

            case TipoSuperficie.Elastica:
                if (primeiroContato)
                    Rb.linearVelocity = Vector2.Reflect(velocidadeAnterior, normal) * quique;
                break;

            case TipoSuperficie.Gelo:
                // Física normal: a gosma escorrega até encontrar outra superfície.
                break;
        }
    }

    private void Grudar(Vector2 normal, Collider2D superficie)
    {
        // Encostou numa superfície normal e num espinho ao mesmo tempo: o espinho vence.
        if (EspinhoPorPerto(0.02f))
        {
            Morrer();
            return;
        }

        Grudada = true;
        NormalDaSuperficie = normal;
        superficieDeixada = superficie;

        Rb.linearVelocity = Vector2.zero;
        Rb.angularVelocity = 0f;
        Rb.bodyType = RigidbodyType2D.Kinematic;
        Rb.linearVelocity = Vector2.zero;

        // Ponto seguro para reaparecer: superfície parada (sem Rigidbody2D)
        // e longe de espinhos, senão a gosma renasceria morrendo de novo.
        if (superficie.attachedRigidbody == null && !EspinhoPorPerto(folgaDoEspinho))
        {
            pontoSeguro = Rb.position;
            normalSegura = normal;
        }

        Grudou?.Invoke(normal);
    }

    // ---------- Morte ----------

    public void Morrer()
    {
        if (morta) return;
        morta = true;
        Grudada = false;

        // Congela e desliga a colisão enquanto está morta.
        Rb.bodyType = RigidbodyType2D.Kinematic;
        Rb.linearVelocity = Vector2.zero;
        corpo.enabled = false;

        Morreu?.Invoke();
        if (reaparecerAutomaticamente) Invoke(nameof(Reaparecer), atrasoParaReaparecer);
    }

    /// <summary>Volta para o último ponto seguro, já grudada.</summary>
    public void Reaparecer()
    {
        CancelInvoke(nameof(Reaparecer));
        morta = false;
        corpo.enabled = true;
        Rb.bodyType = RigidbodyType2D.Kinematic;
        Rb.linearVelocity = Vector2.zero;
        Rb.position = pontoSeguro;
        transform.position = pontoSeguro;
        Grudada = true;
        NormalDaSuperficie = normalSegura;
        superficieDeixada = null;
        Grudou?.Invoke(normalSegura);
    }

    /// <summary>Há algum espinho a menos de 'folga' da borda da gosma?</summary>
    private bool EspinhoPorPerto(float folga)
    {
        float raio = corpo.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);
        foreach (var c in Physics2D.OverlapCircleAll(Rb.position, raio + folga))
        {
            if (c == corpo || c.isTrigger) continue;
            var s = c.GetComponentInParent<Superficie>();
            if (s != null && s.tipo == TipoSuperficie.Espinho) return true;
        }
        return false;
    }
}
