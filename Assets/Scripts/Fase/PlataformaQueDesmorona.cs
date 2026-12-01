using System.Collections;
using UnityEngine;

/// <summary>
/// Plataforma laranja: a gosma gruda, mas pouco depois a plataforma pisca e some,
/// soltando a gosma. Volta depois de alguns segundos.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PlataformaQueDesmorona : MonoBehaviour
{
    [Tooltip("Segundos entre a gosma grudar e a plataforma cair.")]
    public float tempoAteCair = 2f;
    [Tooltip("Segundos até a plataforma voltar.")]
    public float tempoParaVoltar = 3f;

    private Collider2D col;
    private SpriteRenderer sr;
    private Gosma gosma;
    private Color corBase = Color.white;
    private SpriteRenderer[] desenhos; // o bloco e o padrão por cima dele
    private float contador = -1f;
    private bool caida;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        gosma = FindFirstObjectByType<Gosma>();
        if (sr != null) corBase = sr.color; // depois que a Superficie aplicou a cor
        desenhos = GetComponentsInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        if (caida || gosma == null) return;

        if (contador < 0f && gosma.Grudada && gosma.SuperficieAtual == col)
            contador = 0f;
        if (contador < 0f) return;

        contador += Time.deltaTime;

        // Pisca cada vez mais rápido avisando que vai cair.
        if (sr != null)
        {
            float progresso = contador / tempoAteCair;
            float a = 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(contador * Mathf.Lerp(6f, 30f, progresso)));
            sr.color = new Color(corBase.r, corBase.g, corBase.b, a);
            // Treme cada vez mais (só o desenho; o collider fica parado).
            foreach (var d in desenhos)
                if (d != sr) d.transform.localPosition = (Vector3)Random.insideUnitCircle * 0.05f * progresso;
        }

        if (contador >= tempoAteCair) StartCoroutine(Cair());
    }

    private IEnumerator Cair()
    {
        caida = true;
        contador = -1f;
        if (gosma != null && gosma.Grudada && gosma.SuperficieAtual == col) gosma.Soltar();

        col.enabled = false;
        foreach (var d in desenhos) d.enabled = false;

        yield return new WaitForSeconds(tempoParaVoltar);

        col.enabled = true;
        foreach (var d in desenhos)
        {
            d.enabled = true;
            if (d != sr) d.transform.localPosition = Vector3.zero;
        }
        if (sr != null) sr.color = corBase;
        caida = false;
    }
}
