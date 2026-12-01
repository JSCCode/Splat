using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Transição entre cenas: a tela escurece, a cena troca e a tela clareia de novo.
/// Uso: Transicao.Carregar("Fase2");
/// </summary>
public class Transicao : MonoBehaviour
{
    private const float Duracao = 0.35f;

    private static Transicao instancia;
    private Image veu;
    private bool trocando;

    private static Transicao Instancia
    {
        get
        {
            if (instancia != null) return instancia;
            var canvas = EstiloUI.CriarCanvas("Transicao", 1000);
            DontDestroyOnLoad(canvas.gameObject);
            instancia = canvas.gameObject.AddComponent<Transicao>();
            var rt = EstiloUI.Grupo(canvas, "Veu");
            instancia.veu = rt.gameObject.AddComponent<Image>();
            instancia.veu.color = new Color(EstiloUI.Fundo.r, EstiloUI.Fundo.g, EstiloUI.Fundo.b, 0f);
            instancia.veu.raycastTarget = false;
            return instancia;
        }
    }

    public static void Carregar(string cena)
    {
        var t = Instancia;
        if (t.trocando) return;
        t.StartCoroutine(t.Trocar(cena));
    }

    private IEnumerator Trocar(string cena)
    {
        trocando = true;
        veu.raycastTarget = true; // bloqueia cliques durante a troca
        yield return Fade(0f, 1f);
        var op = SceneManager.LoadSceneAsync(cena);
        while (!op.isDone) yield return null;
        Time.timeScale = 1f;
        yield return Fade(1f, 0f);
        veu.raycastTarget = false;
        trocando = false;
    }

    private IEnumerator Fade(float de, float para)
    {
        for (float t = 0f; t < Duracao; t += Time.unscaledDeltaTime)
        {
            SetAlfa(Mathf.Lerp(de, para, Mathf.SmoothStep(0f, 1f, t / Duracao)));
            yield return null;
        }
        SetAlfa(para);
    }

    private void SetAlfa(float a)
    {
        var c = veu.color;
        c.a = a;
        veu.color = c;
    }
}
