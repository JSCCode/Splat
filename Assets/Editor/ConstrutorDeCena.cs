using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Peças para montar cenas de fase por código (usado pelos menus Splat).
/// Coordenadas: câmera ortográfica de tamanho 10, centro em (0, 0).
/// A área visível em 16:9 vai de x = -17,7 a 17,7 e de y = -10 a 10.
/// </summary>
public static class ConstrutorDeCena
{
    private const string PastaGerados = "Assets/Sprites/Gerados";
    private const string PastaFisica = "Assets/Fisica";
    private const string MaterialUnlit = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

    private static Sprite circulo, quadrado;
    private static Material materialSprite;
    private static PhysicsMaterial2D materialGelo;

    /// <summary>Garante sprites e materiais. Chamar antes de montar.</summary>
    public static void Preparar()
    {
        circulo = GarantirSprite("Circulo", redondo: true);
        quadrado = GarantirSprite("Quadrado", redondo: false);
        materialSprite = AssetDatabase.LoadAssetAtPath<Material>(MaterialUnlit);
        materialGelo = GarantirMaterialFisico("Gelo", atrito: 0f, quique: 0f);
    }

    public static void NovaCena()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 10f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.11f, 0.12f, 0.16f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<CameraAjuste>();   // a fase cabe em qualquer formato de tela

        new GameObject("Fundo").AddComponent<FundoAnimado>().material = materialSprite;
    }

    public static Transform Grupo(string nome) => new GameObject(nome).transform;

    /// <summary>Paredes laterais e, opcionalmente, chão e teto inteiros, todos do tipo dado.</summary>
    public static Transform Sala(bool chao = true, bool teto = true, TipoSuperficie tipo = TipoSuperficie.Normal)
    {
        var sala = Grupo("Sala");
        if (chao) Bloco(sala, "Chao", new Vector2(0f, -9.5f), new Vector2(36f, 1f), tipo);
        if (teto) Bloco(sala, "Teto", new Vector2(0f, 9.5f), new Vector2(36f, 1f), tipo);
        Bloco(sala, "Parede Esquerda", new Vector2(-17.5f, 0f), new Vector2(1f, 20f), tipo);
        Bloco(sala, "Parede Direita", new Vector2(17.5f, 0f), new Vector2(1f, 20f), tipo);
        return sala;
    }

    /// <summary>Bloco que vai e volta (deslocamento a partir do centro) e/ou gira.</summary>
    public static GameObject BlocoMovel(Transform pai, string nome, Vector2 centro, Vector2 tamanho, TipoSuperficie tipo,
                                        Vector2 deslocamento, float periodo, float defasagem = 0f, float grausPorSegundo = 0f)
    {
        var go = Bloco(pai, nome, centro, tamanho, tipo);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var mov = go.AddComponent<Movimento>();
        mov.deslocamento = deslocamento;
        mov.periodo = periodo;
        mov.defasagem = defasagem;
        mov.grausPorSegundo = grausPorSegundo;
        return go;
    }

    /// <summary>Barra de espinho girando em torno do próprio centro.</summary>
    public static GameObject Girador(Transform pai, string nome, Vector2 centro, float comprimento, float grausPorSegundo, float anguloInicial = 0f)
    {
        var go = BlocoMovel(pai, nome, centro, new Vector2(comprimento, 0.5f), TipoSuperficie.Espinho, Vector2.zero, 0f, 0f, grausPorSegundo);
        go.transform.rotation = Quaternion.Euler(0f, 0f, anguloInicial);
        return go;
    }

    /// <summary>Plataforma laranja que cai pouco depois de a gosma grudar.</summary>
    public static GameObject Desmorona(Transform pai, string nome, Vector2 centro, Vector2 tamanho, float tempoAteCair = 2f)
    {
        var go = Bloco(pai, nome, centro, tamanho, TipoSuperficie.Desmorona);
        go.AddComponent<PlataformaQueDesmorona>().tempoAteCair = tempoAteCair;
        return go;
    }

    /// <summary>Área de vento. Rotação 0 = sopra para cima; 90 = para a esquerda; -90 = para a direita.</summary>
    public static GameObject Vento(Transform pai, string nome, Vector2 centro, Vector2 tamanho, float forca, float rotacao = 0f)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = centro;
        go.transform.rotation = Quaternion.Euler(0f, 0f, rotacao);
        go.transform.localScale = new Vector3(tamanho.x, tamanho.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = quadrado;
        sr.color = new Color(0.55f, 0.85f, 1f, 0.06f);
        sr.sortingOrder = -1;
        if (materialSprite != null) sr.sharedMaterial = materialSprite;

        go.AddComponent<BoxCollider2D>().isTrigger = true;
        var vento = go.AddComponent<ZonaDeVento>();
        vento.forca = forca;
        vento.material = materialSprite;
        return go;
    }

    public static GameObject Bloco(Transform pai, string nome, Vector2 centro, Vector2 tamanho, TipoSuperficie tipo, float rotacao = 0f)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = centro;
        go.transform.rotation = Quaternion.Euler(0f, 0f, rotacao);
        go.transform.localScale = new Vector3(tamanho.x, tamanho.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = quadrado;
        sr.color = Superficie.CorDo(tipo);
        if (materialSprite != null) sr.sharedMaterial = materialSprite;

        var col = go.AddComponent<BoxCollider2D>(); // 1x1, multiplicado pela escala
        if (tipo == TipoSuperficie.Gelo) col.sharedMaterial = materialGelo;

        go.AddComponent<Superficie>().tipo = tipo;
        return go;
    }

    public static Gosma CriarGosma(Vector2 posicao)
    {
        var gosmaGo = new GameObject("Gosma");
        gosmaGo.transform.position = posicao;
        var rb = gosmaGo.AddComponent<Rigidbody2D>();
        rb.gravityScale = 2f; // a Gosma aplica escalaGravidade ao iniciar
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        gosmaGo.AddComponent<CircleCollider2D>().radius = 0.5f;
        var gosma = gosmaGo.AddComponent<Gosma>();
        gosma.alturaMinima = -12f; // a tela termina em y = -10: caiu pelo buraco, morreu

        var visualGo = new GameObject("Visual");
        visualGo.transform.SetParent(gosmaGo.transform, false);
        var sr = visualGo.AddComponent<SpriteRenderer>();
        sr.sprite = circulo;
        sr.color = new Color(1f, 0.48f, 0.78f); // rosa: não conflita com as cores das superfícies
        sr.sortingOrder = 10;
        if (materialSprite != null) sr.sharedMaterial = materialSprite;

        var trajetoria = new GameObject("Trajetoria").AddComponent<TrajetoriaPontos>();
        trajetoria.material = materialSprite;

        var lancador = gosmaGo.AddComponent<LancadorGosma>();
        lancador.trajetoria = trajetoria;

        var visual = visualGo.AddComponent<VisualGosma>();
        visual.gosma = gosma;
        visual.lancador = lancador;

        var olhos = gosmaGo.AddComponent<OlhosGosma>();
        olhos.gosma = gosma;
        olhos.lancador = lancador;
        olhos.material = materialSprite;

        var respingos = gosmaGo.AddComponent<Respingos>();
        respingos.gosma = gosma;
        respingos.material = materialSprite;
        return gosma;
    }

    public static void CriarChegada(Vector2 posicao)
    {
        var go = new GameObject("Chegada");
        go.transform.position = posicao;
        go.transform.localScale = Vector3.one * 1.4f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = circulo;
        sr.color = Color.white;
        sr.sortingOrder = 5;
        if (materialSprite != null) sr.sharedMaterial = materialSprite;
        go.AddComponent<CircleCollider2D>().isTrigger = true;
        go.AddComponent<Chegada>();
    }

    public static void CriarCoracao(Vector2 posicao)
    {
        var go = new GameObject("Coracao");
        go.transform.position = posicao;
        go.transform.localScale = Vector3.one * 1.2f;
        go.AddComponent<CircleCollider2D>().isTrigger = true;
        go.AddComponent<Coracao>().material = materialSprite;
    }

    public static GerenciadorFase CriarGerenciador(Gosma gosma, string nome, float tempoPar, int movimentosPar, string proximaCena, string cenaInicial, string dica = "")
    {
        var g = new GameObject("GerenciadorFase").AddComponent<GerenciadorFase>();
        g.gosma = gosma;
        g.nomeDaFase = nome;
        g.tempoPar = tempoPar;
        g.movimentosPar = movimentosPar;
        g.proximaCena = proximaCena;
        g.cenaInicial = cenaInicial;
        g.dica = dica;
        return g;
    }

    public static void Salvar(string caminho)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminho));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), caminho);
    }

    /// <summary>Coloca as cenas dadas no início da lista de build, nesta ordem, mantendo as demais depois.</summary>
    public static void DefinirInicioDoBuild(params string[] caminhos)
    {
        var resto = EditorBuildSettings.scenes.Where(c => !caminhos.Contains(c.path));
        EditorBuildSettings.scenes = caminhos
            .Select(c => new EditorBuildSettingsScene(c, true))
            .Concat(resto)
            .ToArray();
    }

    // ---------- Assets gerados ----------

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
}
