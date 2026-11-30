
using UnityEngine;

[RequireComponent(typeof(Trajetoria))]
public class GooeyMovement : MonoBehaviour
{
    [Header("Disparo")]
    public float power = 10f;
    public Rigidbody2D rb;
    public Vector2 minPower;
    public Vector2 maxPower;

    [Header("Wall Grab")]
    public GosmaWallGrab wallGrab;

    private Trajetoria tl;
    private Camera cam;

    private Vector2 force;
    private Vector3 startPoint;
    private Vector3 endPoint;

    private void Start()
    {
        cam = Camera.main;
        tl = GetComponent<Trajetoria>();

        if (wallGrab == null)
            wallGrab = GetComponent<GosmaWallGrab>();

        Debug.Log("GooeyMovement iniciado.");

        if (wallGrab == null)
            Debug.LogError(
                "ERRO: GosmaWallGrab não encontrado! " +
                "Arraste o componente no Inspector."
            );

        if (rb == null)
            Debug.LogError(
                "ERRO: Rigidbody2D do disparo não configurado!"
            );

        if (cam == null)
            Debug.LogError("ERRO: Camera.main não encontrada!");
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            

            startPoint = cam.ScreenToWorldPoint(
                Input.mousePosition
            );

            startPoint.z = 15f;

            if (wallGrab != null)
            {
                
                wallGrab.BeginAiming();
            }
        }

        if (Input.GetMouseButton(0))
        {
            Vector3 currentPoint =
                cam.ScreenToWorldPoint(Input.mousePosition);

            currentPoint.z = 15f;

            tl.RenderLine(startPoint, currentPoint);
        }

        if (Input.GetMouseButtonUp(0))
        {
            

            endPoint = cam.ScreenToWorldPoint(
                Input.mousePosition
            );

            force = new Vector2(
                Mathf.Clamp(
                    startPoint.x - endPoint.x,
                    minPower.x,
                    maxPower.x
                ),
                Mathf.Clamp(
                    startPoint.y - endPoint.y,
                    minPower.y,
                    maxPower.y
                )
            );

            if (rb != null)
            {
                rb.AddForce(
                    force * power,
                    ForceMode2D.Impulse
                );
            }

            tl.EndLine();

            if (wallGrab != null)
            {
                
                wallGrab.EndAiming();
            }
        }
    }
}
