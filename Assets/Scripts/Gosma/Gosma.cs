using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Física e regras da gosma: grudar, lançar, morrer e reaparecer.
/// A gosma é um único corpo físico; a deformação é só visual (VisualGosma).
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class Gosma : MonoBehaviour
{
    [Header("Lançamento")]
    [Tooltip("Distância máxima do pulo em terreno plano, com puxão máximo a 45°. " +
             "A altura máxima (pulo reto para cima) é metade disto.")]
    public float alcanceMaximo = 14.7f;
    [Tooltip("Rapidez do voo: multiplica a gravidade só da gosma. A velocidade do lançamento é calculada " +
             "a partir do alcance, então mudar isto deixa o voo mais rápido ou mais lento SEM mudar o alcance.")]
    public float escalaGravidade = 2f;
    [Tooltip("Arrasto máximo considerado (em unidades do mundo).")]
    public float arrastoMaximo = 3f;
    [Tooltip("Arrastos menores que isto cancelam o lançamento (evita cliques acidentais).")]
    public float arrastoMinimo = 0.35f;
    [Tooltip("Tempo após o lançamento em que a gosma não gruda nas superfícies que está deixando.")]
    public float tempoSemGrudar = 0.1f;
    [Tooltip("Ao lançar em direção à própria superfície (ex.: da lateral de um bloco para o topo dele), " +
             "por quanto tempo a gosma continua 'empurrando' contra ela enquanto raspa, para conseguir passar da quina.")]
    public float tempoEmpurrando = 0.6f;

    [Header("Superfícies")]
    [Tooltip("Fração da velocidade mantida ao quicar numa superfície elástica.")]
    public float quique = 0.9f;
    [Tooltip("Atrito do metal (cinza): quanto a gosma perde de velocidade por segundo raspando nele. " +
             "Evita deslizar pelo teto ou por cima de muros para ir mais longe que o pulo. O gelo não tem atrito.")]
    public float atritoDoMetal = 8f;

    [Header("Morte")]
    [Tooltip("Abaixo desta altura a gosma caiu no vazio.")]
    public float alturaMinima = -20f;
    [Tooltip("Parada em cima de algo que não gruda (metal, gelo) por este tempo: a gosma se apoia ali e pode pular de novo.")]
    public float tempoParaApoiar = 0.25f;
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
    /// <summary>Collider em que a gosma está grudada (null no ar).</summary>
    public Collider2D SuperficieAtual { get; private set; }
    public int Lancamentos { get; private set; }

    public event Action Lancou;
    public event Action<Vector2> Grudou;
    public event Action Morreu;

    private CircleCollider2D corpo;
    private Vector2 velocidadeAnterior;
    private float horaDoLancamento = -1f;
    private Vector2 pontoSeguro;
    private Vector2 normalSegura = Vector2.up;
    private bool morta;
    private float tempoParada;

    // Último contato com superfície que não gruda (para se apoiar ao parar)
    private Collider2D apoio;
    private Superficie superficieDoApoio;
    private Vector2 normalDoApoio;
    private float horaDoApoio = -1f;

    // Superfícies encostadas no momento do lançamento, com a normal de cada uma.
    // (Num canto a gosma encosta em dois blocos ao mesmo tempo.)
    private readonly Dictionary<Collider2D, Vector2> contatosDoLancamento = new Dictionary<Collider2D, Vector2>();

    // Lançamento contra a própria superfície
    private Collider2D superficieDeixada;
    private Vector2 normalDoLancamento = Vector2.up;
    private float empurraoContraSuperficie; // componente da velocidade contra a superfície (negativo) ou 0
    private bool tocandoSuperficieDeixada;

    // Plataforma móvel em que está grudada
    private Movimento suporteMovel;
    private Vector2 posicaoNoSuporte;
    private Vector2 normalNoSuporte;

    private void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        corpo = GetComponent<CircleCollider2D>();
        Rb.gravityScale = escalaGravidade;
        Rb.freezeRotation = true;
        Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // Sem atrito: ao raspar numa parede, a gosma desliza em vez de frear.
        Rb.sharedMaterial = new PhysicsMaterial2D("Gosma") { friction = 0f, bounciness = 0f };
        pontoSeguro = transform.position;
    }

    private void FixedUpdate()
    {
        if (morta) return;

        if (Grudada)
        {
            AcompanharSuporte();

            // Um espinho móvel pode vir até a gosma parada.
            if (EspinhoPorPerto(0f)) Morrer();
            return;
        }

        // Enquanto raspa a superfície de onde saiu, devolve a parte do lançamento
        // que a colisão anulou. Assim, ao passar da quina, a gosma segue na direção mirada.
        if (EmpurrandoContraSuperficie() && tocandoSuperficieDeixada)
        {
            float atual = Vector2.Dot(Rb.linearVelocity, normalDoLancamento);
            if (atual > empurraoContraSuperficie)
                Rb.linearVelocity += (empurraoContraSuperficie - atual) * normalDoLancamento;
        }

        // Parou em cima de metal ou gelo: se apoia ali e pode pular de novo.
        tempoParada = Rb.linearVelocity.magnitude < 0.2f ? tempoParada + Time.fixedDeltaTime : 0f;
        if (tempoParada > tempoParaApoiar && apoio != null && apoio.enabled && Time.time - horaDoApoio < 0.15f)
        {
            Grudar(normalDoApoio, apoio, superficieDoApoio);
            return;
        }

        velocidadeAnterior = Rb.linearVelocity;
    }

    private bool EmpurrandoContraSuperficie() =>
        !Grudada && !morta && empurraoContraSuperficie < 0f && Time.time - horaDoLancamento < tempoEmpurrando;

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
        return Vector2.ClampMagnitude(arrasto, arrastoMaximo) / arrastoMaximo * VelocidadeMaxima;
    }

    /// <summary>Velocidade do puxão máximo. Alcance a 45° = v² ÷ g, logo v = √(alcance × g).</summary>
    public float VelocidadeMaxima => Mathf.Sqrt(alcanceMaximo * Physics2D.gravity.magnitude * escalaGravidade);

    /// <summary>Lança a gosma. Só funciona se ela estiver grudada.</summary>
    public bool Lancar(Vector2 velocidade)
    {
        if (!Grudada || morta || velocidade == Vector2.zero) return false;

        RegistrarContatosDoLancamento();
        Desgrudar();
        Rb.linearVelocity = velocidade;
        horaDoLancamento = Time.time;

        // Parte do lançamento que aponta para dentro da superfície (ex.: da parede
        // lateral de um bloco em direção ao topo dele). Guardada para ser mantida enquanto raspa.
        normalDoLancamento = NormalDaSuperficie;
        empurraoContraSuperficie = Mathf.Min(0f, Vector2.Dot(velocidade, normalDoLancamento));
        tocandoSuperficieDeixada = empurraoContraSuperficie < 0f;

        Lancamentos++;
        Lancou?.Invoke();
        return true;
    }

    /// <summary>Solta a gosma sem lançar (ex.: a plataforma desmoronou). Ela cai.</summary>
    public void Soltar()
    {
        if (!Grudada || morta) return;
        RegistrarContatosDoLancamento();
        Desgrudar();
        Rb.linearVelocity = Vector2.zero;
        horaDoLancamento = Time.time;
        empurraoContraSuperficie = 0f;
    }

    private void Desgrudar()
    {
        Grudada = false;
        SuperficieAtual = null;
        suporteMovel = null;
        tempoParada = 0f;
        Rb.bodyType = RigidbodyType2D.Dynamic;
    }

    /// <summary>Guarda todas as superfícies encostadas agora e a normal de cada uma.</summary>
    private void RegistrarContatosDoLancamento()
    {
        contatosDoLancamento.Clear();
        float raio = Raio();
        foreach (var c in Physics2D.OverlapCircleAll(Rb.position, raio + 0.05f))
        {
            if (c == corpo || c.isTrigger) continue;
            Vector2 ponto = c.ClosestPoint(Rb.position);
            Vector2 n = Rb.position - ponto;
            contatosDoLancamento[c] = n.sqrMagnitude > 1e-6f ? n.normalized : NormalDaSuperficie;
        }
        if (SuperficieAtual != null) contatosDoLancamento[SuperficieAtual] = NormalDaSuperficie;
    }

    // ---------- Colisões ----------

    private void OnCollisionEnter2D(Collision2D colisao) => TratarColisao(colisao, true);
    private void OnCollisionStay2D(Collision2D colisao) => TratarColisao(colisao, false);

    private void OnCollisionExit2D(Collision2D colisao)
    {
        if (colisao.collider == superficieDeixada) tocandoSuperficieDeixada = false;
    }

    private void TratarColisao(Collision2D colisao, bool primeiroContato)
    {
        if (Grudada || morta) return;

        var superficie = colisao.collider.GetComponentInParent<Superficie>();
        if (superficie == null) return;

        Vector2 normal = colisao.GetContact(0).normal;
        if (colisao.collider == superficieDeixada) tocandoSuperficieDeixada = true;

        // Apoio possível: superfície que não gruda, com a gosma por cima dela.
        bool naoGruda = superficie.tipo == TipoSuperficie.Liso || superficie.tipo == TipoSuperficie.Gelo;
        if (naoGruda && normal.y > 0.5f)
        {
            apoio = colisao.collider;
            superficieDoApoio = superficie;
            normalDoApoio = normal;
            horaDoApoio = Time.time;
        }

        switch (superficie.tipo)
        {
            case TipoSuperficie.Espinho:
                Morrer();
                break;

            case TipoSuperficie.Elastica:
                if (primeiroContato)
                {
                    float q = superficie.quique > 0f ? superficie.quique : quique;
                    Rb.linearVelocity = Vector2.Reflect(velocidadeAnterior, normal) * q;
                }
                break;

            case TipoSuperficie.Normal:
            case TipoSuperficie.Movel:
            case TipoSuperficie.Desmorona:
                if (!PodeGrudar(colisao.collider, normal, primeiroContato)) return;
                Grudar(normal, colisao.collider, superficie);
                break;

            case TipoSuperficie.Liso:
                // Metal freia o deslize ao longo dele.
                Vector2 tangente = Vector2.Perpendicular(normal);
                float vt = Vector2.Dot(Rb.linearVelocity, tangente);
                Rb.linearVelocity -= tangente * vt * (1f - Mathf.Exp(-atritoDoMetal * Time.fixedDeltaTime));
                break;

            // Gelo: física normal, a gosma escorrega sem atrito.
        }
    }

    /// <summary>
    /// Nas superfícies encostadas no lançamento, raspar a mesma face não gruda:
    /// grudar exige outra face do bloco, uma batida de verdade ou parar.
    /// Qualquer outra superfície gruda na hora.
    /// </summary>
    private bool PodeGrudar(Collider2D col, Vector2 normal, bool primeiroContato)
    {
        if (!contatosDoLancamento.TryGetValue(col, out Vector2 normalAntiga)) return true;
        if (Time.time - horaDoLancamento < tempoSemGrudar) return false;

        // Outra face do mesmo bloco (ex.: saiu da lateral e caiu no topo).
        if (Vector2.Angle(normal, normalAntiga) > 45f) return true;

        // Parou encostada (não passou da quina, ou lançou direto contra a parede).
        if (Rb.linearVelocity.magnitude < 0.3f) return true;

        // Voltou e bateu na mesma face (ex.: pulou do chão e caiu no mesmo chão).
        bool bateu = primeiroContato && Vector2.Dot(velocidadeAnterior, -normal) > 1f;
        return bateu && !(col == superficieDeixada && EmpurrandoContraSuperficie());
    }

    private void Grudar(Vector2 normal, Collider2D col, Superficie superficie)
    {
        // Encostou numa superfície que gruda e num espinho ao mesmo tempo: o espinho vence.
        if (EspinhoPorPerto(0.02f))
        {
            Morrer();
            return;
        }

        Grudada = true;
        NormalDaSuperficie = normal;
        SuperficieAtual = col;
        superficieDeixada = col;
        contatosDoLancamento.Clear();

        Rb.linearVelocity = Vector2.zero;
        Rb.angularVelocity = 0f;
        Rb.bodyType = RigidbodyType2D.Kinematic;
        Rb.linearVelocity = Vector2.zero;

        // Plataforma móvel: guarda a posição relativa para acompanhá-la.
        suporteMovel = col.GetComponentInParent<Movimento>();
        if (suporteMovel != null)
        {
            var rbSuporte = suporteMovel.Rb;
            posicaoNoSuporte = Girar(Rb.position - rbSuporte.position, -rbSuporte.rotation);
            normalNoSuporte = Girar(normal, -rbSuporte.rotation);
        }

        // Ponto seguro para reaparecer: só superfície verde parada e longe de espinhos.
        bool parada = suporteMovel == null && col.attachedRigidbody == null;
        if (superficie.tipo == TipoSuperficie.Normal && parada && !EspinhoPorPerto(folgaDoEspinho))
        {
            pontoSeguro = Rb.position;
            normalSegura = normal;
        }

        Grudou?.Invoke(normal);
    }

    private void AcompanharSuporte()
    {
        if (suporteMovel == null) return;
        suporteMovel.Pose(Time.fixedTime, out Vector2 posicao, out float rotacao);
        Rb.MovePosition(posicao + Girar(posicaoNoSuporte, rotacao));
        NormalDaSuperficie = Girar(normalNoSuporte, rotacao);
    }

    // ---------- Morte ----------

    public void Morrer()
    {
        if (morta) return;
        morta = true;
        Grudada = false;
        SuperficieAtual = null;
        suporteMovel = null;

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
        tempoParada = 0f;
        corpo.enabled = true;
        Rb.bodyType = RigidbodyType2D.Kinematic;
        Rb.linearVelocity = Vector2.zero;
        Rb.position = pontoSeguro;
        transform.position = pontoSeguro;
        Grudada = true;
        NormalDaSuperficie = normalSegura;
        SuperficieAtual = null;
        superficieDeixada = null;
        contatosDoLancamento.Clear();
        Grudou?.Invoke(normalSegura);
    }

    // ---------- Utilidades ----------

    private float Raio() => corpo.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y);

    /// <summary>Há algum espinho a menos de 'folga' da borda da gosma?</summary>
    private bool EspinhoPorPerto(float folga)
    {
        foreach (var c in Physics2D.OverlapCircleAll(Rb.position, Raio() + folga))
        {
            if (c == corpo || c.isTrigger) continue;
            var s = c.GetComponentInParent<Superficie>();
            if (s != null && s.tipo == TipoSuperficie.Espinho) return true;
        }
        return false;
    }

    private static Vector2 Girar(Vector2 v, float graus)
    {
        float r = graus * Mathf.Deg2Rad;
        float cos = Mathf.Cos(r), sen = Mathf.Sin(r);
        return new Vector2(v.x * cos - v.y * sen, v.x * sen + v.y * cos);
    }
}
