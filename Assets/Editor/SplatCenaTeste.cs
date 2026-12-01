using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using C = ConstrutorDeCena;

/// <summary>
/// Menu "Splat > Criar cena de teste": monta Assets/Scenes/Teste.unity,
/// uma sala com todos os tipos de superfície para experimentar a gosma.
/// </summary>
public static class SplatCenaTeste
{
    private const string CaminhoCena = "Assets/Scenes/Teste.unity";

    [MenuItem("Splat/Criar cena de teste")]
    public static void Criar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        C.Preparar();
        C.NovaCena();
        C.Sala();

        var obs = C.Grupo("Obstaculos");
        C.Bloco(obs, "Plataforma 1", new Vector2(-8f, -3f), new Vector2(5f, 0.6f), TipoSuperficie.Normal);
        C.Bloco(obs, "Plataforma 2", new Vector2(4f, 2f), new Vector2(4f, 0.6f), TipoSuperficie.Normal);
        C.Bloco(obs, "Pilar", new Vector2(-1f, 6f), new Vector2(0.8f, 6f), TipoSuperficie.Normal);
        C.Bloco(obs, "Espinhos Chao", new Vector2(-1f, -8.8f), new Vector2(6f, 0.4f), TipoSuperficie.Espinho);
        C.Bloco(obs, "Espinhos Teto", new Vector2(9f, 8.8f), new Vector2(5f, 0.4f), TipoSuperficie.Espinho);
        C.Bloco(obs, "Rampa de Gelo", new Vector2(10f, -6f), new Vector2(6f, 0.6f), TipoSuperficie.Gelo, 20f);
        C.Bloco(obs, "Parede Elastica", new Vector2(-12f, 4f), new Vector2(0.6f, 5f), TipoSuperficie.Elastica);

        var gosma = C.CriarGosma(new Vector2(-14f, -8.5f));
        C.CriarChegada(new Vector2(14.5f, 5f));
        C.CriarGerenciador(gosma, "Sala de teste", 30f, 5, proximaCena: "", cenaInicial: "");

        C.Salvar(CaminhoCena);
        if (!System.Array.Exists(EditorBuildSettings.scenes, c => c.path == CaminhoCena))
            EditorBuildSettings.scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes) { new EditorBuildSettingsScene(CaminhoCena, true) }.ToArray();

        Selection.activeGameObject = gosma.gameObject;
        Debug.Log("[Splat] Cena de teste criada em " + CaminhoCena + ". Aperte Play para testar.");
    }
}
