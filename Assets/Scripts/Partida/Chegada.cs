using UnityEngine;

/// <summary>
/// Fim da fase: quando a gosma encosta, a fase é concluída.
/// Precisa de um Collider2D marcado como Trigger.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Chegada : MonoBehaviour
{
    [Tooltip("Pulsar a escala para chamar atenção.")]
    public bool pulsar = true;
    public float intensidade = 0.12f;
    public float velocidade = 3f;

    private Vector3 escalaBase;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        escalaBase = transform.localScale;
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Update()
    {
        if (!pulsar) return;
        float s = 1f + Mathf.Sin(Time.time * velocidade) * intensidade;
        transform.localScale = escalaBase * s;
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (outro.GetComponentInParent<Gosma>() == null) return;
        if (GerenciadorFase.Atual != null) GerenciadorFase.Atual.ConcluirFase();
    }
}
