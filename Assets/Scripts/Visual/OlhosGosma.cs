using UnityEngine;

/// <summary>
/// Olhos da gosma: olham para onde ela vai (mira ou voo), ficam do lado de fora
/// da superfície em que ela está grudada, piscam de vez em quando e ficam em "X" ao morrer.
/// Montados por código ao dar Play, como filho da gosma (fora do sprite que estica).
/// </summary>
public class OlhosGosma : MonoBehaviour
{
    public Gosma gosma;
    public LancadorGosma lancador;
    [Tooltip("Material dos sprites. Vazio = material padrão.")]
    public Material material;

    private Transform grupo, olhoE, olhoD, pupilaE, pupilaD;
    private Vector2 olhar = Vector2.right;
    private float proximaPiscada, piscando;
    private Vector2 cimaSuave = Vector2.up;

    private void Start()
    {
        if (gosma == null) gosma = GetComponentInParent<Gosma>();
        if (lancador == null) lancador = GetComponentInParent<LancadorGosma>();

        grupo = new GameObject("Olhos").transform;
        grupo.SetParent(transform, false);
        olhoE = CriarOlho(new Vector2(-0.17f, 0.1f), out pupilaE);
        olhoD = CriarOlho(new Vector2(0.17f, 0.1f), out pupilaD);
        proximaPiscada = Time.time + Random.Range(2f, 4f);
    }

    private Transform CriarOlho(Vector2 posicao, out Transform pupila)
    {
        var olho = new GameObject("Olho").AddComponent<SpriteRenderer>();
        olho.transform.SetParent(grupo, false);
        olho.transform.localPosition = posicao;
        olho.transform.localScale = new Vector3(0.26f, 0.3f, 1f);
        olho.sprite = GeradorDeSprites.Circulo();
        olho.color = Color.white;
        olho.sortingOrder = 12;
        if (material != null) olho.sharedMaterial = material;

        var p = new GameObject("Pupila").AddComponent<SpriteRenderer>();
        p.transform.SetParent(olho.transform, false);
        p.transform.localScale = Vector3.one * 0.55f;
        p.sprite = GeradorDeSprites.Circulo();
        p.color = new Color(0.12f, 0.07f, 0.15f);
        p.sortingOrder = 13;
        if (material != null) p.sharedMaterial = material;
        pupila = p.transform;
        return olho.transform;
    }

    private void LateUpdate()
    {
        if (gosma == null || grupo == null) return;
        grupo.gameObject.SetActive(!gosma.Morta);
        if (gosma.Morta) return;

        // Para onde olhar
        Vector2 alvo = olhar;
        if (lancador != null && lancador.Mirando && lancador.ArrastoAtual.sqrMagnitude > 0.01f)
            alvo = -lancador.ArrastoAtual.normalized;                 // para onde vai ser lançada
        else if (!gosma.Grudada && gosma.Rb.linearVelocity.sqrMagnitude > 0.5f)
            alvo = gosma.Rb.linearVelocity.normalized;
        olhar = Vector2.Lerp(olhar, alvo, 1f - Mathf.Exp(-12f * Time.deltaTime)).normalized;

        // "Cima" dos olhos: para fora da superfície quando grudada.
        Vector2 cima = gosma.Grudada ? gosma.NormalDaSuperficie : Vector2.up;
        cimaSuave = Vector2.Lerp(cimaSuave, cima, 1f - Mathf.Exp(-10f * Time.deltaTime)).normalized;
        float angulo = Mathf.Atan2(cimaSuave.y, cimaSuave.x) * Mathf.Rad2Deg - 90f;
        grupo.localRotation = Quaternion.Euler(0f, 0f, angulo);

        // Pupilas no espaço local do grupo
        Vector2 local = Quaternion.Euler(0f, 0f, -angulo) * olhar;
        pupilaE.localPosition = local * 0.22f;
        pupilaD.localPosition = local * 0.22f;

        // Piscar
        if (Time.time > proximaPiscada)
        {
            piscando = 0.12f;
            proximaPiscada = Time.time + Random.Range(2.5f, 5f);
        }
        piscando -= Time.deltaTime;
        float abertura = piscando > 0f ? 0.15f : 1f;
        olhoE.localScale = new Vector3(0.26f, 0.3f * abertura, 1f);
        olhoD.localScale = new Vector3(0.26f, 0.3f * abertura, 1f);
    }
}
