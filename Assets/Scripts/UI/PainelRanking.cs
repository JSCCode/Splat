using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cartão do ranking global: até 10 linhas com posição (medalha para os 3 primeiros),
/// nome e pontos, com o jogador destacado. Usado na tela final e no menu.
/// </summary>
public class PainelRanking
{
    private const int Linhas = 10;
    private const float AlturaLinha = 52f;

    public RectTransform Raiz { get; }
    private readonly Text mensagem;
    private readonly Linha[] linhas = new Linha[Linhas];
    private readonly Linha minha;
    private readonly Text tituloMinha;

    private class Linha
    {
        public RectTransform raiz;
        public Image fundo, medalha;
        public Text posicao, nome, pontos;
    }

    public PainelRanking(Transform pai, Vector2 ancora, Vector2 posicao, Vector2 tamanho)
    {
        Raiz = EstiloUI.CriarCartao(pai, "Ranking", ancora, posicao, tamanho);
        float topo = tamanho.y / 2f;
        EstiloUI.CriarImagem(Raiz, "Icone", GeradorDeSprites.Estrela(), EstiloUI.Ouro, EstiloUI.Meio, new Vector2(-200f, topo - 62f), new Vector2(54f, 54f));
        EstiloUI.CriarTexto(Raiz, "Titulo", "Ranking global", 50, EstiloUI.Meio, new Vector2(30f, topo - 62f), new Vector2(380f, 70f), TextAnchor.MiddleCenter, EstiloUI.Texto, true);

        float larguraLinha = tamanho.x - 60f;
        float y0 = topo - 140f;
        for (int i = 0; i < Linhas; i++)
            linhas[i] = CriarLinha(Raiz, new Vector2(0f, y0 - i * AlturaLinha), larguraLinha, i % 2 == 0);

        tituloMinha = EstiloUI.CriarTexto(Raiz, "Sua posicao", "Sua posição", 28, EstiloUI.Meio, new Vector2(0f, y0 - Linhas * AlturaLinha - 6f),
                                          new Vector2(larguraLinha, 40f), TextAnchor.MiddleCenter, EstiloUI.TextoSuave, false, false);
        minha = CriarLinha(Raiz, new Vector2(0f, y0 - Linhas * AlturaLinha - 52f), larguraLinha, false);

        mensagem = EstiloUI.CriarTexto(Raiz, "Mensagem", "", 38, EstiloUI.Meio, new Vector2(0f, -20f), new Vector2(tamanho.x - 80f, 300f),
                                       TextAnchor.MiddleCenter, EstiloUI.TextoSuave);
        MostrarMensagem("Carregando...");
    }

    private Linha CriarLinha(Transform pai, Vector2 posicao, float largura, bool zebra)
    {
        var l = new Linha();
        var go = new GameObject("Linha", typeof(RectTransform), typeof(Image));
        l.raiz = go.GetComponent<RectTransform>();
        l.raiz.SetParent(pai, false);
        EstiloUI.Posicionar(l.raiz, EstiloUI.Meio, posicao, new Vector2(largura, AlturaLinha - 6f), EstiloUI.Meio);
        l.fundo = go.GetComponent<Image>();
        l.fundo.sprite = GeradorDeSprites.Cartao();
        l.fundo.type = Image.Type.Sliced;
        l.fundo.pixelsPerUnitMultiplier = 2.2f;
        l.fundo.color = zebra ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0f);

        float esq = -largura / 2f;
        l.medalha = EstiloUI.CriarImagem(l.raiz, "Medalha", GeradorDeSprites.Circulo(), EstiloUI.Ouro, EstiloUI.Meio, new Vector2(esq + 40f, 0f), new Vector2(40f, 40f));
        l.posicao = EstiloUI.CriarTexto(l.raiz, "Posicao", "", 28, EstiloUI.Meio, new Vector2(esq + 40f, 0f), new Vector2(70f, 46f),
                                        TextAnchor.MiddleCenter, EstiloUI.Texto, true, false);
        l.nome = EstiloUI.CriarTexto(l.raiz, "Nome", "", 32, EstiloUI.Meio, new Vector2(esq + 90f + (largura - 300f) / 2f, 0f), new Vector2(largura - 300f, 46f),
                                     TextAnchor.MiddleLeft, EstiloUI.Texto, false, false);
        l.pontos = EstiloUI.CriarTexto(l.raiz, "Pontos", "", 32, EstiloUI.Meio, new Vector2(largura / 2f - 100f, 0f), new Vector2(180f, 46f),
                                       TextAnchor.MiddleRight, EstiloUI.Ouro, true, false);
        l.raiz.gameObject.SetActive(false);
        return l;
    }

    public void MostrarMensagem(string texto)
    {
        mensagem.text = texto;
        mensagem.gameObject.SetActive(true);
        foreach (var l in linhas) l.raiz.gameObject.SetActive(false);
        minha.raiz.gameObject.SetActive(false);
        tituloMinha.gameObject.SetActive(false);
    }

    public void Mostrar(ResultadoRanking resultado)
    {
        List<LinhaRanking> top = ServicoRanking.Linhas(resultado, out LinhaRanking? fora);
        if (top.Count == 0)
        {
            MostrarMensagem("Ninguém no ranking ainda.\nSeja o primeiro!");
            return;
        }
        mensagem.gameObject.SetActive(false);
        for (int i = 0; i < linhas.Length; i++)
        {
            bool tem = i < top.Count;
            linhas[i].raiz.gameObject.SetActive(tem);
            if (tem) Preencher(linhas[i], top[i], i % 2 == 0);
        }
        tituloMinha.gameObject.SetActive(fora.HasValue);
        minha.raiz.gameObject.SetActive(fora.HasValue);
        if (fora.HasValue) Preencher(minha, fora.Value, false);
    }

    private static void Preencher(Linha l, LinhaRanking d, bool zebra)
    {
        l.posicao.text = d.posicao.ToString();
        l.nome.text = d.eu ? d.nome + "  (você)" : d.nome;
        l.pontos.text = d.pontos.ToString("N0");

        bool medalha = d.posicao <= 3;
        l.medalha.enabled = medalha;
        l.medalha.color = d.posicao == 1 ? EstiloUI.Ouro : d.posicao == 2 ? EstiloUI.Prata : EstiloUI.Bronze;
        l.posicao.color = medalha ? EstiloUI.TextoEscuro : EstiloUI.TextoSuave;

        l.fundo.color = d.eu ? new Color(EstiloUI.Rosa.r, EstiloUI.Rosa.g, EstiloUI.Rosa.b, 0.3f)
                             : zebra ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0f);
        l.nome.fontStyle = d.eu ? FontStyle.Bold : FontStyle.Normal;
    }
}
