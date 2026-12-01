using UnityEngine;

// Novos valores sempre no FIM: a Unity salva o número de cada opção nas cenas.
public enum TipoSuperficie
{
    Normal,    // gruda
    Espinho,   // mata
    Gelo,      // não gruda, escorrega
    Elastica,  // não gruda, quica
    Liso,      // não gruda, só bloqueia (paredes de metal)
    Movel,     // gruda e leva a gosma junto (precisa do componente Movimento)
    Desmorona  // gruda, mas cai pouco depois (precisa do componente PlataformaQueDesmorona)
}

/// <summary>
/// Marca um collider como superfície do jogo. Só objetos com este componente
/// interagem com a gosma; qualquer outro collider é ignorado pela regra de grudar.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Superficie : MonoBehaviour
{
    public TipoSuperficie tipo = TipoSuperficie.Normal;

    [Tooltip("Só para Elástica: fração da velocidade devolvida. 0 = usa o padrão da gosma (0,9). " +
             "Acima de 1 é um trampolim que devolve mais do que recebeu.")]
    public float quique;

    [Tooltip("Pinta o SpriteRenderer com a cor fixa do tipo.")]
    public bool aplicarCorAutomatica = true;

    /// <summary>A gosma gruda neste tipo de superfície?</summary>
    public static bool Gruda(TipoSuperficie tipo) =>
        tipo == TipoSuperficie.Normal || tipo == TipoSuperficie.Movel || tipo == TipoSuperficie.Desmorona;

    public static Color CorDo(TipoSuperficie tipo)
    {
        switch (tipo)
        {
            case TipoSuperficie.Normal:    return new Color(0.30f, 0.78f, 0.36f); // verde
            case TipoSuperficie.Espinho:   return new Color(0.90f, 0.25f, 0.25f); // vermelho
            case TipoSuperficie.Gelo:      return new Color(0.35f, 0.65f, 0.95f); // azul
            case TipoSuperficie.Elastica:  return new Color(0.98f, 0.82f, 0.20f); // amarelo
            case TipoSuperficie.Liso:      return new Color(0.42f, 0.45f, 0.52f); // cinza
            case TipoSuperficie.Movel:     return new Color(0.62f, 0.42f, 0.92f); // roxo
            case TipoSuperficie.Desmorona: return new Color(1.00f, 0.58f, 0.20f); // laranja
            default:                       return Color.white;
        }
    }

    private void Awake()
    {
        AplicarCor();
        if (aplicarCorAutomatica && GetComponent<SpriteRenderer>() != null)
        {
            var visual = GetComponent<VisualSuperficie>();
            if (visual == null) visual = gameObject.AddComponent<VisualSuperficie>();
            visual.Aplicar(tipo, CorDo(tipo));
        }
    }
    private void OnValidate() => AplicarCor();

    private void AplicarCor()
    {
        if (!aplicarCorAutomatica) return;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = CorDo(tipo);
    }
}
