using UnityEngine;

/// <summary>
/// Câmera responsiva: garante que a fase inteira caiba na tela em qualquer formato
/// (monitor largo, celular deitado, tablet). Também faz a tela tremer ao morrer.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraAjuste : MonoBehaviour
{
    [Tooltip("Metade da largura que precisa aparecer sempre (a sala vai de -17,5 a 17,5).")]
    public float meiaLarguraMinima = 18f;
    [Tooltip("Metade da altura que precisa aparecer sempre (a sala vai de -10 a 10, mais espaço para o HUD).")]
    public float meiaAlturaMinima = 11.6f;

    private static CameraAjuste atual;
    private Camera cam;
    private Vector3 posicaoBase;
    private float tremor;

    private void Awake()
    {
        atual = this;
        cam = GetComponent<Camera>();
        posicaoBase = transform.position;
        Ajustar();
    }

    private void LateUpdate()
    {
        Ajustar();
        tremor = Mathf.MoveTowards(tremor, 0f, Time.unscaledDeltaTime * 1.5f);
        Vector2 desvio = tremor > 0f ? Random.insideUnitCircle * tremor : Vector2.zero;
        transform.position = posicaoBase + (Vector3)desvio;
    }

    private void Ajustar()
    {
        if (cam.aspect <= 0f) return;
        cam.orthographicSize = Mathf.Max(meiaAlturaMinima, meiaLarguraMinima / cam.aspect);
    }

    /// <summary>Faz a tela tremer (intensidade em unidades do mundo).</summary>
    public static void Tremer(float intensidade)
    {
        if (atual != null) atual.tremor = Mathf.Max(atual.tremor, intensidade);
    }
}
