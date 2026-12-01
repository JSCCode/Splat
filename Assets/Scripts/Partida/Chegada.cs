using UnityEngine;

/// <summary>
/// Fim da fase: um portal dourado girando. Quando a gosma encosta, a fase é concluída.
/// Precisa de um Collider2D marcado como Trigger.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Chegada : MonoBehaviour
{
    [Tooltip("Pulsar a escala para chamar atenção.")]
    public bool pulsar = true;
    public float intensidade = 0.1f;
    public float velocidade = 3f;
    public Color cor = new Color(1f, 0.9f, 0.45f);

    private Vector3 escalaBase;
    private Transform brilho;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        escalaBase = transform.localScale;
        GetComponent<Collider2D>().isTrigger = true;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sprite = GeradorDeSprites.Portal();
            sr.color = cor;

            var b = new GameObject("Brilho").AddComponent<SpriteRenderer>();
            b.transform.SetParent(transform, false);
            b.transform.localScale = Vector3.one * 2.6f;
            b.sprite = GeradorDeSprites.Brilho();
            b.color = new Color(cor.r, cor.g, cor.b, 0.35f);
            b.sortingOrder = sr.sortingOrder - 1;
            b.sharedMaterial = sr.sharedMaterial;
            brilho = b.transform;
        }
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, -60f * Time.deltaTime);
        if (!pulsar) return;
        float s = 1f + Mathf.Sin(Time.time * velocidade) * intensidade;
        transform.localScale = escalaBase * s;
        if (brilho != null) brilho.localScale = Vector3.one * (2.6f + Mathf.Sin(Time.time * velocidade * 0.7f) * 0.3f);
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (outro.GetComponentInParent<Gosma>() == null) return;
        if (GerenciadorFase.Atual != null) GerenciadorFase.Atual.ConcluirFase();
    }
}
