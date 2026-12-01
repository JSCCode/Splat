using UnityEngine;

/// <summary>
/// Ventilador: área que empurra a gosma em voo na direção "para cima" do objeto
/// (gire o objeto para mudar a direção). Não afeta a gosma grudada.
/// Precisa de um BoxCollider2D (vira Trigger sozinho).
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class ZonaDeVento : MonoBehaviour
{
    [Tooltip("Aceleração do vento. A gravidade da gosma é uns 19,6 (9,8 × escala 2): acima disso ela sobe.")]
    public float forca = 50f;

    [Header("Visual")]
    public int quantidadeDeRiscos = 16;
    public float velocidadeDosRiscos = 6f;
    public Color corDosRiscos = new Color(0.75f, 0.95f, 1f, 0.45f);
    [Tooltip("Material dos riscos. Vazio = material padrão de sprite.")]
    public Material material;

    private Transform[] riscos;
    private float[] posicaoLateral, defasagem;

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
        CriarRiscos();
    }

    private void OnTriggerStay2D(Collider2D outro)
    {
        var gosma = outro.GetComponentInParent<Gosma>();
        if (gosma == null || gosma.Grudada || gosma.Morta) return;
        gosma.Rb.AddForce((Vector2)transform.up * forca * gosma.Rb.mass);
    }

    private void Update()
    {
        if (riscos == null) return;
        float meiaLargura = Mathf.Abs(transform.lossyScale.x) * 0.5f;
        float altura = Mathf.Abs(transform.lossyScale.y);

        for (int i = 0; i < riscos.Length; i++)
        {
            float subida = Mathf.Repeat(defasagem[i] + Time.time * velocidadeDosRiscos, altura);
            riscos[i].position = transform.position
                               + transform.right * (posicaoLateral[i] * meiaLargura * 0.9f)
                               + transform.up * (subida - altura * 0.5f);
            riscos[i].rotation = transform.rotation;
        }
    }

    private void CriarRiscos()
    {
        var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point };
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);

        // Fora da hierarquia do bloco para não herdar a escala dele.
        var pai = new GameObject(name + " (riscos)").transform;
        riscos = new Transform[quantidadeDeRiscos];
        posicaoLateral = new float[quantidadeDeRiscos];
        defasagem = new float[quantidadeDeRiscos];

        for (int i = 0; i < quantidadeDeRiscos; i++)
        {
            var go = new GameObject("Risco");
            go.transform.SetParent(pai, false);
            go.transform.localScale = new Vector3(0.08f, 0.7f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = corDosRiscos;
            sr.sortingOrder = 2;
            if (material != null) sr.sharedMaterial = material;

            riscos[i] = go.transform;
            posicaoLateral[i] = Random.Range(-1f, 1f);
            defasagem[i] = Random.Range(0f, 100f);
        }
    }
}
