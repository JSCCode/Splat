using UnityEngine;

public enum TipoSuperficie
{
    Normal,   // gruda
    Espinho,  // mata
    Gelo,     // não gruda, escorrega
    Elastica  // não gruda, quica
}

/// <summary>
/// Marca um collider como superfície do jogo. Só objetos com este componente
/// interagem com a gosma; qualquer outro collider é ignorado pela regra de grudar.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Superficie : MonoBehaviour
{
    public TipoSuperficie tipo = TipoSuperficie.Normal;

    [Tooltip("Pinta o SpriteRenderer com a cor fixa do tipo.")]
    public bool aplicarCorAutomatica = true;

    public static Color CorDo(TipoSuperficie tipo)
    {
        switch (tipo)
        {
            case TipoSuperficie.Normal:   return new Color(0.30f, 0.78f, 0.36f); // verde
            case TipoSuperficie.Espinho:  return new Color(0.90f, 0.25f, 0.25f); // vermelho
            case TipoSuperficie.Gelo:     return new Color(0.35f, 0.65f, 0.95f); // azul
            case TipoSuperficie.Elastica: return new Color(0.98f, 0.82f, 0.20f); // amarelo
            default:                      return Color.white;
        }
    }

    private void Awake() => AplicarCor();
    private void OnValidate() => AplicarCor();

    private void AplicarCor()
    {
        if (!aplicarCorAutomatica) return;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = CorDo(tipo);
    }
}
