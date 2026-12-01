using UnityEngine;

/// <summary>
/// Linha de mira: pontinhos que mostram o caminho previsto do lançamento.
/// Os pontos param na primeira superfície que a trajetória atingir.
/// </summary>
public class TrajetoriaPontos : MonoBehaviour
{
    public int quantidade = 18;
    [Tooltip("Intervalo de tempo simulado entre um ponto e o próximo (segundos).")]
    public float intervalo = 0.05f;
    public float tamanho = 0.22f;
    public Color cor = new Color(1f, 1f, 1f, 0.9f);
    [Tooltip("Camadas em que a trajetória para ao bater.")]
    public LayerMask colisao = ~0;
    [Tooltip("Material dos pontos. Vazio = material padrão de sprite.")]
    public Material material;

    private Transform[] pontos;
    private readonly RaycastHit2D[] acertos = new RaycastHit2D[8];

    private void Awake()
    {
        Sprite circulo = CriarSpriteCirculo();
        pontos = new Transform[quantidade];

        for (int i = 0; i < quantidade; i++)
        {
            var go = new GameObject("Ponto " + i);
            go.transform.SetParent(transform, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circulo;
            if (material != null) sr.sharedMaterial = material;
            float t = i / (float)quantidade;
            sr.color = new Color(cor.r, cor.g, cor.b, cor.a * (1f - 0.7f * t)); // some aos poucos
            sr.sortingOrder = 20;

            go.transform.localScale = Vector3.one * tamanho * (1f - 0.5f * t);
            go.SetActive(false);
            pontos[i] = go.transform;
        }
    }

    public void Mostrar(Vector2 origem, Vector2 velocidade, float escalaGravidade, Collider2D ignorar)
    {
        Vector2 gravidade = Physics2D.gravity * escalaGravidade;
        var filtro = new ContactFilter2D { useTriggers = false };
        filtro.SetLayerMask(colisao);

        Vector2 anterior = origem;
        bool bateu = false;

        for (int i = 0; i < pontos.Length; i++)
        {
            if (bateu)
            {
                pontos[i].gameObject.SetActive(false);
                continue;
            }

            float t = (i + 1) * intervalo;
            Vector2 p = origem + velocidade * t + 0.5f * gravidade * t * t;

            int n = Physics2D.Linecast(anterior, p, filtro, acertos);
            for (int k = 0; k < n; k++)
            {
                if (acertos[k].collider == ignorar) continue;
                p = acertos[k].point;
                bateu = true;
                break;
            }

            pontos[i].position = new Vector3(p.x, p.y, 0f);
            pontos[i].gameObject.SetActive(true);
            anterior = p;
        }
    }

    public void Esconder()
    {
        if (pontos == null) return;
        foreach (var p in pontos) p.gameObject.SetActive(false);
    }

    private static Sprite CriarSpriteCirculo()
    {
        const int tam = 32;
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float raio = tam / 2f - 1f;
        var centro = new Vector2(tam / 2f - 0.5f, tam / 2f - 0.5f);

        for (int y = 0; y < tam; y++)
        for (int x = 0; x < tam; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), centro);
            float a = Mathf.Clamp01(raio - d + 0.5f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), tam);
    }
}
