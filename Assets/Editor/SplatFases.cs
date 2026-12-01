using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using C = ConstrutorDeCena;

/// <summary>
/// Menu "Splat > Criar fases": monta todas as fases descritas em
/// Assets/Editor/Fases/fases.json, encadeadas (1 → 2 → ... → vitória),
/// e as coloca no início da build.
///
/// Para mudar uma fase: edite o fases.json, confira com
///   python Ferramentas/simular_fases.py
/// e rode o menu de novo. Rodar o menu SOBRESCREVE as cenas das fases.
/// </summary>
public static class SplatFases
{
    private const string Arquivo = "Assets/Editor/Fases/fases.json";
    private const string PastaCenas = "Assets/Scenes/Fases";

    [MenuItem("Splat/Criar fases")]
    public static void CriarTodas()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var lista = JsonUtility.FromJson<ListaDeFases>(File.ReadAllText(Arquivo));
        if (lista?.fases == null || lista.fases.Length == 0)
        {
            EditorUtility.DisplayDialog("Splat", "Nenhuma fase encontrada em " + Arquivo, "OK");
            return;
        }

        if (Directory.Exists(PastaCenas) && Directory.GetFiles(PastaCenas, "*.unity").Length > 0 &&
            !EditorUtility.DisplayDialog("Splat",
                $"Recriar as {lista.fases.Length} fases? Ajustes feitos à mão nas cenas serão perdidos " +
                "(para mudanças permanentes, edite o fases.json).",
                "Recriar", "Cancelar"))
            return;

        C.Preparar();
        var caminhos = new string[lista.fases.Length];
        for (int i = 0; i < lista.fases.Length; i++)
        {
            string proxima = i + 1 < lista.fases.Length ? "Fase" + (i + 2) : "";
            caminhos[i] = $"{PastaCenas}/Fase{i + 1}.unity";
            CriarFase(lista.fases[i], proxima, caminhos[i]);
        }

        // Remove do build fases antigas que não existem mais no arquivo.
        EditorBuildSettings.scenes = EditorBuildSettings.scenes
            .Where(c => !c.path.StartsWith(PastaCenas + "/") || caminhos.Contains(c.path))
            .ToArray();
        C.DefinirInicioDoBuild(caminhos);
        SplatMenu.ColocarMenuPrimeiro();

        EditorSceneManager.OpenScene(caminhos[0]);
        Debug.Log($"[Splat] {caminhos.Length} fases criadas em {PastaCenas}. A Fase 1 está aberta: aperte Play.");
    }

    private static void CriarFase(FaseDef f, string proximaCena, string caminho)
    {
        C.NovaCena();

        // Sala
        var sala = C.Grupo("Sala");
        var paredes = Tipo(string.IsNullOrEmpty(f.paredes) ? "Liso" : f.paredes);
        C.Bloco(sala, "Parede Esquerda", new Vector2(-17.5f, 0f), new Vector2(1f, 20f), paredes);
        C.Bloco(sala, "Parede Direita", new Vector2(17.5f, 0f), new Vector2(1f, 20f), paredes);
        if (!string.IsNullOrEmpty(f.chao)) C.Bloco(sala, "Chao", new Vector2(0f, -9.5f), new Vector2(36f, 1f), Tipo(f.chao));
        if (!string.IsNullOrEmpty(f.teto)) C.Bloco(sala, "Teto", new Vector2(0f, 9.5f), new Vector2(36f, 1f), Tipo(f.teto));

        // Blocos
        var obs = C.Grupo("Obstaculos");
        foreach (var b in f.blocos)
        {
            var centro = new Vector2(b.x, b.y);
            var tamanho = new Vector2(b.w, b.h > 0 ? b.h : 0.6f);

            switch (b.tipo)
            {
                case "Vento":
                    C.Vento(obs, b.nome, centro, tamanho, b.forca, b.rot);
                    break;
                case "Girador":
                    C.Girador(obs, b.nome, centro, b.w, b.graus, b.rot);
                    break;
                case "Desmorona":
                    C.Desmorona(obs, b.nome, centro, tamanho, b.tempoAteCair > 0 ? b.tempoAteCair : 2f);
                    break;
                default:
                    var tipo = Tipo(b.tipo);
                    bool movel = b.dx != 0 || b.dy != 0 || b.graus != 0;
                    var go = movel
                        ? C.BlocoMovel(obs, b.nome, centro, tamanho, tipo, new Vector2(b.dx, b.dy), b.periodo, b.defasagem, b.graus)
                        : C.Bloco(obs, b.nome, centro, tamanho, tipo, b.rot);
                    if (movel && b.rot != 0) go.transform.rotation = Quaternion.Euler(0f, 0f, b.rot);
                    if (b.quique > 0) go.GetComponent<Superficie>().quique = b.quique;
                    break;
            }
        }

        // Gosma, chegada, corações e gerenciador
        var gosma = C.CriarGosma(new Vector2(f.inicio.x, f.inicio.y));
        C.CriarChegada(new Vector2(f.chegada.x, f.chegada.y));
        if (f.coracoes != null)
            foreach (var c in f.coracoes) C.CriarCoracao(new Vector2(c.x, c.y));

        C.CriarGerenciador(gosma, f.nome, f.tempoPar, f.movimentosPar, proximaCena, cenaInicial: "Fase1", dica: f.dica);
        C.Salvar(caminho);
    }

    private static TipoSuperficie Tipo(string nome)
    {
        if (Enum.TryParse(nome, out TipoSuperficie t)) return t;
        Debug.LogWarning($"[Splat] Tipo de superfície desconhecido '{nome}', usando Normal.");
        return TipoSuperficie.Normal;
    }

    // ---------- Formato do fases.json (JsonUtility ignora os campos extras, como 'rota') ----------

    [Serializable] private class ListaDeFases { public FaseDef[] fases; }

    [Serializable] private class Ponto { public float x, y; }

    [Serializable]
    private class FaseDef
    {
        public string nome, dica;
        public float tempoPar;
        public int movimentosPar;
        public string chao, teto, paredes;
        public Ponto inicio, chegada;
        public Ponto[] coracoes;
        public BlocoDef[] blocos;
    }

    [Serializable]
    private class BlocoDef
    {
        public string nome, tipo;
        public float x, y, w, h, rot;
        public float dx, dy, periodo, defasagem, graus;
        public float tempoAteCair, forca, quique;
    }
}
