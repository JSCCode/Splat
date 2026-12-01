using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Um por cena de fase. Conta tempo e movimentos, controla vidas, pause,
/// conclusão da fase, vitória e Game Over.
/// </summary>
public class GerenciadorFase : MonoBehaviour
{
    [Header("Fase")]
    public string nomeDaFase = "Fase";
    [Tooltip("Tempo de referência da fase, em segundos. Terminar antes dá bônus.")]
    public float tempoPar = 60f;
    [Tooltip("Movimentos de referência. Usar menos dá bônus.")]
    public int movimentosPar = 8;
    [Tooltip("Cena carregada ao concluir esta fase. Vazio = é a última fase (vitória).")]
    public string proximaCena = "";
    [Tooltip("Primeira fase da campanha, carregada ao jogar de novo. Vazio = esta cena.")]
    public string cenaInicial = "";

    [Header("Pontuação")]
    public int pontosBase = 1000;
    public int pontosPorSegundoPoupado = 10;
    public int pontosPorMovimentoPoupado = 100;
    public int bonusPorVidaRestante = 500;

    [Header("Referências")]
    public Gosma gosma;

    public static GerenciadorFase Atual { get; private set; }

    public float Tempo { get; private set; }
    public int Movimentos => gosma != null ? gosma.Lancamentos : 0;
    public bool Pausado { get; private set; }
    public bool Encerrada { get; private set; }

    private HudPartida hud;

    private void Awake()
    {
        Atual = this;
        Time.timeScale = 1f;
        if (Partida.Terminada) Partida.Iniciar();

        if (gosma == null) gosma = FindFirstObjectByType<Gosma>();

        hud = GetComponent<HudPartida>();
        if (hud == null) hud = gameObject.AddComponent<HudPartida>();
        hud.Construir();
        hud.AoPausar = AlternarPause;
        hud.AoContinuar = AlternarPause;
        hud.AoRecomecar = Recomecar;
    }

    private void OnEnable()
    {
        if (gosma == null) return;
        gosma.reaparecerAutomaticamente = false; // as vidas são controladas aqui
        gosma.Morreu += AoMorrer;
    }

    private void OnDisable()
    {
        if (gosma != null) gosma.Morreu -= AoMorrer;
        if (Atual == this) Atual = null;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            AlternarPause();

        if (!Encerrada && !Pausado)
            Tempo += Time.deltaTime;

        hud.Atualizar(Partida.Vidas, Tempo, Movimentos, Partida.Pontuacao);
    }

    // ---------- Vidas ----------

    private void AoMorrer()
    {
        if (Encerrada) return;

        Partida.PerderVida();
        if (Partida.Vidas <= 0)
        {
            Encerrada = true;
            StartCoroutine(GameOverAposAtraso());
        }
        else
        {
            StartCoroutine(ReaparecerAposAtraso());
        }
    }

    private IEnumerator ReaparecerAposAtraso()
    {
        yield return new WaitForSeconds(gosma.atrasoParaReaparecer);
        if (!Encerrada) gosma.Reaparecer();
    }

    private IEnumerator GameOverAposAtraso()
    {
        yield return new WaitForSeconds(0.7f);
        TerminarPartida(false, "Suas vidas acabaram.");
    }

    /// <summary>Chamado pelo Coracao: +1 vida.</summary>
    public void ColetarCoracao()
    {
        if (Encerrada) return;
        Partida.GanharVida();
        hud.MostrarMensagem("+1 vida!", 1.2f);
    }

    // ---------- Fim da fase ----------

    /// <summary>Chamado pela Chegada quando a gosma alcança o fim da fase.</summary>
    public void ConcluirFase()
    {
        if (Encerrada) return;
        Encerrada = true;
        TravarGosma();

        int pontosFase = CalcularPontosDaFase();
        Partida.SomarPontos(pontosFase);

        if (!string.IsNullOrEmpty(proximaCena))
        {
            hud.MostrarMensagem($"{nomeDaFase} concluída!\n+{pontosFase} pontos", 1.8f);
            StartCoroutine(CarregarAposAtraso(proximaCena, 1.8f));
        }
        else
        {
            int bonus = Partida.Vidas * bonusPorVidaRestante;
            Partida.SomarPontos(bonus);
            TerminarPartida(true, $"{nomeDaFase}: +{pontosFase}\nVidas restantes: +{bonus}");
        }
    }

    /// <summary>1000 + bônus por tempo poupado + bônus por movimentos poupados.</summary>
    public int CalcularPontosDaFase()
    {
        int segundosPoupados = Mathf.Max(0, Mathf.FloorToInt(tempoPar - Tempo));
        int movimentosPoupados = Mathf.Max(0, movimentosPar - Movimentos);
        return pontosBase
             + segundosPoupados * pontosPorSegundoPoupado
             + movimentosPoupados * pontosPorMovimentoPoupado;
    }

    private void TerminarPartida(bool venceu, string detalhe)
    {
        Partida.Terminar(venceu);
        Time.timeScale = 0f;
        hud.MostrarFim(venceu, Partida.Pontuacao, detalhe);
    }

    private void TravarGosma()
    {
        if (gosma == null) return;
        var lancador = gosma.GetComponent<LancadorGosma>();
        if (lancador != null) lancador.enabled = false;
    }

    private IEnumerator CarregarAposAtraso(string cena, float atraso)
    {
        yield return new WaitForSeconds(atraso);
        SceneManager.LoadScene(cena);
    }

    // ---------- Pause e reinício ----------

    public void AlternarPause()
    {
        if (Encerrada) return;
        Pausado = !Pausado;
        Time.timeScale = Pausado ? 0f : 1f;
        hud.MostrarPause(Pausado);
    }

    public void Recomecar()
    {
        Partida.Iniciar();
        Time.timeScale = 1f;
        string cena = string.IsNullOrEmpty(cenaInicial) ? SceneManager.GetActiveScene().name : cenaInicial;
        SceneManager.LoadScene(cena);
    }
}
