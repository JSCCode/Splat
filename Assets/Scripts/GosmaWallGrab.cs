
using UnityEngine;

public class GosmaWallGrab : MonoBehaviour
{
    [Header("Corpos da Gosma")]
    public Rigidbody2D[] bodies;

    [Header("Detecção de Paredes")]
    public LayerMask wallLayer;
    public float detectionRadius = 0.15f;

    [Header("Aderência")]
    public float adhesionForce = 30f;
    [Range(0f, 1f)]
    public float velocityDamping = 0.85f;

    [Header("Controles")]
    public KeyCode releaseKey = KeyCode.Space;

    public bool IsGrabbing { get; private set; }

    // Informe true enquanto o jogador estiver puxando a gosma.
    public bool IsAiming { get; set; }

    private float[] originalGravity;
    private Vector2 wallNormal;

    private void Awake()
    {
        if (bodies == null || bodies.Length == 0)
            bodies = GetComponentsInChildren<Rigidbody2D>();

        originalGravity = new float[bodies.Length];

        for (int i = 0; i < bodies.Length; i++)
        {
            originalGravity[i] = bodies[i].gravityScale;
        }
    }

    private void FixedUpdate()
    {
        // Não agarra enquanto o jogador estiver mirando.
        if (IsAiming || Input.GetKey(releaseKey))
        {
            ReleaseGrab();
            return;
        }

        if (!IsGrabbing)
        {
            if (DetectWall(out wallNormal))
                StartGrab();
        }
        else
        {
            // Se perder o contato, libera a gosma.
            if (!DetectWall(out wallNormal))
            {
                ReleaseGrab();
                return;
            }

            ApplyGrab();
        }
    }

    private bool DetectWall(out Vector2 normal)
    {
        Vector2 accumulatedNormal = Vector2.zero;
        int contacts = 0;

        foreach (Rigidbody2D body in bodies)
        {
            if (body == null)
                continue;

            Collider2D hit = Physics2D.OverlapCircle(
                body.position,
                detectionRadius,
                wallLayer
            );

            if (hit == null)
                continue;

            Vector2 closestPoint = hit.ClosestPoint(body.position);

            Vector2 direction =
                body.position - closestPoint;

            if (direction.sqrMagnitude > 0.0001f)
            {
                accumulatedNormal += direction.normalized;
                contacts++;
            }
        }

        normal = contacts > 0
            ? accumulatedNormal.normalized
            : Vector2.zero;

        return contacts > 0;
    }

    private void StartGrab()
    {
        IsGrabbing = true;

        for (int i = 0; i < bodies.Length; i++)
        {
            if (bodies[i] == null)
                continue;

            // Desativa a gravidade temporariamente.
            bodies[i].gravityScale = 0f;
        }
    }

    private void ApplyGrab()
    {
        foreach (Rigidbody2D body in bodies)
        {
            if (body == null)
                continue;

            // Mantém a gosma próxima da parede.
            body.AddForce(
                -wallNormal * adhesionForce,
                ForceMode2D.Force
            );

            // Reduz o movimento enquanto estiver agarrada.
            body.linearVelocity *= velocityDamping;

            body.angularVelocity *= velocityDamping;
        }
    }

    public void ReleaseGrab()
    {
        if (!IsGrabbing)
            return;

        IsGrabbing = false;

        for (int i = 0; i < bodies.Length; i++)
        {
            if (bodies[i] == null)
                continue;

            bodies[i].gravityScale = originalGravity[i];
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (bodies == null)
            return;

        Gizmos.color = Color.green;

        foreach (Rigidbody2D body in bodies)
        {
            if (body != null)
                Gizmos.DrawWireSphere(
                    body.position,
                    detectionRadius
                );
        }
    }
}
