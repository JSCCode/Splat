using UnityEngine;

/// <summary>
/// Move um bloco de ida e volta e/ou o faz girar.
/// Serve para plataformas móveis (tipo Movel) e para espinhos que se mexem.
/// A posição é uma função do tempo, então a gosma grudada consegue acompanhar sem atraso.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Movimento : MonoBehaviour
{
    [Header("Ida e volta")]
    [Tooltip("Quanto o bloco anda a partir da posição inicial (0 = não anda).")]
    public Vector2 deslocamento = new Vector2(5f, 0f);
    [Tooltip("Segundos para ir e voltar.")]
    public float periodo = 4f;
    [Tooltip("Começa em outro ponto do ciclo (0 a 1). Útil para dessincronizar blocos iguais.")]
    [Range(0f, 1f)] public float defasagem;

    [Header("Giro")]
    [Tooltip("Graus por segundo (0 = não gira; negativo = sentido horário).")]
    public float grausPorSegundo;

    public Rigidbody2D Rb { get; private set; }

    private Vector2 origem;
    private float rotacaoInicial;

    private void Reset()
    {
        GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
    }

    private void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        Rb.bodyType = RigidbodyType2D.Kinematic;
        Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        origem = Rb.position;
        rotacaoInicial = Rb.rotation;
    }

    private void FixedUpdate()
    {
        Pose(Time.fixedTime, out Vector2 posicao, out float rotacao);
        Rb.MovePosition(posicao);
        Rb.MoveRotation(rotacao);
    }

    /// <summary>Posição e rotação do bloco no instante t.</summary>
    public void Pose(float t, out Vector2 posicao, out float rotacao)
    {
        float u = 0f;
        if (periodo > 0f)
            u = (1f - Mathf.Cos((t / periodo + defasagem) * 2f * Mathf.PI)) * 0.5f; // vai e volta suave
        posicao = origem + deslocamento * u;
        rotacao = rotacaoInicial + grausPorSegundo * t;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 inicio = Application.isPlaying ? (Vector3)origem : transform.position;
        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(inicio, inicio + (Vector3)deslocamento);
        Gizmos.DrawWireSphere(inicio + (Vector3)deslocamento, 0.3f);
    }
}
