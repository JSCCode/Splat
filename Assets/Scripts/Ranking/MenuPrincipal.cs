using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using E = EstiloUI;

/// <summary>
/// Menu principal montado por código: título animado, Jogar, Como jogar, Ranking
/// e o nome do jogador (pedido só na primeira vez, guardado no navegador/aparelho).
/// </summary>
public class MenuPrincipal : MonoBehaviour
{
    [Tooltip("Primeira fase da campanha.")]
    public string primeiraFase = "Fase1";

    private RectTransform raiz;
    private GameObject telaInicial, telaNome, telaRanking, telaComoJogar;
    private Text txtJogandoComo, txtAvisoNome;
    private InputField campoNome;
    private PainelRanking ranking;
    private bool jogarDepoisDoNome;

    private RectTransform[] letras;
    private RectTransform mascote, sombraMascote;

    private void Start()
    {
        Time.timeScale = 1f;
        Construir();
        MostrarInicial();

        // Adianta o login do ranking em segundo plano (erros aparecem só ao abrir o ranking).
        EmSegundoPlano(ServicoRanking.GarantirLogin());
    }

    private void Update()
    {
        // Letras do título pulando em onda
        if (letras != null)
            for (int i = 0; i < letras.Length; i++)
            {
                float y = Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 3f - i * 0.5f)) * 22f;
                letras[i].anchoredPosition = new Vector2(letras[i].anchoredPosition.x, 330f + y);
            }

        // Gosma mascote quicando (achata ao tocar o chão)
        if (mascote != null)
        {
            float t = Mathf.Repeat(Time.unscaledTime * 1.4f, 1f);
            float altura = 4f * t * (1f - t);                   // parábola 0..1
            float achata = t < 0.08f || t > 0.92f ? 0.25f : 0f;
            mascote.anchoredPosition = new Vector2(-610f, -335f + altura * 190f);
            mascote.localScale = new Vector3(1f + achata, 1f - achata * 0.8f, 1f);
            sombraMascote.localScale = new Vector3(1.1f - altura * 0.5f, 1f, 1f);
        }
    }

    /// <summary>Roda uma tarefa do ranking sem travar o menu; erros vão só para o log.
    /// (await em vez de ContinueWith: no navegador não há threads.)</summary>
    private static async void EmSegundoPlano(System.Threading.Tasks.Task tarefa)
    {
        try { await tarefa; }
        catch (Exception e) { Debug.LogWarning("[Ranking] " + e.GetBaseException().Message); }
    }

    // ---------- Ações ----------

    private void Jogar()
    {
        if (!Jogador.TemNome)
        {
            jogarDepoisDoNome = true;
            MostrarNome();
            return;
        }
        Partida.Iniciar();
        Transicao.Carregar(primeiraFase);
    }

    private void ConfirmarNome()
    {
        string nome = Jogador.Limpar(campoNome.text);
        if (nome.Length < 2)
        {
            txtAvisoNome.text = "Use pelo menos 2 letras ou números.";
            return;
        }
        Jogador.Nome = nome;
        EmSegundoPlano(ServicoRanking.EnviarNome());

        if (jogarDepoisDoNome) Jogar();
        else MostrarInicial();
    }

    private async void AbrirRanking()
    {
        Mostrar(telaRanking);
        ranking.MostrarMensagem("Carregando...");
        try
        {
            var resultado = await ServicoRanking.BuscarRanking();
            if (this != null) ranking.Mostrar(resultado);
        }
        catch (Exception e)
        {
            if (this != null) ranking.MostrarMensagem(ServicoRanking.ExplicarErro(e));
        }
    }

    private void MostrarInicial()
    {
        txtJogandoComo.text = Jogador.TemNome ? $"Jogando como <b>{Jogador.Nome}</b>" : "";
        Mostrar(telaInicial);
    }

    private void MostrarNome()
    {
        campoNome.text = Jogador.Nome;
        txtAvisoNome.text = "";
        Mostrar(telaNome);
        campoNome.Select();
        campoNome.ActivateInputField();
    }

    private void Mostrar(GameObject tela)
    {
        foreach (var t in new[] { telaInicial, telaNome, telaRanking, telaComoJogar })
            t.SetActive(t == tela);
        if (tela != telaInicial) StartCoroutine(Surgir(tela.transform));
    }

    private static IEnumerator Surgir(Transform tela)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
        {
            tela.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, 1f - Mathf.Pow(1f - t, 3f));
            yield return null;
        }
        tela.localScale = Vector3.one;
    }

    // ---------- Construção ----------

    private void Construir()
    {
        raiz = E.CriarCanvas("Menu", 10);
        ConstruirInicial();
        ConstruirComoJogar();
        ConstruirNome();
        ConstruirRanking();
    }

    private void ConstruirInicial()
    {
        telaInicial = E.Grupo(raiz, "Inicial").gameObject;
        var t = telaInicial.transform;

        // Título com letras separadas (para pular em onda)
        const string titulo = "Splat!";
        letras = new RectTransform[titulo.Length];
        var textos = new Text[titulo.Length];
        float total = 0f;
        for (int i = 0; i < titulo.Length; i++)
        {
            textos[i] = E.CriarTexto(t, "Letra", titulo[i].ToString(), 230, E.Meio, Vector2.zero, new Vector2(200f, 260f),
                                     TextAnchor.MiddleCenter, E.Rosa, true);
            total += textos[i].preferredWidth;
        }
        // Posiciona cada letra pela largura real dela (o "l" é mais estreito que o "S").
        float cursor = -total / 2f;
        for (int i = 0; i < titulo.Length; i++)
        {
            float w = textos[i].preferredWidth;
            textos[i].rectTransform.anchoredPosition = new Vector2(cursor + w / 2f, 330f);
            cursor += w;
            var sombra = textos[i].GetComponent<Shadow>();
            sombra.effectColor = E.RosaEscuro;
            sombra.effectDistance = new Vector2(0f, -12f);
            letras[i] = textos[i].rectTransform;
        }
        E.CriarTexto(t, "Subtitulo", "Puxe, solte e grude.", 46, E.Meio, new Vector2(0f, 160f), new Vector2(1200f, 70f),
                     TextAnchor.MiddleCenter, E.TextoSuave);

        // Botões
        E.CriarBotao(t, "Jogar", E.Meio, new Vector2(0f, 10f), new Vector2(600f, 150f), Jogar);
        E.CriarBotao(t, "Como jogar", E.Meio, new Vector2(-155f, -160f), new Vector2(290f, 110f),
                     () => Mostrar(telaComoJogar), E.TipoBotao.Secundario);
        E.CriarBotao(t, "Ranking", E.Meio, new Vector2(155f, -160f), new Vector2(290f, 110f), AbrirRanking,
                     E.TipoBotao.Secundario, GeradorDeSprites.Estrela());

        txtJogandoComo = E.CriarTexto(t, "Jogando como", "", 34, E.Meio, new Vector2(0f, -290f), new Vector2(1000f, 50f),
                                      TextAnchor.MiddleCenter, E.TextoSuave);
        E.CriarBotao(t, "Trocar nome", E.Meio, new Vector2(0f, -360f), new Vector2(280f, 70f),
                     () => { jogarDepoisDoNome = false; MostrarNome(); }, E.TipoBotao.Discreto);

        // Mascote: uma gosma com olhos quicando ao lado
        sombraMascote = E.CriarImagem(t, "Sombra", GeradorDeSprites.Circulo(), new Color(0f, 0f, 0f, 0.35f), E.Meio,
                                      new Vector2(-610f, -335f), new Vector2(170f, 34f)).rectTransform;
        sombraMascote.GetComponent<Image>().preserveAspect = false;
        mascote = E.CriarImagem(t, "Mascote", GeradorDeSprites.Bola(), E.Rosa, E.Meio, new Vector2(-610f, -335f), new Vector2(170f, 170f)).rectTransform;
        mascote.pivot = new Vector2(0.5f, 0f);
        foreach (float x in new[] { -30f, 30f })
        {
            var olho = E.CriarImagem(mascote, "Olho", GeradorDeSprites.Circulo(), Color.white, new Vector2(0.5f, 0f), new Vector2(x, 105f), new Vector2(42f, 50f));
            olho.preserveAspect = false;
            E.CriarImagem(olho.rectTransform, "Pupila", GeradorDeSprites.Circulo(), new Color(0.12f, 0.07f, 0.15f), E.Meio, new Vector2(7f, -2f), new Vector2(22f, 22f));
        }

        // Chão verde da mascote e, do outro lado, espinhos e o portal
        var chao = E.CriarImagem(t, "Chao", GeradorDeSprites.Bloco(), Superficie.CorDo(TipoSuperficie.Normal), E.Meio,
                                 new Vector2(-610f, -365f), new Vector2(300f, 60f));
        chao.type = Image.Type.Sliced;
        chao.preserveAspect = false;
        chao.transform.SetAsFirstSibling(); // atrás da mascote e da sombra
        E.CriarImagem(t, "Espinhos", GeradorDeSprites.Padrao(TipoSuperficie.Espinho), Superficie.CorDo(TipoSuperficie.Espinho), E.Meio,
                      new Vector2(610f, -345f), new Vector2(260f, 60f)).preserveAspect = false;
        var alvo = E.CriarImagem(t, "Portal", GeradorDeSprites.Portal(), new Color(1f, 0.9f, 0.45f), E.Meio, new Vector2(610f, -180f), new Vector2(170f, 170f));
        alvo.gameObject.AddComponent<Girar>();

    }

    private void ConstruirComoJogar()
    {
        telaComoJogar = E.Veu(raiz, "Como jogar", 0.55f).gameObject;
        var c = E.CriarCartao(telaComoJogar.transform, "Cartao", E.Meio, Vector2.zero, new Vector2(1500f, 900f));
        E.CriarTexto(c, "Titulo", "Como jogar", 80, E.Meio, new Vector2(0f, 370f), new Vector2(1400f, 100f), TextAnchor.MiddleCenter, E.Rosa, true);

        // Controles
        E.CriarImagem(c, "Icone", GeradorDeSprites.Salto(), E.Rosa, E.Meio, new Vector2(-620f, 240f), new Vector2(90f, 90f));
        E.CriarTexto(c, "Controle",
                     "<b>Toque ou clique, puxe para trás e solte.</b>\nQuanto mais longe puxar, mais forte o lançamento. Os pontinhos mostram o caminho.",
                     36, E.Meio, new Vector2(60f, 240f), new Vector2(1240f, 120f), TextAnchor.MiddleLeft, E.Texto);
        E.CriarImagem(c, "Icone", GeradorDeSprites.Coracao(), new Color(1f, 0.32f, 0.52f), E.Meio, new Vector2(-620f, 120f), new Vector2(80f, 80f));
        E.CriarTexto(c, "Regra",
                     "Só dá para lançar grudado. Você tem <b>6 vidas</b> para a campanha toda; corações escondidos dão vidas extras.",
                     36, E.Meio, new Vector2(60f, 120f), new Vector2(1240f, 110f), TextAnchor.MiddleLeft, E.Texto);

        // Legenda de cores
        var itens = new (TipoSuperficie tipo, string nome, string efeito)[]
        {
            (TipoSuperficie.Normal, "Verde", "gruda"),
            (TipoSuperficie.Espinho, "Vermelho", "mata"),
            (TipoSuperficie.Liso, "Cinza", "não gruda"),
            (TipoSuperficie.Gelo, "Azul", "escorrega"),
            (TipoSuperficie.Elastica, "Amarelo", "quica"),
            (TipoSuperficie.Movel, "Roxo", "se move"),
            (TipoSuperficie.Desmorona, "Laranja", "cai em 2 s"),
        };
        for (int i = 0; i < itens.Length; i++)
        {
            int col = i % 4, lin = i / 4;
            var pos = new Vector2(-540f + col * 360f, -40f - lin * 150f);
            var bloco = E.CriarImagem(c, "Bloco", GeradorDeSprites.Bloco(), Superficie.CorDo(itens[i].tipo), E.Meio, pos + new Vector2(-95f, 0f), new Vector2(110f, 80f));
            bloco.type = Image.Type.Sliced;
            bloco.preserveAspect = false;
            if (itens[i].tipo == TipoSuperficie.Espinho)
            {
                bloco.color = VisualSuperficie.Escurecer(bloco.color, 0.45f);
                var dentes = E.CriarImagem(bloco.rectTransform, "Dentes", GeradorDeSprites.Padrao(TipoSuperficie.Espinho),
                                           Superficie.CorDo(TipoSuperficie.Espinho), E.Meio, Vector2.zero, new Vector2(96f, 60f));
                dentes.preserveAspect = false;
            }
            E.CriarTexto(c, "Nome", $"<b>{itens[i].nome}</b>\n{itens[i].efeito}", 32, E.Meio, pos + new Vector2(70f, 0f), new Vector2(200f, 100f),
                         TextAnchor.MiddleLeft, E.Texto, false, false);
        }
        E.CriarTexto(c, "Dica", "Vento (riscos azuis) empurra você no ar.  Chegue ao portal dourado!", 32, E.Meio, new Vector2(0f, -320f),
                     new Vector2(1400f, 50f), TextAnchor.MiddleCenter, E.TextoSuave);
        E.CriarBotao(c, "Entendi!", E.Meio, new Vector2(0f, -400f), new Vector2(420f, 100f), MostrarInicial);
    }

    private void ConstruirNome()
    {
        telaNome = E.Veu(raiz, "Nome", 0.55f).gameObject;
        var c = E.CriarCartao(telaNome.transform, "Cartao", E.Meio, Vector2.zero, new Vector2(1100f, 640f));
        E.CriarTexto(c, "Pergunta", "Como você quer aparecer no ranking?", 56, E.Meio, new Vector2(0f, 210f), new Vector2(1040f, 90f),
                     TextAnchor.MiddleCenter, E.Texto, true);
        campoNome = CampoDeTexto(c, new Vector2(0f, 70f), new Vector2(760f, 120f));
        txtAvisoNome = E.CriarTexto(c, "Aviso", "", 32, E.Meio, new Vector2(0f, -30f), new Vector2(1000f, 50f), TextAnchor.MiddleCenter, E.Vermelho);
        E.CriarBotao(c, "Começar", E.Meio, new Vector2(0f, -130f), new Vector2(520f, 120f), ConfirmarNome);
        E.CriarBotao(c, "Voltar", E.Meio, new Vector2(0f, -250f), new Vector2(300f, 80f), MostrarInicial, E.TipoBotao.Discreto);
        campoNome.onEndEdit.AddListener(_ =>
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ConfirmarNome();
        });
    }

    private void ConstruirRanking()
    {
        telaRanking = E.Veu(raiz, "Ranking", 0.55f).gameObject;
        ranking = new PainelRanking(telaRanking.transform, E.Meio, new Vector2(0f, 40f), new Vector2(820f, 860f));
        E.CriarBotao(telaRanking.transform, "Voltar", E.Meio, new Vector2(0f, -470f), new Vector2(360f, 90f), MostrarInicial, E.TipoBotao.Secundario);
    }

    private static InputField CampoDeTexto(Transform pai, Vector2 posicao, Vector2 tamanho)
    {
        var go = new GameObject("Campo Nome", typeof(RectTransform), typeof(Image), typeof(InputField));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        E.Posicionar(rt, E.Meio, posicao, tamanho, E.Meio);
        var img = go.GetComponent<Image>();
        img.sprite = GeradorDeSprites.Cartao();
        img.type = Image.Type.Sliced;
        img.color = new Color(1f, 1f, 1f, 0.95f);

        var texto = E.CriarTexto(rt, "Texto", "", 56, E.Meio, Vector2.zero, tamanho - new Vector2(60f, 0f), TextAnchor.MiddleCenter, E.TextoEscuro, true, false);
        texto.supportRichText = false;
        var dica = E.CriarTexto(rt, "Dica", "Seu nome", 50, E.Meio, Vector2.zero, tamanho - new Vector2(60f, 0f), TextAnchor.MiddleCenter,
                                new Color(0.1f, 0.1f, 0.12f, 0.35f), false, false);
        dica.fontStyle = FontStyle.Italic;

        var campo = go.GetComponent<InputField>();
        campo.textComponent = texto;
        campo.placeholder = dica;
        campo.characterLimit = 16;
        campo.lineType = InputField.LineType.SingleLine;
        campo.selectionColor = new Color(E.Rosa.r, E.Rosa.g, E.Rosa.b, 0.4f);
        return campo;
    }
}

/// <summary>Gira o objeto continuamente (decoração).</summary>
public class Girar : MonoBehaviour
{
    public float grausPorSegundo = -60f;
    private void Update() => transform.Rotate(0f, 0f, grausPorSegundo * Time.unscaledDeltaTime);
}
