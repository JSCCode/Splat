using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu "Splat > Criar cena de teste": monta Assets/Scenes/Teste.unity com a gosma
/// nova e uma sala com todos os tipos de superfície.
/// </summary>
public static class SplatCenaTeste
{
    private const string PastaGerados = "Assets/Sprites/Gerados";
    private const string PastaFisica = "Assets/Fisica";
    private const string CaminhoCena = "Assets/Scenes/Teste.unity";
    private const string MaterialUnlit = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

    private static Sprite circulo, quadrado;
    private static Material materialSprite;

    [MenuItem("Splat/Criar cena de teste")]
    public static void Criar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        circulo = GarantirSprite("Circulo", redondo: true);
        quadrado = GarantirSprite("Quadrado", redondo: false);
        materialSprite = AssetDatabase.LoadAssetAtPath<Material>(MaterialUnlit);
        var materialGelo = GarantirMaterialFisico("Gelo", atrito: 0f, quique: 0f);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Câmera fixa mostrando a sala inteira
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 10f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.11f, 0.12f, 0.16f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        // Sala: chão, teto e paredes (normal = gruda)
        var sala = new GameObject("Sala").transform;
        Bloco(sala, "Chao", new Vector2(0f, -9.5f), new Vector2(36f, 1f), TipoSuperficie.Normal);
        Bloco(sala, "Teto", new Vector2(0f, 9.5f), new Vector2(36f, 1f), TipoSuperficie.Normal);
        Bloco(sala, "Parede Esquerda", new Vector2(-17.5f, 0f), new Vector2(1f, 20f), TipoSuperficie.Normal);
        Bloco(sala, "Parede Direita", new Vector2(17.5f, 0f), new Vector2(1f, 20f), TipoSuperficie.Normal);

        // Plataformas e obstáculos
        var fase = new GameObject("Obstaculos").transform;
        Bloco(fase, "Plataforma 1", new Vector2(-8f, -3f), new Vector2(5f, 0.6f), TipoSuperficie.Normal);
        Bloco(fase, "Plataforma 2", new Vector2(4f, 2f), new Vector2(4f, 0.6f), TipoSuperficie.Normal);
        Bloco(fase, "Pilar", new Vector2(-1f, 6f), new Vector2(0.8f, 6f), TipoSuperficie.Normal);
        Bloco(fase, "Espinhos Chao", new Vector2(-1f, -8.8f), new Vector2(6f, 0.4f), TipoSuperficie.Espinho);
        Bloco(fase, "Espinhos Teto", new Vector2(9f, 8.8f), new Vector2(5f, 0.4f), TipoSuperficie.Espinho);
        var gelo = Bloco(fase, "Rampa de Gelo", new Vector2(10f, -6f), new Vector2(6f, 0.6f), TipoSuperficie.Gelo);
        gelo.transform.rotation = Quaternion.Euler(0f, 0f, 20f);
        gelo.GetComponent<Collider2D>().sharedMaterial = materialGelo;
        Bloco(fase, "Parede Elastica", new Vector2(-12f, 4f), new Vector2(0.6f, 5f), TipoSuperficie.Elastica);

        // Gosma
        var gosmaGo = new GameObject("Gosma");
        gosmaGo.transform.position = new Vector3(-14f, -8.5f, 0f);
        var rb = gosmaGo.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        gosmaGo.AddComponent<CircleCollider2D>().radius = 0.5f;
        var gosma = gosmaGo.AddComponent<Gosma>();

        var visualGo = new GameObject("Visual");
        visualGo.transform.SetParent(gosmaGo.transform, false);
        var sr = visualGo.AddComponent<SpriteRenderer>();
        sr.sprite = circulo;
        sr.color = new Color(1f, 0.48f, 0.78f); // rosa: não conflita com as cores das superfícies
        sr.sortingOrder = 10;
        if (materialSprite != null) sr.sharedMaterial = materialSprite;

        var trajetoriaGo = new GameObject("Trajetoria");
        var trajetoria = trajetoriaGo.AddComponent<TrajetoriaPontos>();
        trajetoria.material = materialSprite;

        var lancador = gosmaGo.AddComponent<LancadorGosma>();
        lancador.trajetoria = trajetoria;

        var visual = visualGo.AddComponent<VisualGosma>();
        visual.gosma = gosma;
        visual.lancador = lancador;

        // Chegada (fim da fase): círculo branco perto da parede direita
        var chegadaGo = new GameObject("Chegada");
        chegadaGo.transform.position = new Vector3(14.5f, 5f, 0f);
        chegadaGo.transform.localScale = Vector3.one * 1.4f;
        var srChegada = chegadaGo.AddComponent<SpriteRenderer>();
        srChegada.sprite = circulo;
        srChegada.color = Color.white;
        srChegada.sortingOrder = 5;
        if (materialSprite != null) srChegada.sharedMaterial = materialSprite;
        chegadaGo.AddComponent<CircleCollider2D>().isTrigger = true;
        chegadaGo.AddComponent<Chegada>();

        // Gerenciador da fase (vidas, tempo, pontos, pause, HUD)
        var gerenciador = new GameObject("GerenciadorFase").AddComponent<GerenciadorFase>();
        gerenciador.nomeDaFase = "Sala de teste";
        gerenciador.tempoPar = 30f;
        gerenciador.movimentosPar = 5;
        gerenciador.gosma = gosma;

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), CaminhoCena);
        AdicionarAoBuild(CaminhoCena);
        Selection.activeGameObject = gosmaGo;
        Debug.Log("[Splat] Cena de teste criada em " + CaminhoCena + ". Aperte Play para testar.");
    }

    private static GameObject Bloco(Transform pai, string nome, Vector2 posicao, Vector2 tamanho, TipoSuperficie tipo)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = posicao;
        go.transform.localScale = new Vector3(tamanho.x, tamanho.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = quadrado;
        if (materialSprite != null) sr.sharedMaterial = materialSprite;

        go.AddComponent<BoxCollider2D>(); // tamanho 1x1, multiplicado pela escala
        var sup = go.AddComponent<Superficie>();
        sup.tipo = tipo;
        sr.color = Superficie.CorDo(tipo);
        return go;
    }

    private static Sprite GarantirSprite(string nome, bool redondo)
    {
        string caminho = PastaGerados + "/" + nome + ".png";
        if (!File.Exists(caminho))
        {
            Directory.CreateDirectory(PastaGerados);
            const int tam = 64;
            var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
            float raio = tam / 2f - 1f;
            var centro = new Vector2(tam / 2f - 0.5f, tam / 2f - 0.5f);
            for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
            {
                float a = redondo ? Mathf.Clamp01(raio - Vector2.Distance(new Vector2(x, y), centro) + 0.5f) : 1f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            File.WriteAllBytes(caminho, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(caminho);

            var importador = (TextureImporter)AssetImporter.GetAtPath(caminho);
            importador.textureType = TextureImporterType.Sprite;
            importador.spriteImportMode = SpriteImportMode.Single;
            importador.spritePixelsPerUnit = tam; // 1 unidade de lado
            importador.filterMode = redondo ? FilterMode.Bilinear : FilterMode.Point;
            importador.alphaIsTransparency = true;
            importador.mipmapEnabled = false;
            importador.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }

    private static PhysicsMaterial2D GarantirMaterialFisico(string nome, float atrito, float quique)
    {
        string caminho = PastaFisica + "/" + nome + ".physicsMaterial2D";
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(caminho);
        if (mat != null) return mat;

        Directory.CreateDirectory(PastaFisica);
        mat = new PhysicsMaterial2D(nome) { friction = atrito, bounciness = quique };
        AssetDatabase.CreateAsset(mat, caminho);
        AssetDatabase.SaveAssets();
        return mat;
    }

    private static void AdicionarAoBuild(string caminho)
    {
        var cenas = EditorBuildSettings.scenes.ToList();
        if (cenas.Any(c => c.path == caminho)) return;
        cenas.Insert(0, new EditorBuildSettingsScene(caminho, true));
        EditorBuildSettings.scenes = cenas.ToArray();
    }
}
