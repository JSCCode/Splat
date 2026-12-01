using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu "Splat > Criar menu principal": monta Assets/Scenes/MenuPrincipal.unity
/// e a coloca como primeira cena da build (é a que abre no navegador).
/// </summary>
public static class SplatMenu
{
    public const string Caminho = "Assets/Scenes/MenuPrincipal.unity";

    [MenuItem("Splat/Criar menu principal")]
    public static void Criar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.11f, 0.12f, 0.16f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        var materialUnlit = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        new GameObject("Fundo").AddComponent<FundoAnimado>().material = materialUnlit;
        new GameObject("MenuPrincipal").AddComponent<MenuPrincipal>();

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), Caminho);
        ColocarMenuPrimeiro();
        Debug.Log("[Splat] Menu principal criado em " + Caminho + " e colocado como primeira cena da build.");
    }

    /// <summary>Garante que o menu (se existir) seja a cena 0 da build.</summary>
    public static void ColocarMenuPrimeiro()
    {
        if (!System.IO.File.Exists(Caminho)) return;
        var resto = EditorBuildSettings.scenes.Where(c => c.path != Caminho);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Caminho, true) }.Concat(resto).ToArray();
    }
}
