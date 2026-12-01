using System;
using UnityEngine;

/// <summary>
/// Estado da campanha inteira, que sobrevive à troca de cenas:
/// vidas (6 para a campanha toda, mais os corações) e pontuação acumulada.
/// </summary>
public static class Partida
{
    public const int VidasIniciais = 6;

    public static int Vidas { get; private set; } = VidasIniciais;
    public static int Pontuacao { get; private set; }
    public static bool Terminada { get; private set; }

    /// <summary>Disparado uma única vez por partida, na vitória ou no Game Over.
    /// Parâmetros: pontuação final, venceu. É aqui que o ranking online vai se ligar.</summary>
    public static event Action<int, bool> Terminou;

    public static void Iniciar()
    {
        Vidas = VidasIniciais;
        Pontuacao = 0;
        Terminada = false;
    }

    public static void PerderVida() => Vidas = Mathf.Max(0, Vidas - 1);

    public static void GanharVida() => Vidas++;

    public static void SomarPontos(int pontos) => Pontuacao += Mathf.Max(0, pontos);

    public static void Terminar(bool venceu)
    {
        if (Terminada) return;
        Terminada = true;
        Terminou?.Invoke(Pontuacao, venceu);
    }

    // Garante estado limpo ao apertar Play no editor, mesmo sem recarregar o domínio.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Iniciar();
        Terminou = null;
    }
}
