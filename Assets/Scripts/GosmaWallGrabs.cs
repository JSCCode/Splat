using System.Collections.Generic;
using UnityEngine;

public class GosmaWallGrab : MonoBehaviour
{
    [Header("Corpos da Gosma")]
    public Rigidbody2D[] bodies;

    [Header("Detecção")]
    public LayerMask wallLayer;
    public float detectionRadius = 0.2f;

    public bool IsGrabbing { get; private set; }
    public bool IsAiming { get; private set; }

    private float[] originalGravity;

    private readonly List<FixedJoint2D> anchors =
        new List<FixedJoint2D>();

    // Impede agarrar novamente antes de sair da parede.
    private bool waitingForSeparation;

    private void Awake()
    {
        if (bodies == null || bodies.Length == 0)
            bodies = GetComponentsInChildren<Rigidbody2D>();

        originalGravity = new float[bodies.Length];

        for (int i = 0; i < bodies.Length; i++)
        {
            if (bodies[i] != null)
                originalGravity[i] = bodies[i].gravityScale;
        }
    }

    private void FixedUpdate()
    {
        if (IsAiming)
            return;

        // Aguarda a gosma realmente sair da parede.
        if (waitingForSeparation)
        {
            if (!HasWallContact())
                waitingForSeparation = false;

            return;
        }

        if (!IsGrabbing)
            TryGrabWall();
    }

    private bool IsOwnBody(Rigidbody2D body)
    {
        foreach (Rigidbody2D ownBody in bodies)
        {
            if (ownBody == body)
                return true;
        }

        return false;
    }

    private bool HasWallContact()
    {
        foreach (Rigidbody2D body in bodies)
        {
            if (body == null)
                continue;

            Collider2D[] hits = Physics2D.OverlapCircleAll(
                body.position,
                detectionRadius,
                wallLayer
            );

            foreach (Collider2D hit in hits)
            {
                if (hit == null)
                    continue;

                if (IsOwnBody(hit.attachedRigidbody))
                    continue;

                return true;
            }
        }

        return false;
    }

    private struct ContactData
    {
        public Rigidbody2D body;
        public Collider2D wall;
        public Vector2 point;
    }

    private void TryGrabWall()
    {
        List<ContactData> contacts =
            new List<ContactData>();

        foreach (Rigidbody2D body in bodies)
        {
            if (body == null)
                continue;

            Collider2D[] hits = Physics2D.OverlapCircleAll(
                body.position,
                detectionRadius,
                wallLayer
            );

            foreach (Collider2D hit in hits)
            {
                if (hit == null)
                    continue;

                if (IsOwnBody(hit.attachedRigidbody))
                    continue;

                Vector2 point =
                    hit.ClosestPoint(body.position);

                contacts.Add(new ContactData
                {
                    body = body,
                    wall = hit,
                    point = point
                });

                break;
            }
        }

        if (contacts.Count > 0)
            StartGrab(contacts);
    }

    private void StartGrab(List<ContactData> contacts)
    {
        IsGrabbing = true;

        // Desativa gravidade nos 10 corpos.
        foreach (Rigidbody2D body in bodies)
        {
            if (body != null)
                body.gravityScale = 0f;
        }

        // Cria âncoras nos corpos em contato.
        foreach (ContactData contact in contacts)
        {
            FixedJoint2D joint =
                contact.body.gameObject.AddComponent<FixedJoint2D>();

            joint.autoConfigureConnectedAnchor = false;

            joint.anchor =
                contact.body.transform.InverseTransformPoint(
                    contact.point
                );

            Rigidbody2D wallBody =
                contact.wall.attachedRigidbody;

            joint.connectedBody = wallBody;

            if (wallBody != null)
            {
                joint.connectedAnchor =
                    wallBody.transform.InverseTransformPoint(
                        contact.point
                    );
            }
            else
            {
                joint.connectedAnchor = contact.point;
            }

            joint.enableCollision = false;
            joint.breakForce = Mathf.Infinity;
            joint.breakTorque = Mathf.Infinity;

            anchors.Add(joint);
        }
    }

    // Chamado quando o jogador começa a arrastar.
    public void BeginAiming()
    {
        

        IsAiming = true;
        waitingForSeparation = false;

        ReleaseGrab();
    }

    // Chamado quando o jogador dispara.
    public void EndAiming()
    {
        

        IsAiming = false;
        waitingForSeparation = true;
    }


    public void ReleaseGrab()
    {
        

        IsGrabbing = false;

        // Remove todas as âncoras dos corpos da gosma.
        foreach (Rigidbody2D body in bodies)
        {
            if (body == null)
                continue;

            FixedJoint2D[] joints =
                body.GetComponents<FixedJoint2D>();

            foreach (FixedJoint2D joint in joints)
            {
                joint.enabled = false;
                Destroy(joint);
            }

            // Restaura a gravidade original.
            int index = System.Array.IndexOf(bodies, body);

            if (index >= 0 && index < originalGravity.Length)
                body.gravityScale = originalGravity[index];

            // Reativa a simulação física.
            body.simulated = true;
            body.WakeUp();
        }

        anchors.Clear();
    }


    private void OnDrawGizmosSelected()
    {
        if (bodies == null)
            return;

        Gizmos.color = Color.green;

        foreach (Rigidbody2D body in bodies)
        {
            if (body != null)
            {
                Gizmos.DrawWireSphere(
                    body.position,
                    detectionRadius
                );
            }
        }
    }
}
