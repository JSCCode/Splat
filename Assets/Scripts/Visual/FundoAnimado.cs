using UnityEngine;

/// <summary>
/// Fundo das fases e do menu: degradê escuro com bolhas de luz subindo devagar.
/// Acompanha a câmera e cobre a tela inteira em qualquer formato.
/// </summary>
public class FundoAnimado : MonoBehaviour
{
    public Color corDeBaixo = new Color(0.07f, 0.08f, 0.13f);
    public Color corDeCima = new Color(0.17f, 0.12f, 0.27f);
    public int quantidadeDeBolhas = 16;
    public Color corDasBolhas = new Color(1f, 0.55f, 0.85f, 0.07f);
    [Tooltip("Material dos sprites. Vazio = material padrão.")]
    public Material material;

    private Camera cam;
    private Transform degrade;
    private Transform[] bolhas;
    private Vector2[] posicoes;   // posição relativa à tela, de 0 a 1
    private float[] velocidades, tamanhos, fases;

    private void Start()
    {
        cam = Camera.main;
        if (cam != null) cam.backgroundColor = corDeBaixo;

        var go = new GameObject("Degrade");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GeradorDeSprites.Degrade(corDeBaixo, corDeCima);
        sr.sortingOrder = -100;
        if (material != null) sr.sharedMaterial = material;
        degrade = go.transform;

        bolhas = new Transform[quantidadeDeBolhas];
        posicoes = new Vector2[quantidadeDeBolhas];
        velocidades = new float[quantidadeDeBolhas];
        tamanhos = new float[quantidadeDeBolhas];
        fases = new float[quantidadeDeBolhas];
        for (int i = 0; i < quantidadeDeBolhas; i++)
        {
            var b = new GameObject("Bolha");
            b.transform.SetParent(transform, false);
            var bsr = b.AddComponent<SpriteRenderer>();
            bsr.sprite = GeradorDeSprites.Brilho();
            bsr.color = corDasBolhas * new Color(1f, 1f, 1f, Random.Range(0.5f, 1.5f));
            bsr.sortingOrder = -99;
            if (material != null) bsr.sharedMaterial = material;
            bolhas[i] = b.transform;
            posicoes[i] = new Vector2(Random.value, Random.value);
            velocidades[i] = Random.Range(0.01f, 0.03f);
            tamanhos[i] = Random.Range(3f, 9f);
            fases[i] = Random.Range(0f, 10f);
        }
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (cam == null) return;
        float altura = cam.orthographicSize * 2f;
        float largura = altura * cam.aspect;
        Vector3 centro = cam.transform.position;
        centro.z = 0f;

        // O sprite do degradê tem 1 x 64 unidades.
        degrade.position = centro;
        degrade.localScale = new Vector3(largura * 1.1f, altura * 1.1f / 64f, 1f);

        for (int i = 0; i < bolhas.Length; i++)
        {
            posicoes[i].y += velocidades[i] * Time.unscaledDeltaTime;
            if (posicoes[i].y > 1.15f) { posicoes[i].y = -0.15f; posicoes[i].x = Random.value; }
            float balanco = Mathf.Sin(Time.unscaledTime * 0.5f + fases[i]) * 0.02f;
            bolhas[i].position = centro + new Vector3((posicoes[i].x + balanco - 0.5f) * largura, (posicoes[i].y - 0.5f) * altura, 0f);
            bolhas[i].localScale = Vector3.one * tamanhos[i];
        }
    }
}
