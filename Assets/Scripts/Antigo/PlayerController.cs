using UnityEngine;
using TMPro;

public class PlayerController : MonoBehaviour
{
    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer spr;
    Vector2 mov;

    [Header("Configurações do Personagem")]
    public float velocidade = 3f;
    public float pulo = 5f;

    bool EstanoChao = true;
    float tempo = 0f;

    [Header("Menu e Tempo de Jogo")]
    public TMP_Text Texto_Tempo, Tempo_Pausa;
    public GameObject MenuPausa;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spr = GetComponent<SpriteRenderer>();  
    }

    void Mover()
    {
        mov.x = Input.GetAxisRaw("Horizontal");
        if (mov.x < 0)
            spr.flipX = true;
        else if (mov.x > 0)
            spr.flipX = false;

        float m = Mathf.Abs(mov.x);
        anim.SetFloat("AndarFloat", m);
    }

    void Pular()
    {
        if (transform.position.y > -1.16)
            EstanoChao = false;
        else
            EstanoChao = true;

        if (Input.GetButtonDown("Jump") && EstanoChao)
        {
            rb.linearVelocity = Vector2.up * pulo;
            anim.SetTrigger("Pulo");
        }
    }
    void AtualizarTempo()
    {
        int horas = Mathf.FloorToInt(tempo / 3600);
        int min = Mathf.FloorToInt((tempo % 3600) / 60);
        int seg = Mathf.FloorToInt(tempo % 60);

        if (min<=0)
            Tempo_Pausa.text = Texto_Tempo.text = string.Format("Tempo: {0:00}", seg);
        else if (min>=1)
            Tempo_Pausa.text = Texto_Tempo.text = string.Format("Tempo: {0:00}:{1:00}", min, seg);
        else if (horas>=1)
            Tempo_Pausa.text = Texto_Tempo.text = string.Format("{0:00}:{1:00}:{2:00}", horas, min, seg);
    }

    // Update is called once per frame
    void Update()
    {
        tempo += Time.deltaTime;
        AtualizarTempo();

        Mover();
        Pular();
        Pausar();

    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(mov.x * velocidade, rb.linearVelocity.y);
    }

    void Pausar()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            MenuPausa.SetActive(true);
            Time.timeScale = 0;
        }

    }

    public void Continuar()
    {
        Time.timeScale = 1;
        MenuPausa.SetActive(false);

    }

}
