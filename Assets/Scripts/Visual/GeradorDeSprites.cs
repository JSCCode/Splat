using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gera por código todos os sprites do jogo (blocos, padrões, ícones, gosma, interface).
/// Visual flat e geométrico, sem depender de arquivos de imagem.
/// Os sprites são brancos/cinza e recebem a cor pelo SpriteRenderer/Image.
/// Cada sprite é gerado uma vez e reaproveitado.
/// </summary>
public static class GeradorDeSprites
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // Limpa o cache ao apertar Play no editor (texturas antigas são destruídas).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar() => cache.Clear();

    private static Sprite Obter(string chave, Func<Sprite> criar)
    {
        if (cache.TryGetValue(chave, out var s) && s != null) return s;
        s = criar();
        s.name = chave;
        cache[chave] = s;
        return s;
    }

    private delegate Color Pixel(float x, float y); // x, y em pixels (centro do pixel)

    private static Texture2D Textura(int largura, int altura, Pixel pixel, FilterMode filtro = FilterMode.Bilinear)
    {
        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false)
        {
            filterMode = filtro,
            wrapMode = TextureWrapMode.Clamp
        };
        var cores = new Color[largura * altura];
        for (int y = 0; y < altura; y++)
        for (int x = 0; x < largura; x++)
            cores[y * largura + x] = pixel(x + 0.5f, y + 0.5f);
        tex.SetPixels(cores);
        tex.Apply();
        return tex;
    }

    /// <summary>Distância com sinal até um retângulo arredondado (negativa dentro).</summary>
    private static float DistRetArredondado(float x, float y, float largura, float altura, float raio)
    {
        float qx = Mathf.Abs(x - largura / 2f) - (largura / 2f - raio);
        float qy = Mathf.Abs(y - altura / 2f) - (altura / 2f - raio);
        float fora = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        return fora + Mathf.Min(Mathf.Max(qx, qy), 0f) - raio;
    }

    private static float Cobertura(float distancia) => Mathf.Clamp01(0.5f - distancia);

    private static bool DentroDoPoligono(Vector2 p, Vector2[] v)
    {
        bool dentro = false;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
            if ((v[i].y > p.y) != (v[j].y > p.y) && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x)
                dentro = !dentro;
        return dentro;
    }

    // ---------- Blocos ----------

    /// <summary>
    /// Bloco arredondado com borda mais escura, luz em cima e sombra embaixo.
    /// Para usar com SpriteDrawMode.Sliced (bordas de 0,25 unidade).
    /// </summary>
    public static Sprite Bloco() => Obter("bloco", () =>
    {
        const int t = 64; const float raio = 14f, borda = 4f;
        var tex = Textura(t, t, (x, y) =>
        {
            float d = DistRetArredondado(x, y, t, t, raio);
            float a = Cobertura(d);
            if (a <= 0f) return Color.clear;
            float luz = Mathf.Lerp(0.82f, 1f, y / t);                 // mais claro em cima
            if (-d < borda) luz *= 0.62f;                              // borda
            else if (y > t - borda - 5f && -d >= borda) luz = 1.08f;   // brilho na borda de cima
            return new Color(luz, luz, luz, a);
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
    });

    /// <summary>Padrão repetível (Tiled) que identifica cada tipo de superfície.</summary>
    public static Sprite Padrao(TipoSuperficie tipo) => Obter("padrao_" + tipo, () =>
    {
        const int t = 64;
        Pixel desenho;
        switch (tipo)
        {
            case TipoSuperficie.Espinho: // dentes triangulares apontando para cima
                desenho = (x, y) =>
                {
                    float u = (x % 32f) / 32f;                     // dois dentes por tile
                    float alturaDente = (1f - Mathf.Abs(u * 2f - 1f)) * t;
                    // distância aproximada até a borda do dente (bordas suaves)
                    float borda = (alturaDente - y) / Mathf.Sqrt(1f + 16f);
                    return new Color(1, 1, 1, Mathf.Clamp01(borda + 0.5f));
                };
                break;
            case TipoSuperficie.Gelo: // listras diagonais de brilho
                desenho = (x, y) => ((x + y) % 32f) < 6f ? Color.white : Color.clear;
                break;
            case TipoSuperficie.Elastica: // molas em zigue-zague
                desenho = (x, y) =>
                {
                    float zig = Mathf.Abs((x % 16f) - 8f) * 2f + 16f;
                    return Mathf.Abs(y - zig) < 3f || Mathf.Abs(y - zig + 32f) < 3f ? Color.white : Color.clear;
                };
                break;
            case TipoSuperficie.Liso: // rebites
                desenho = (x, y) =>
                {
                    float dx = (x % 32f) - 16f, dy = (y % 32f) - 16f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    return new Color(1, 1, 1, Mathf.Clamp01(5f - d));
                };
                break;
            case TipoSuperficie.Movel: // setas para os lados
                desenho = (x, y) =>
                {
                    float u = x % 32f, v = Mathf.Abs(y % 32f - 16f);
                    return Mathf.Abs(u - 10f - v) < 3.5f || Mathf.Abs(u - 22f + v) < 3.5f ? Color.white : Color.clear;
                };
                break;
            case TipoSuperficie.Desmorona: // rachaduras
                desenho = (x, y) =>
                {
                    float r1 = Mathf.Abs(y - (20f + 8f * Mathf.Sin(x * 0.35f) + 4f * Mathf.Sin(x * 1.1f)));
                    float r2 = Mathf.Abs(x - (44f + 6f * Mathf.Sin(y * 0.4f)));
                    return (r1 < 2f && x < 50f) || (r2 < 2f && y > 20f) ? Color.white : Color.clear;
                };
                break;
            default: // Normal: bolinhas de "musgo"
                desenho = (x, y) =>
                {
                    float dx = ((x + (Mathf.Floor(y / 32f) % 2f) * 16f) % 32f) - 16f, dy = (y % 32f) - 16f;
                    return new Color(1, 1, 1, Mathf.Clamp01(4f - Mathf.Sqrt(dx * dx + dy * dy)));
                };
                break;
        }
        var tex = Textura(t, t, desenho);
        tex.wrapMode = TextureWrapMode.Repeat;
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
    });

    // ---------- Formas ----------

    /// <summary>Círculo com sombreado (corpo da gosma, bolinhas). 1 unidade de diâmetro.</summary>
    public static Sprite Bola() => Obter("bola", () =>
    {
        const int t = 128; float r = t / 2f - 2f; var c = new Vector2(t / 2f, t / 2f);
        var tex = Textura(t, t, (x, y) =>
        {
            float d = Vector2.Distance(new Vector2(x, y), c);
            float a = Cobertura(d - r);
            if (a <= 0f) return Color.clear;
            float luz = Mathf.Lerp(0.78f, 1f, (y / t) * 0.7f + 0.3f);           // sombra embaixo
            if (d > r - 6f) luz *= 0.75f;                                         // contorno
            float brilho = Vector2.Distance(new Vector2(x, y), c + new Vector2(-r * 0.35f, r * 0.4f));
            if (brilho < r * 0.22f) luz = Mathf.Lerp(1.35f, luz, brilho / (r * 0.22f)); // reflexo
            return new Color(luz, luz, luz, a);
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Círculo liso (olhos, partículas, pontos da mira). 1 unidade de diâmetro.</summary>
    public static Sprite Circulo() => Obter("circulo", () =>
    {
        const int t = 64; float r = t / 2f - 1f; var c = new Vector2(t / 2f, t / 2f);
        var tex = Textura(t, t, (x, y) => new Color(1, 1, 1, Cobertura(Vector2.Distance(new Vector2(x, y), c) - r)));
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Brilho radial suave (fundo, chegada).</summary>
    public static Sprite Brilho() => Obter("brilho", () =>
    {
        const int t = 128; var c = new Vector2(t / 2f, t / 2f);
        var tex = Textura(t, t, (x, y) =>
        {
            float d = Vector2.Distance(new Vector2(x, y), c) / (t / 2f);
            return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Anel com oito "raios" (portal da chegada). 1 unidade de diâmetro.</summary>
    public static Sprite Portal() => Obter("portal", () =>
    {
        const int t = 128; var c = new Vector2(t / 2f, t / 2f); float r = t / 2f - 3f;
        var tex = Textura(t, t, (x, y) =>
        {
            var p = new Vector2(x, y) - c;
            float d = p.magnitude;
            float ang = Mathf.Atan2(p.y, p.x);
            float anel = Cobertura(Mathf.Abs(d - r * 0.78f) - 7f);
            float raios = Cobertura(Mathf.Abs(Mathf.Sin(ang * 4f)) * d - 4f) * Cobertura(d - r) * (d > r * 0.9f ? 1f : 0f);
            float centro = Cobertura(d - r * 0.45f) * 0.55f;
            return new Color(1, 1, 1, Mathf.Max(anel, Mathf.Max(raios, centro)));
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Coração. 1 unidade de largura.</summary>
    public static Sprite Coracao() => Obter("coracao", () =>
    {
        const int t = 64;
        var tex = Textura(t, t, (px, py) =>
        {
            float x = px / t * 2.6f - 1.3f;
            float y = py / t * 2.6f - 1.4f;
            float f = Mathf.Pow(x * x + y * y - 1f, 3f) - x * x * y * y * y;
            return new Color(1, 1, 1, Mathf.Clamp01(-f * 40f + 0.5f));
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Estrela de cinco pontas (pontuação).</summary>
    public static Sprite Estrela() => Obter("estrela", () =>
    {
        const int t = 64; var c = new Vector2(t / 2f, t / 2f - 1.5f);
        // Polígono de 10 vértices alternando raio externo e interno
        var v = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float raio = i % 2 == 0 ? t * 0.48f : t * 0.2f;
            v[i] = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * raio;
        }
        var tex = Textura(t, t, (x, y) =>
        {
            // 4 x 4 amostras por pixel para bordas suaves
            int dentro = 0;
            for (int sy = 0; sy < 4; sy++)
            for (int sx = 0; sx < 4; sx++)
                if (DentroDoPoligono(new Vector2(x - 0.5f + (sx + 0.5f) / 4f, y - 0.5f + (sy + 0.5f) / 4f), v)) dentro++;
            return new Color(1, 1, 1, dentro / 16f);
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Relógio (tempo).</summary>
    public static Sprite Relogio() => Obter("relogio", () =>
    {
        const int t = 64; var c = new Vector2(t / 2f, t / 2f); float r = t / 2f - 4f;
        var tex = Textura(t, t, (x, y) =>
        {
            var p = new Vector2(x, y) - c;
            float aro = Cobertura(Mathf.Abs(p.magnitude - r) - 3.5f);
            float ponteiroV = (Mathf.Abs(p.x) < 3f && p.y > -2f && p.y < r * 0.7f) ? 1f : 0f;
            float ponteiroH = (Mathf.Abs(p.y) < 3f && p.x > -2f && p.x < r * 0.5f) ? 1f : 0f;
            return new Color(1, 1, 1, Mathf.Max(aro, Mathf.Max(ponteiroV, ponteiroH)));
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Seta curva (lançamentos).</summary>
    public static Sprite Salto() => Obter("salto", () =>
    {
        const int t = 64;
        var tex = Textura(t, t, (x, y) =>
        {
            // Arco de parábola + cabeça de seta
            float u = x / t;
            float arco = t * (0.2f + 2.4f * u * (1f - u) * 0.55f);
            float linha = (x > 6f && x < 50f) ? Cobertura(Mathf.Abs(y - arco) - 3.5f) : 0f;
            var ponta = new Vector2(x - 54f, y - 22f);
            float cabeca = (ponta.x < 0f && Mathf.Abs(ponta.y) < -ponta.x * 0.9f && ponta.x > -14f) ? 1f : 0f;
            float bolinha = Cobertura(Vector2.Distance(new Vector2(x, y), new Vector2(8f, 14f)) - 6f);
            return new Color(1, 1, 1, Mathf.Max(linha, Mathf.Max(cabeca, bolinha)));
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    /// <summary>Ícone de pausa (duas barras arredondadas).</summary>
    public static Sprite Pausa() => Obter("pausa", () =>
    {
        const int t = 64;
        var tex = Textura(t, t, (x, y) =>
        {
            float a = Cobertura(DistRetArredondado(x - 14f, y - 12f, 13f, 40f, 4f));
            float b = Cobertura(DistRetArredondado(x - 37f, y - 12f, 13f, 40f, 4f));
            return new Color(1, 1, 1, Mathf.Max(a, b));
        });
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), t);
    });

    // ---------- Interface ----------

    /// <summary>Retângulo arredondado para botões e cartões (Image.Type.Sliced).</summary>
    public static Sprite Cartao() => Obter("cartao", () =>
    {
        const int t = 96; const float raio = 32f;
        var tex = Textura(t, t, (x, y) => new Color(1, 1, 1, Cobertura(DistRetArredondado(x, y, t, t, raio))));
        return Sprite.Create(tex, new Rect(0, 0, t, t), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(40, 40, 40, 40));
    });

    /// <summary>Degradê vertical (fundo das fases e do menu).</summary>
    public static Sprite Degrade(Color baixo, Color cima) => Obter($"degrade_{baixo}_{cima}", () =>
    {
        var tex = Textura(4, 256, (x, y) => Color.Lerp(baixo, cima, Mathf.SmoothStep(0f, 1f, y / 256f)));
        return Sprite.Create(tex, new Rect(0, 0, 4, 256), new Vector2(0.5f, 0.5f), 4f);
    });
}
