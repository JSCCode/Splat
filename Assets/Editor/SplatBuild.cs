using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menus "Splat > Gerar build WebGL" e "Splat > Gerar build WebGL e abrir no navegador".
/// Configura o projeto para o itch.io (compressão Gzip com fallback, tela 16:9),
/// gera a build em Builds/WebGL e cria Builds/Splat-WebGL.zip pronto para enviar.
/// </summary>
public static class SplatBuild
{
    private const string Pasta = "Builds/WebGL";
    private const string Zip = "Builds/Splat-WebGL.zip";

    [MenuItem("Splat/Gerar build WebGL")]
    public static void Gerar() => Construir(abrirNoNavegador: false);

    [MenuItem("Splat/Gerar build WebGL e abrir no navegador")]
    public static void GerarEAbrir() => Construir(abrirNoNavegador: true);

    private static void Construir(bool abrirNoNavegador)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("Splat",
                "O módulo WebGL não está instalado.\n\nNo Unity Hub: Installs > ⋮ da versão 6000.3.8f1 > Add modules > WebGL Build Support.",
                "OK");
            return;
        }

        ConfigurarParaItch();

        var cenas = EditorBuildSettings.scenes.Where(c => c.enabled).Select(c => c.path).ToArray();
        if (cenas.Length == 0 || !cenas[0].EndsWith("MenuPrincipal.unity"))
        {
            EditorUtility.DisplayDialog("Splat",
                "A primeira cena da build precisa ser o menu principal.\nUse Splat > Criar menu principal e tente de novo.", "OK");
            return;
        }

        var opcoes = new BuildPlayerOptions
        {
            scenes = cenas,
            locationPathName = Pasta,
            target = BuildTarget.WebGL,
            options = abrirNoNavegador ? BuildOptions.AutoRunPlayer : BuildOptions.None
        };
        BuildReport relatorio = BuildPipeline.BuildPlayer(opcoes);
        if (relatorio.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Splat", "A build falhou. Veja os erros no Console.", "OK");
            return;
        }

        if (File.Exists(Zip)) File.Delete(Zip);
        ZipFile.CreateFromDirectory(Pasta, Zip, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: false);

        long mb = new FileInfo(Zip).Length / (1024 * 1024);
        Debug.Log($"[Splat] Build WebGL pronta em {Pasta}. Arquivo para o itch.io: {Zip} ({mb} MB).");
        if (!abrirNoNavegador) EditorUtility.RevealInFinder(Zip);
    }

    /// <summary>Ajustes que fazem a build funcionar bem no itch.io e no celular.</summary>
    private static void ConfigurarParaItch()
    {
        PlayerSettings.productName = "Splat!";
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = true;

        // O itch.io não envia os cabeçalhos de compressão: o fallback descompacta no navegador.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.WebGL.showDiagnostics = false;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        AssetDatabase.SaveAssets();
    }
}
