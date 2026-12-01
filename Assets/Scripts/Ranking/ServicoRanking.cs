using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

/// <summary>
/// Ranking global com Unity Gaming Services (Leaderboards).
/// Login anônimo (sem senha), nome de exibição, envio da pontuação e Top 10.
///
/// Configuração necessária no painel do Unity Cloud (cloud.unity.com):
///  - projeto ligado em Edit > Project Settings > Services;
///  - Leaderboards ativado, com um placar de ID igual a <see cref="IdDoPlacar"/>,
///    ordem decrescente e estratégia "manter a melhor pontuação".
/// </summary>
public static class ServicoRanking
{
    public const string IdDoPlacar = "ranking";

    private static Task login;
    private static bool nomeEnviado;

    /// <summary>Inicializa os serviços e faz login anônimo (uma vez por sessão).</summary>
    public static Task GarantirLogin()
    {
        if (login == null || login.IsFaulted || login.IsCanceled) login = FazerLogin();
        return login;
    }

    private static async Task FazerLogin()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    /// <summary>Manda o nome do jogador para o servidor (aparece no ranking).</summary>
    public static async Task EnviarNome()
    {
        await GarantirLogin();
        await AuthenticationService.Instance.UpdatePlayerNameAsync(Jogador.NomeParaServidor);
        nomeEnviado = true;
    }

    /// <summary>Envia a pontuação e devolve o Top 10 e a entrada do jogador.</summary>
    public static async Task<ResultadoRanking> EnviarPontuacao(int pontos)
    {
        await GarantirLogin();
        if (!nomeEnviado) await EnviarNome();

        LeaderboardEntry minha = await LeaderboardsService.Instance.AddPlayerScoreAsync(IdDoPlacar, pontos);
        List<LeaderboardEntry> top = await BuscarTop();
        return new ResultadoRanking { top = top, minha = minha };
    }

    /// <summary>Top 10 e a posição do jogador (null se ele ainda não tem pontuação).</summary>
    public static async Task<ResultadoRanking> BuscarRanking()
    {
        await GarantirLogin();
        List<LeaderboardEntry> top = await BuscarTop();
        LeaderboardEntry minha = null;
        try
        {
            minha = await LeaderboardsService.Instance.GetPlayerScoreAsync(IdDoPlacar);
        }
        catch (LeaderboardsException)
        {
            // Ainda não jogou: sem pontuação no placar.
        }
        return new ResultadoRanking { top = top, minha = minha };
    }

    private static async Task<List<LeaderboardEntry>> BuscarTop()
    {
        var pagina = await LeaderboardsService.Instance.GetScoresAsync(IdDoPlacar, new GetScoresOptions { Limit = 10 });
        return pagina.Results;
    }

    public static string IdDoJogador =>
        AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn
            ? AuthenticationService.Instance.PlayerId
            : null;

    /// <summary>O servidor acrescenta "#1234" ao nome; para exibir, tira esse final.</summary>
    public static string NomeParaExibir(string nomeDoServidor)
    {
        if (string.IsNullOrEmpty(nomeDoServidor)) return "Anônimo";
        int i = nomeDoServidor.LastIndexOf('#');
        return (i > 0 ? nomeDoServidor.Substring(0, i) : nomeDoServidor).Replace('_', ' ');
    }

    /// <summary>Linhas do Top 10 prontas para exibir, e a linha do jogador se ele estiver fora do Top 10.</summary>
    public static List<LinhaRanking> Linhas(ResultadoRanking r, out LinhaRanking? minhaForaDoTop)
    {
        var linhas = new List<LinhaRanking>();
        string meuId = IdDoJogador;
        bool estouNoTop = false;
        if (r?.top != null)
            foreach (var e in r.top)
            {
                bool eu = e.PlayerId == meuId;
                estouNoTop |= eu;
                linhas.Add(new LinhaRanking { posicao = e.Rank + 1, nome = NomeParaExibir(e.PlayerName), pontos = (int)e.Score, eu = eu });
            }
        minhaForaDoTop = null;
        if (r?.minha != null && !estouNoTop)
            minhaForaDoTop = new LinhaRanking { posicao = r.minha.Rank + 1, nome = NomeParaExibir(r.minha.PlayerName), pontos = (int)r.minha.Score, eu = true };
        return linhas;
    }

    /// <summary>Monta o texto do Top 10, destacando o jogador. Usa rich text.</summary>
    public static string FormatarTop(ResultadoRanking r, string corDestaque = "#FF7AC8")
    {
        var sb = new System.Text.StringBuilder();
        string meuId = IdDoJogador;
        bool estouNoTop = false;

        if (r.top == null || r.top.Count == 0)
            sb.AppendLine("Ninguém no ranking ainda. Seja o primeiro!");
        else
            foreach (var e in r.top)
            {
                bool eu = e.PlayerId == meuId;
                estouNoTop |= eu;
                string linha = $"{e.Rank + 1}. {NomeParaExibir(e.PlayerName)}  —  {(int)e.Score}";
                sb.AppendLine(eu ? $"<color={corDestaque}><b>{linha}</b></color>" : linha);
            }

        if (r.minha != null && !estouNoTop)
            sb.AppendLine($"\n<color={corDestaque}><b>Você: {r.minha.Rank + 1}º lugar  —  {(int)r.minha.Score}</b></color>");
        return sb.ToString();
    }

    /// <summary>Mensagem amigável para erros de rede ou de configuração.</summary>
    public static string ExplicarErro(System.Exception e)
    {
        Debug.LogWarning("[Ranking] " + e);
        if (e is RequestFailedException rf && rf.ErrorCode == CommonErrorCodes.TransportError)
            return "Sem conexão com a internet.";
        if (e is LeaderboardsException le &&
            (le.Reason == LeaderboardsExceptionReason.LeaderboardNotFound || le.Reason == LeaderboardsExceptionReason.NotFound))
            return $"O placar \"{IdDoPlacar}\" ainda não foi criado no Unity Cloud.";
        if (e is ServicesInitializationException || e.Message.Contains("project"))
            return "Ranking não configurado (projeto do Unity Cloud).";
        return "Não foi possível falar com o ranking.";
    }
}

public struct LinhaRanking
{
    public int posicao;
    public string nome;
    public int pontos;
    public bool eu;
}

public class ResultadoRanking
{
    public List<LeaderboardEntry> top;
    public LeaderboardEntry minha;
}

/// <summary>Nome do jogador, guardado no navegador/aparelho.</summary>
public static class Jogador
{
    private const string Chave = "splat.nome";

    public static bool TemNome => !string.IsNullOrEmpty(Nome);

    public static string Nome
    {
        get => PlayerPrefs.GetString(Chave, "");
        set
        {
            PlayerPrefs.SetString(Chave, Limpar(value));
            PlayerPrefs.Save();
        }
    }

    /// <summary>O servidor não aceita espaços no nome: troca por "_".</summary>
    public static string NomeParaServidor => Regex.Replace(TemNome ? Nome : "Gosma", @"\s+", "_");

    public static string Limpar(string nome)
    {
        nome = (nome ?? "").Trim();
        nome = Regex.Replace(nome, @"[^\p{L}\p{N} _-]", "");
        if (nome.Length > 16) nome = nome.Substring(0, 16);
        return nome;
    }
}
