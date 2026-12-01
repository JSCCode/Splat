using UnityEngine;

/// <summary>
/// Visual de um bloco do jogo (adicionado sozinho pela Superficie ao dar Play):
/// bloco arredondado na cor do tipo + um padrão que identifica o comportamento
/// (dentes nos espinhos, brilho no gelo, rebites no metal, setas no roxo...).
///
/// Os blocos são montados com a escala do Transform = tamanho. Aqui a escala vira
/// tamanho do sprite e do collider, para os cantos arredondados não deformarem.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class VisualSuperficie : MonoBehaviour
{
    private const float Margem = 0.14f;

    public void Aplicar(TipoSuperficie tipo, Color cor)
    {
        var sr = GetComponent<SpriteRenderer>();
        Vector2 tamanho = ConverterEscalaEmTamanho();

        bool espinho = tipo == TipoSuperficie.Espinho;
        sr.sprite = GeradorDeSprites.Bloco();
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = tamanho;
        sr.color = espinho ? Escurecer(cor, 0.45f) : cor;

        // Padrão do tipo por cima do bloco
        var detalheGo = new GameObject("Detalhe");
        detalheGo.transform.SetParent(transform, false);
        var detalhe = detalheGo.AddComponent<SpriteRenderer>();
        detalhe.sprite = GeradorDeSprites.Padrao(tipo);
        detalhe.drawMode = SpriteDrawMode.Tiled;
        float margem = Mathf.Min(Margem, Mathf.Min(tamanho.x, tamanho.y) * 0.2f);
        detalhe.size = new Vector2(Mathf.Max(0.05f, tamanho.x - 2f * margem), Mathf.Max(0.05f, tamanho.y - 2f * margem));
        detalhe.sortingOrder = sr.sortingOrder + 1;
        detalhe.sharedMaterial = sr.sharedMaterial;

        switch (tipo)
        {
            case TipoSuperficie.Espinho:
                // Dentes claros sobre fundo escuro: lê como perigo de longe.
                detalhe.color = Clarear(cor, 0.15f);
                detalhe.size = new Vector2(tamanho.x, Mathf.Max(0.05f, tamanho.y - margem));
                detalheGo.transform.localPosition = new Vector3(0f, margem * 0.5f, 0f);
                break;
            case TipoSuperficie.Gelo:
                detalhe.color = new Color(1f, 1f, 1f, 0.35f);
                break;
            case TipoSuperficie.Liso:
                detalhe.color = new Color(0f, 0f, 0f, 0.25f);
                break;
            default:
                detalhe.color = new Color(1f, 1f, 1f, 0.22f);
                break;
        }
    }

    private Vector2 ConverterEscalaEmTamanho()
    {
        Vector3 escala = transform.localScale;
        var tamanho = new Vector2(Mathf.Abs(escala.x), Mathf.Abs(escala.y));
        if (Mathf.Approximately(tamanho.x, 1f) && Mathf.Approximately(tamanho.y, 1f)) return tamanho;

        var box = GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.size = Vector2.Scale(box.size, tamanho);
            box.offset = Vector2.Scale(box.offset, tamanho);
        }
        transform.localScale = new Vector3(1f, 1f, escala.z);
        return box != null ? box.size : tamanho;
    }

    public static Color Escurecer(Color c, float k) => new Color(c.r * (1f - k), c.g * (1f - k), c.b * (1f - k), c.a);
    public static Color Clarear(Color c, float k) => Color.Lerp(c, Color.white, k);
}
