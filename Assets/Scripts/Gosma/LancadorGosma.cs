using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Controle de puxar e soltar. Funciona com mouse e com toque
/// (o toque chega como clique do mouse no WebGL e no Android).
/// O jogador pode começar a puxar em qualquer ponto da tela.
/// </summary>
[RequireComponent(typeof(Gosma))]
public class LancadorGosma : MonoBehaviour
{
    public TrajetoriaPontos trajetoria;

    public bool Mirando { get; private set; }
    /// <summary>Arrasto atual em unidades do mundo (do dedo até o ponto inicial).</summary>
    public Vector2 ArrastoAtual { get; private set; }

    private Gosma gosma;
    private Camera cam;
    private Vector2 inicioNaTela;

    private void Awake()
    {
        gosma = GetComponent<Gosma>();
    }

    private void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // Jogo pausado: nada de mira.
        if (Time.timeScale == 0f)
        {
            Cancelar();
            return;
        }

        if (Input.GetMouseButtonDown(0) && gosma.Grudada && !PonteiroSobreUI())
        {
            Mirando = true;
            inicioNaTela = Input.mousePosition;
        }

        if (!Mirando) return;

        // Morreu ou deixou de estar grudada durante a mira.
        if (!gosma.Grudada)
        {
            Cancelar();
            return;
        }

        // Arrasto medido na tela e convertido para unidades do mundo:
        // assim não depende da posição da câmera.
        float unidadesPorPixel = 2f * cam.orthographicSize / Screen.height;
        ArrastoAtual = (inicioNaTela - (Vector2)Input.mousePosition) * unidadesPorPixel;
        Vector2 velocidade = gosma.CalcularVelocidade(ArrastoAtual);

        if (Input.GetMouseButtonUp(0))
        {
            gosma.Lancar(velocidade); // ignora sozinho se a velocidade for zero
            Cancelar();
            return;
        }

        if (trajetoria != null)
        {
            if (velocidade == Vector2.zero) trajetoria.Esconder();
            else trajetoria.Mostrar(gosma.Rb.position, velocidade, gosma.Rb.gravityScale, gosma.GetComponent<Collider2D>());
        }
    }

    private void Cancelar()
    {
        Mirando = false;
        ArrastoAtual = Vector2.zero;
        if (trajetoria != null) trajetoria.Esconder();
    }

    private static bool PonteiroSobreUI()
    {
        var eventos = EventSystem.current;
        if (eventos == null) return false;
        if (Input.touchCount > 0) return eventos.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
        return eventos.IsPointerOverGameObject();
    }
}
