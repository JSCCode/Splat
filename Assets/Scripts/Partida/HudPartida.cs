using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// HUD montado por código: vidas, tempo, movimentos, pontos, botão de pause,
/// painel de pause, mensagem de fase concluída e tela de fim de partida.
/// Montar por código evita depender de prefabs e funciona em qualquer cena de fase.
/// </summary>
public class HudPartida : MonoBehaviour
{
    public Action AoPausar, AoContinuar, AoRecomecar;

    private static readonly Color CorPainel = new Color(0.05f, 0.06f, 0.09f, 0.82f);
    private static readonly Color CorBotao = new Color(1f, 0.48f, 0.78f); // rosa da gosma
    private static readonly Color CorTextoBotao = new Color(0.1f, 0.06f, 0.1f);

    private Font fonte;
    private Text txtVidas, txtTempo, txtMovimentos, txtPontos;
    private Text txtMensagem, txtFimTitulo, txtFimPontos, txtFimDetalhe;
    private GameObject painelPause, painelFim, botaoPause;
    private Coroutine rotinaMensagem;

    public void Construir()
    {
        if (txtVidas != null) return;
        fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform raiz = canvasGo.transform;

        // Barra superior
        var cimaEsq = new Vector2(0f, 1f);
        var cimaMeio = new Vector2(0.5f, 1f);
        var cimaDir = new Vector2(1f, 1f);
        txtVidas = Texto(raiz, "Vidas", cimaEsq, new Vector2(40f, -30f), new Vector2(500f, 70f), TextAnchor.UpperLeft, 52);
        txtTempo = Texto(raiz, "Tempo", cimaMeio, new Vector2(0f, -25f), new Vector2(400f, 70f), TextAnchor.UpperCenter, 56);
        txtMovimentos = Texto(raiz, "Movimentos", cimaMeio, new Vector2(0f, -95f), new Vector2(500f, 50f), TextAnchor.UpperCenter, 34);
        txtPontos = Texto(raiz, "Pontos", cimaDir, new Vector2(-170f, -30f), new Vector2(600f, 70f), TextAnchor.UpperRight, 52);
        botaoPause = Botao(raiz, "II", cimaDir, new Vector2(-30f, -25f), new Vector2(110f, 110f), () => AoPausar?.Invoke());

        // Mensagem central (fase concluída)
        txtMensagem = Texto(raiz, "Mensagem", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 300f), TextAnchor.MiddleCenter, 80);
        txtMensagem.gameObject.SetActive(false);

        // Painel de pause
        painelPause = Painel(raiz, "Pause");
        Texto(painelPause.transform, "Titulo", new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1000f, 140f), TextAnchor.MiddleCenter, 100).text = "Pausado";
        Botao(painelPause.transform, "Continuar", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(520f, 120f), () => AoContinuar?.Invoke());
        Botao(painelPause.transform, "Recomeçar", new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(520f, 120f), () => AoRecomecar?.Invoke());
        painelPause.SetActive(false);

        // Tela de fim de partida
        painelFim = Painel(raiz, "Fim");
        txtFimTitulo = Texto(painelFim.transform, "Titulo", new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1200f, 150f), TextAnchor.MiddleCenter, 110);
        txtFimPontos = Texto(painelFim.transform, "Pontos", new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1200f, 110f), TextAnchor.MiddleCenter, 72);
        txtFimDetalhe = Texto(painelFim.transform, "Detalhe", new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1200f, 150f), TextAnchor.MiddleCenter, 38);
        Texto(painelFim.transform, "Ranking", new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(1200f, 60f), TextAnchor.MiddleCenter, 32).text = "Ranking online em breve";
        Botao(painelFim.transform, "Jogar de novo", new Vector2(0.5f, 0.5f), new Vector2(0f, -240f), new Vector2(560f, 120f), () => AoRecomecar?.Invoke());
        painelFim.SetActive(false);
    }

    public void Atualizar(int vidas, float tempo, int movimentos, int pontos)
    {
        if (txtVidas == null) return;
        txtVidas.text = "Vidas: " + vidas;
        int s = Mathf.FloorToInt(tempo);
        txtTempo.text = $"{s / 60}:{s % 60:00}";
        txtMovimentos.text = movimentos == 1 ? "1 movimento" : movimentos + " movimentos";
        txtPontos.text = pontos + " pts";
    }

    public void MostrarPause(bool mostrar)
    {
        painelPause.SetActive(mostrar);
        botaoPause.SetActive(!mostrar);
    }

    public void MostrarMensagem(string texto, float duracao)
    {
        if (rotinaMensagem != null) StopCoroutine(rotinaMensagem);
        rotinaMensagem = StartCoroutine(Mensagem(texto, duracao));
    }

    public void MostrarFim(bool venceu, int pontuacao, string detalhe)
    {
        painelPause.SetActive(false);
        botaoPause.SetActive(false);
        txtMensagem.gameObject.SetActive(false);
        txtFimTitulo.text = venceu ? "Vitória!" : "Game Over";
        txtFimPontos.text = pontuacao + " pontos";
        txtFimDetalhe.text = detalhe;
        painelFim.SetActive(true);
    }

    private IEnumerator Mensagem(string texto, float duracao)
    {
        txtMensagem.text = texto;
        txtMensagem.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(duracao);
        txtMensagem.gameObject.SetActive(false);
    }

    // ---------- Construção dos elementos ----------

    private Text Texto(Transform pai, string nome, Vector2 ancora, Vector2 posicao, Vector2 tamanho, TextAnchor alinhamento, int tamanhoFonte)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Text), typeof(Outline));
        var rt = Posicionar(go, pai, ancora, posicao, tamanho);
        rt.pivot = ancora;
        rt.anchoredPosition = posicao;

        var t = go.GetComponent<Text>();
        t.font = fonte;
        t.fontSize = tamanhoFonte;
        t.alignment = alinhamento;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;

        var contorno = go.GetComponent<Outline>();
        contorno.effectColor = new Color(0f, 0f, 0f, 0.6f);
        contorno.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    private GameObject Botao(Transform pai, string rotulo, Vector2 ancora, Vector2 posicao, Vector2 tamanho, Action acao)
    {
        var go = new GameObject("Botao " + rotulo, typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = Posicionar(go, pai, ancora, posicao, tamanho);
        rt.pivot = ancora;
        rt.anchoredPosition = posicao;
        go.GetComponent<Image>().color = CorBotao;
        go.GetComponent<Button>().onClick.AddListener(() => acao());

        var texto = Texto(go.transform, "Rotulo", new Vector2(0.5f, 0.5f), Vector2.zero, tamanho, TextAnchor.MiddleCenter, Mathf.RoundToInt(Mathf.Min(tamanho.y * 0.45f, 56f)));
        texto.text = rotulo;
        texto.color = CorTextoBotao;
        Destroy(texto.GetComponent<Outline>());
        return go;
    }

    private GameObject Painel(Transform pai, string nome)
    {
        var go = new GameObject("Painel " + nome, typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = CorPainel; // também bloqueia cliques no jogo
        return go;
    }

    private static RectTransform Posicionar(GameObject go, Transform pai, Vector2 ancora, Vector2 posicao, Vector2 tamanho)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        rt.anchorMin = ancora;
        rt.anchorMax = ancora;
        rt.sizeDelta = tamanho;
        rt.anchoredPosition = posicao;
        return rt;
    }
}
