using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Kit de interface do Splat!, montado por código: paleta, textos, botões
/// arredondados com animação, cartões e "pílulas" com ícone.
/// Tudo com áreas de toque grandes (bom para celular) e escala automática
/// para qualquer resolução (referência 1920 x 1080).
/// </summary>
public static class EstiloUI
{
    // Paleta
    public static readonly Color Rosa = new Color(1f, 0.48f, 0.78f);
    public static readonly Color RosaEscuro = new Color(0.78f, 0.25f, 0.55f);
    public static readonly Color Fundo = new Color(0.07f, 0.08f, 0.13f);
    public static readonly Color Cartao = new Color(0.13f, 0.14f, 0.21f, 0.96f);
    public static readonly Color CartaoClaro = new Color(0.2f, 0.21f, 0.3f, 1f);
    public static readonly Color Texto = Color.white;
    public static readonly Color TextoSuave = new Color(0.72f, 0.74f, 0.82f);
    public static readonly Color TextoEscuro = new Color(0.12f, 0.06f, 0.12f);
    public static readonly Color Ouro = new Color(1f, 0.83f, 0.3f);
    public static readonly Color Prata = new Color(0.8f, 0.84f, 0.9f);
    public static readonly Color Bronze = new Color(0.86f, 0.56f, 0.34f);
    public static readonly Color Vermelho = new Color(1f, 0.36f, 0.42f);

    private static Font fonte;
    public static Font Fonte => fonte != null ? fonte : (fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

    public static readonly Vector2 Meio = new Vector2(0.5f, 0.5f);

    // ---------- Estrutura ----------

    public static RectTransform CriarCanvas(string nome, int ordem)
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var go = new GameObject(nome, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordem;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return go.GetComponent<RectTransform>();
    }

    /// <summary>Objeto vazio que ocupa o pai inteiro (para agrupar telas).</summary>
    public static RectTransform Grupo(Transform pai, string nome)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    /// <summary>Véu escuro que cobre a tela e bloqueia cliques no jogo.</summary>
    public static RectTransform Veu(Transform pai, string nome, float alfa = 0.7f)
    {
        var rt = Grupo(pai, nome);
        rt.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.06f, alfa);
        return rt;
    }

    public static RectTransform Posicionar(RectTransform rt, Vector2 ancora, Vector2 posicao, Vector2 tamanho, Vector2? pivo = null)
    {
        rt.anchorMin = rt.anchorMax = ancora;
        rt.pivot = pivo ?? ancora;
        rt.sizeDelta = tamanho;
        rt.anchoredPosition = posicao;
        return rt;
    }

    /// <summary>Cartão arredondado com sombra.</summary>
    public static RectTransform CriarCartao(Transform pai, string nome, Vector2 ancora, Vector2 posicao, Vector2 tamanho, Color? cor = null)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Image), typeof(Shadow));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        Posicionar(rt, ancora, posicao, tamanho, Meio);
        var img = go.GetComponent<Image>();
        img.sprite = GeradorDeSprites.Cartao();
        img.type = Image.Type.Sliced;
        img.color = cor ?? Cartao;
        var sombra = go.GetComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.45f);
        sombra.effectDistance = new Vector2(0f, -10f);
        return rt;
    }

    // ---------- Texto ----------

    public static Text CriarTexto(Transform pai, string nome, string conteudo, int tamanho, Vector2 ancora, Vector2 posicao, Vector2 area,
                                  TextAnchor alinhamento = TextAnchor.MiddleCenter, Color? cor = null, bool negrito = false, bool contorno = true)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Text));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        Posicionar(rt, ancora, posicao, area, Meio);

        var t = go.GetComponent<Text>();
        t.font = Fonte;
        t.text = conteudo;
        t.fontSize = tamanho;
        t.fontStyle = negrito ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = alinhamento;
        t.color = cor ?? Texto;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = true;
        if (contorno)
        {
            var sombra = go.AddComponent<Shadow>();
            sombra.effectColor = new Color(0f, 0f, 0f, 0.5f);
            sombra.effectDistance = new Vector2(0f, -3f);
        }
        return t;
    }

    // ---------- Imagens ----------

    public static Image CriarImagem(Transform pai, string nome, Sprite sprite, Color cor, Vector2 ancora, Vector2 posicao, Vector2 tamanho)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        Posicionar(rt, ancora, posicao, tamanho, Meio);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = cor;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>"Pílula" do HUD: fundo arredondado + ícone + texto. Devolve o texto.</summary>
    public static Text CriarPilula(Transform pai, string nome, Sprite icone, Color corIcone, Vector2 ancora, Vector2 posicao, float largura)
    {
        var fundo = CriarCartao(pai, nome, ancora, posicao, new Vector2(largura, 96f), new Color(0.08f, 0.09f, 0.14f, 0.82f));
        fundo.pivot = ancora;
        fundo.anchoredPosition = posicao;
        CriarImagem(fundo, "Icone", icone, corIcone, new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(58f, 58f));
        return CriarTexto(fundo, "Valor", "", 48, new Vector2(0f, 0.5f), new Vector2(94f + (largura - 110f) / 2f, 0f),
                          new Vector2(largura - 110f, 80f), TextAnchor.MiddleLeft, Texto, true);
    }

    // ---------- Botões ----------

    public enum TipoBotao { Principal, Secundario, Discreto }

    public static Button CriarBotao(Transform pai, string rotulo, Vector2 ancora, Vector2 posicao, Vector2 tamanho, Action acao,
                                    TipoBotao tipo = TipoBotao.Principal, Sprite icone = null)
    {
        var go = new GameObject("Botao " + rotulo, typeof(RectTransform), typeof(Image), typeof(Button), typeof(BotaoAnimado));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        Posicionar(rt, ancora, posicao, tamanho, Meio);

        var img = go.GetComponent<Image>();
        img.sprite = GeradorDeSprites.Cartao();
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = tamanho.y < 100f ? 1.4f : 1f;

        Color corFundo, corTexto;
        switch (tipo)
        {
            case TipoBotao.Secundario: corFundo = CartaoClaro; corTexto = Texto; break;
            case TipoBotao.Discreto: corFundo = new Color(1f, 1f, 1f, 0.08f); corTexto = TextoSuave; break;
            default: corFundo = Rosa; corTexto = TextoEscuro; break;
        }
        img.color = corFundo;

        // "Degrau" embaixo do botão: dá volume (estilo flat com profundidade).
        if (tipo != TipoBotao.Discreto)
        {
            var sombra = go.AddComponent<Shadow>();
            sombra.effectColor = tipo == TipoBotao.Principal ? RosaEscuro : new Color(0.08f, 0.08f, 0.12f);
            sombra.effectDistance = new Vector2(0f, -8f);
        }

        var botao = go.GetComponent<Button>();
        var cores = botao.colors;
        cores.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
        cores.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        botao.colors = cores;
        botao.onClick.AddListener(() => acao?.Invoke());

        int tamFonte = Mathf.RoundToInt(Mathf.Min(tamanho.y * 0.4f, 52f));
        if (!string.IsNullOrEmpty(rotulo))
        {
            float desvio = icone != null ? tamanho.y * 0.3f : 0f;
            CriarTexto(rt, "Rotulo", rotulo, tamFonte, Meio, new Vector2(desvio, 0f), tamanho, TextAnchor.MiddleCenter, corTexto, true, false);
        }
        if (icone != null)
        {
            float lado = tamanho.y * 0.5f;
            var pos = string.IsNullOrEmpty(rotulo) ? Vector2.zero : new Vector2(-tamanho.x / 2f + tamanho.y * 0.55f, 0f);
            CriarImagem(rt, "Icone", icone, corTexto, Meio, pos, new Vector2(lado, lado));
        }
        return botao;
    }
}

/// <summary>Botão que cresce ao passar o mouse e "afunda" ao ser tocado.</summary>
public class BotaoAnimado : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private float alvo = 1f, atual = 1f;
    private bool dentro;

    public void OnPointerEnter(PointerEventData e) { dentro = true; alvo = 1.05f; }
    public void OnPointerExit(PointerEventData e) { dentro = false; alvo = 1f; }
    public void OnPointerDown(PointerEventData e) => alvo = 0.93f;
    public void OnPointerUp(PointerEventData e) => alvo = dentro ? 1.05f : 1f;

    private void OnDisable()
    {
        alvo = atual = 1f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        atual = Mathf.Lerp(atual, alvo, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = Vector3.one * atual;
    }
}
