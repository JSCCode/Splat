using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using E = EstiloUI;

/// <summary>
/// Interface da partida, montada por código:
/// - placar no topo (vidas, tempo, lançamentos, pontos) e botão de pause;
/// - apresentação da fase com a dica do que ela ensina;
/// - avisos ("+1 vida!", "Fase concluída!");
/// - painel de pause e tela de fim de partida com o ranking global.
/// </summary>
public class HudPartida : MonoBehaviour
{
    public Action AoPausar, AoContinuar, AoRecomecar, AoIrParaMenu, AoTentarRankingDeNovo;

    private RectTransform raiz;
    private Text txtVidas, txtTempo, txtLancamentos, txtPontos;
    private RectTransform pilulaPontos, pilulaVidas;
    private GameObject botaoPause;

    private CanvasGroup apresentacao, aviso;
    private Text txtFaseNome, txtFaseDica, txtAvisoTitulo, txtAvisoSub;

    private GameObject painelPause, painelFim;
    private Text txtFimTitulo, txtFimPontos, txtFimDetalhe;
    private Image iconeFim;
    private PainelRanking ranking;
    private GameObject botaoTentarDeNovo;

    private int ultimosPontos = -1, ultimasVidas = -1;
    private Coroutine rotinaAviso;

    public void Construir(string nomeDaFase = "", string dica = "")
    {
        if (raiz != null) return;
        raiz = E.CriarCanvas("HUD", 100);

        // ----- Placar -----
        var cimaEsq = new Vector2(0f, 1f);
        var cimaMeio = new Vector2(0.5f, 1f);
        var cimaDir = new Vector2(1f, 1f);
        txtVidas = E.CriarPilula(raiz, "Vidas", GeradorDeSprites.Coracao(), new Color(1f, 0.32f, 0.52f), cimaEsq, new Vector2(28f, -24f), 190f);
        pilulaVidas = (RectTransform)txtVidas.transform.parent;
        txtTempo = E.CriarPilula(raiz, "Tempo", GeradorDeSprites.Relogio(), E.Texto, cimaMeio, new Vector2(-125f, -24f), 220f);
        txtLancamentos = E.CriarPilula(raiz, "Lancamentos", GeradorDeSprites.Salto(), E.Rosa, cimaMeio, new Vector2(125f, -24f), 220f);
        txtPontos = E.CriarPilula(raiz, "Pontos", GeradorDeSprites.Estrela(), E.Ouro, cimaDir, new Vector2(-150f, -24f), 270f);
        pilulaPontos = (RectTransform)txtPontos.transform.parent;
        botaoPause = E.CriarBotao(raiz, "", cimaDir, new Vector2(-76f, -72f), new Vector2(96f, 96f), () => AoPausar?.Invoke(),
                                  E.TipoBotao.Secundario, GeradorDeSprites.Pausa()).gameObject;

        // ----- Apresentação da fase -----
        var cartaoFase = E.CriarCartao(raiz, "Apresentacao", E.Meio, new Vector2(0f, 230f), new Vector2(1100f, 230f));
        apresentacao = cartaoFase.gameObject.AddComponent<CanvasGroup>();
        apresentacao.blocksRaycasts = false;
        txtFaseNome = E.CriarTexto(cartaoFase, "Nome", nomeDaFase, 84, E.Meio, new Vector2(0f, 40f), new Vector2(1000f, 100f), TextAnchor.MiddleCenter, E.Rosa, true);
        txtFaseDica = E.CriarTexto(cartaoFase, "Dica", dica, 40, E.Meio, new Vector2(0f, -55f), new Vector2(1020f, 100f), TextAnchor.MiddleCenter, E.Texto);
        apresentacao.alpha = 0f;

        // ----- Aviso (fase concluída, +1 vida) -----
        var cartaoAviso = E.CriarCartao(raiz, "Aviso", E.Meio, new Vector2(0f, 60f), new Vector2(900f, 210f));
        aviso = cartaoAviso.gameObject.AddComponent<CanvasGroup>();
        aviso.blocksRaycasts = false;
        txtAvisoTitulo = E.CriarTexto(cartaoAviso, "Titulo", "", 76, E.Meio, new Vector2(0f, 30f), new Vector2(860f, 100f), TextAnchor.MiddleCenter, E.Ouro, true);
        txtAvisoSub = E.CriarTexto(cartaoAviso, "Sub", "", 42, E.Meio, new Vector2(0f, -55f), new Vector2(860f, 70f), TextAnchor.MiddleCenter, E.Texto);
        aviso.alpha = 0f;

        ConstruirPause();
        ConstruirFim();

        if (!string.IsNullOrEmpty(nomeDaFase)) StartCoroutine(Apresentar());
    }

    private void ConstruirPause()
    {
        painelPause = E.Veu(raiz, "Pause").gameObject;
        var c = E.CriarCartao(painelPause.transform, "Cartao", E.Meio, Vector2.zero, new Vector2(700f, 640f));
        E.CriarTexto(c, "Titulo", "Pausado", 90, E.Meio, new Vector2(0f, 220f), new Vector2(640f, 120f), TextAnchor.MiddleCenter, E.Texto, true);
        E.CriarBotao(c, "Continuar", E.Meio, new Vector2(0f, 60f), new Vector2(520f, 120f), () => AoContinuar?.Invoke());
        E.CriarBotao(c, "Recomeçar do início", E.Meio, new Vector2(0f, -90f), new Vector2(520f, 110f), () => AoRecomecar?.Invoke(), E.TipoBotao.Secundario);
        E.CriarBotao(c, "Menu", E.Meio, new Vector2(0f, -225f), new Vector2(520f, 100f), () => AoIrParaMenu?.Invoke(), E.TipoBotao.Secundario);
        painelPause.SetActive(false);
    }

    private void ConstruirFim()
    {
        painelFim = E.Veu(raiz, "Fim", 0.8f).gameObject;
        var c = E.CriarCartao(painelFim.transform, "Resultado", E.Meio, new Vector2(-430f, 0f), new Vector2(780f, 820f));
        iconeFim = E.CriarImagem(c, "Icone", GeradorDeSprites.Estrela(), E.Ouro, E.Meio, new Vector2(0f, 300f), new Vector2(120f, 120f));
        txtFimTitulo = E.CriarTexto(c, "Titulo", "", 96, E.Meio, new Vector2(0f, 180f), new Vector2(740f, 120f), TextAnchor.MiddleCenter, E.Texto, true);
        txtFimPontos = E.CriarTexto(c, "Pontos", "", 80, E.Meio, new Vector2(0f, 70f), new Vector2(740f, 100f), TextAnchor.MiddleCenter, E.Ouro, true);
        txtFimDetalhe = E.CriarTexto(c, "Detalhe", "", 34, E.Meio, new Vector2(0f, -40f), new Vector2(700f, 120f), TextAnchor.MiddleCenter, E.TextoSuave);
        E.CriarBotao(c, "Jogar de novo", E.Meio, new Vector2(0f, -200f), new Vector2(560f, 120f), () => AoRecomecar?.Invoke());
        E.CriarBotao(c, "Menu", E.Meio, new Vector2(0f, -330f), new Vector2(560f, 100f), () => AoIrParaMenu?.Invoke(), E.TipoBotao.Secundario);

        ranking = new PainelRanking(painelFim.transform, E.Meio, new Vector2(430f, 0f), new Vector2(780f, 820f));
        botaoTentarDeNovo = E.CriarBotao(ranking.Raiz, "Tentar de novo", E.Meio, new Vector2(0f, -320f), new Vector2(460f, 100f),
                                         () => AoTentarRankingDeNovo?.Invoke(), E.TipoBotao.Secundario).gameObject;
        botaoTentarDeNovo.SetActive(false);
        painelFim.SetActive(false);
    }

    // ---------- Atualização ----------

    public void Atualizar(int vidas, float tempo, int lancamentos, int pontos)
    {
        if (txtVidas == null) return;
        if (vidas != ultimasVidas)
        {
            if (ultimasVidas >= 0) StartCoroutine(Pular(pilulaVidas));
            ultimasVidas = vidas;
            txtVidas.text = "× " + vidas;
        }
        int s = Mathf.FloorToInt(tempo);
        txtTempo.text = $"{s / 60}:{s % 60:00}";
        txtLancamentos.text = lancamentos.ToString();
        if (pontos != ultimosPontos)
        {
            if (ultimosPontos >= 0) StartCoroutine(Pular(pilulaPontos));
            ultimosPontos = pontos;
            txtPontos.text = pontos.ToString("N0");
        }
    }

    public void MostrarPause(bool mostrar)
    {
        painelPause.SetActive(mostrar);
        botaoPause.SetActive(!mostrar);
    }

    public void MostrarMensagem(string titulo, string subtitulo, float duracao)
    {
        if (rotinaAviso != null) StopCoroutine(rotinaAviso);
        txtAvisoTitulo.text = titulo;
        txtAvisoSub.text = subtitulo;
        rotinaAviso = StartCoroutine(MostrarPor(aviso, duracao));
    }

    public void MostrarFim(bool venceu, int pontuacao, string detalhe)
    {
        painelPause.SetActive(false);
        botaoPause.SetActive(false);
        aviso.alpha = 0f;
        apresentacao.alpha = 0f;

        txtFimTitulo.text = venceu ? "Vitória!" : "Game Over";
        txtFimTitulo.color = venceu ? E.Ouro : E.Vermelho;
        iconeFim.sprite = venceu ? GeradorDeSprites.Estrela() : GeradorDeSprites.Coracao();
        iconeFim.color = venceu ? E.Ouro : new Color(0.5f, 0.5f, 0.58f);
        txtFimPontos.text = pontuacao.ToString("N0") + " pontos";
        txtFimDetalhe.text = detalhe;
        painelFim.SetActive(true);
        StartCoroutine(Pular((RectTransform)iconeFim.transform, 1.4f));
    }

    public void MostrarRankingCarregando()
    {
        ranking.MostrarMensagem("Enviando pontuação...");
        botaoTentarDeNovo.SetActive(false);
    }

    public void MostrarRanking(ResultadoRanking resultado)
    {
        ranking.Mostrar(resultado);
        botaoTentarDeNovo.SetActive(false);
    }

    public void MostrarErroRanking(string mensagem)
    {
        ranking.MostrarMensagem(mensagem + "\nSua pontuação não foi enviada.");
        botaoTentarDeNovo.SetActive(true);
    }

    // ---------- Animações (tempo real: funcionam com o jogo pausado) ----------

    private IEnumerator Apresentar()
    {
        yield return new WaitForSecondsRealtime(0.25f);
        var rt = (RectTransform)apresentacao.transform;
        Vector2 fim = rt.anchoredPosition;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
        {
            float k = 1f - Mathf.Pow(1f - t, 3f);
            apresentacao.alpha = k;
            rt.anchoredPosition = fim + Vector2.up * 60f * (1f - k);
            yield return null;
        }
        apresentacao.alpha = 1f;
        rt.anchoredPosition = fim;
        yield return new WaitForSecondsRealtime(2.6f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
        {
            apresentacao.alpha = 1f - t;
            yield return null;
        }
        apresentacao.alpha = 0f;
    }

    private IEnumerator MostrarPor(CanvasGroup grupo, float duracao)
    {
        var rt = (RectTransform)grupo.transform;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
        {
            grupo.alpha = t;
            rt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, 1f - Mathf.Pow(1f - t, 3f));
            yield return null;
        }
        grupo.alpha = 1f;
        rt.localScale = Vector3.one;
        yield return new WaitForSecondsRealtime(duracao);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
        {
            grupo.alpha = 1f - t;
            yield return null;
        }
        grupo.alpha = 0f;
    }

    private static IEnumerator Pular(RectTransform rt, float forca = 1.15f)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
        {
            if (rt == null) yield break;
            float s = 1f + (forca - 1f) * Mathf.Sin(t * Mathf.PI);
            rt.localScale = Vector3.one * s;
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }
}
