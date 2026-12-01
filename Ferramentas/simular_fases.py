"""
Simulador de saltos das fases do Splat!

Lê Assets/Editor/Fases/fases.json e, para cada salto da 'rota' de cada fase,
testa milhares de lançamentos (ângulo x força) com a mesma física da gosma:
gravidade x2, alcance máximo 14,7, gelo e metal deslizam, elástico quica,
vento empurra, espinho mata, verde/roxo/laranja grudam.

- 'rota': cada salto precisa ter pelo menos um lançamento que chega ao alvo.
- 'impossivel': saltos que NÃO podem dar certo (garantem que o caminho
  planejado é obrigatório). 'semVento' / 'semElastica' desligam esses elementos.

Simplificações: barras giratórias e espinhos móveis são ignorados (dependem do
momento certo); plataformas roxas são testadas em 5 pontos do percurso.

Uso:  python Ferramentas/simular_fases.py            (todas as fases)
      python Ferramentas/simular_fases.py 3 6        (só as fases 3 e 6)
"""
import json
import math
import sys
from pathlib import Path

import numpy as np

RAIZ = Path(__file__).resolve().parent.parent
ARQ = RAIZ / "Assets" / "Editor" / "Fases" / "fases.json"

G = 9.81 * 2.0                      # Gosma.escalaGravidade = 2
ALCANCE = 14.7                      # Gosma.alcanceMaximo
VMAX = math.sqrt(ALCANCE * G)
VMIN = VMAX * 0.35 / 3.0            # arrastoMinimo / arrastoMaximo
RAIO = 0.5
QUIQUE_PADRAO = 0.9
ATRITO_METAL = 8.0                  # Gosma.atritoDoMetal
DT = 1.0 / 120.0
T_MAX = 4.0
T_SEM_GRUDAR = 0.1
ALTURA_MINIMA = -12.0
R_CHEGADA = 0.7
R_CORACAO = 0.6

GRUDA = {"Normal", "Movel", "Desmorona"}
REPOUSOS = []  # pontos onde a gosma parou apoiada em metal/gelo durante as simulações


def rot(graus):
    r = math.radians(graus)
    c, s = math.cos(r), math.sin(r)
    return np.array([[c, -s], [s, c]])


def montar_blocos(fase):
    blocos = []
    paredes = fase.get("paredes") or "Liso"
    sala = [
        ("Parede Esquerda", paredes, -17.5, 0, 1, 20),
        ("Parede Direita", paredes, 17.5, 0, 1, 20),
    ]
    if fase.get("chao"):
        sala.append(("Chao", fase["chao"], 0, -9.5, 36, 1))
    if fase.get("teto"):
        sala.append(("Teto", fase["teto"], 0, 9.5, 36, 1))
    for nome, tipo, x, y, w, h in sala:
        blocos.append(dict(nome=nome, tipo=tipo, x=x, y=y, w=w, h=h))
    for b in fase["blocos"]:
        blocos.append(dict(b))
    for b in blocos:
        b.setdefault("rot", 0)
        for k in ("dx", "dy", "periodo", "graus", "forca", "quique"):
            b.setdefault(k, 0)
    return blocos


def pose(b, u):
    """Bloco na fração u (0..1) do percurso de ida."""
    return np.array([b["x"] + b["dx"] * u, b["y"] + b["dy"] * u])


def simular(fase, de, alvo, sem_vento=False, sem_elastica=False):
    blocos = montar_blocos(fase)
    alvos_fase = [0.0]
    alvo_bloco = next((b for b in blocos if b["nome"] == alvo), None)
    if alvo_bloco is not None and (alvo_bloco["dx"] or alvo_bloco["dy"]):
        alvos_fase = [0.0, 0.25, 0.5, 0.75, 1.0]

    total_ok = 0
    exemplo = None
    for u in alvos_fase:
        ok, ex = _simular_uma(fase, blocos, np.array(de, float), alvo, u, sem_vento, sem_elastica)
        total_ok += ok
        if ex and not exemplo:
            exemplo = ex
    return total_ok, exemplo


def _simular_uma(fase, blocos, de, alvo, u_alvo, sem_vento, sem_elastica):
    # Grade de lançamentos
    angs = np.radians(np.arange(0, 360, 2.0))
    vels = np.linspace(VMIN, VMAX, 24)
    A, S = np.meshgrid(angs, vels)
    A, S = A.ravel(), S.ravel()
    n = A.size
    P = np.tile(de, (n, 1))
    V = np.stack([np.cos(A) * S, np.sin(A) * S], axis=1)
    vivo = np.ones(n, bool)
    sucesso = np.zeros(n, bool)
    parado = np.zeros(n)
    ultimo_apoio = np.full(n, -10.0)

    # Geometria (blocos móveis que não são o alvo e espinhos que se mexem/giram são ignorados)
    geo = []
    ventos = []
    for b in blocos:
        tipo = b["tipo"]
        movel = bool(b["dx"] or b["dy"] or b["graus"]) or tipo == "Girador"
        if tipo == "Vento":
            if not sem_vento:
                R = rot(b["rot"])
                ventos.append((np.array([b["x"], b["y"]]), R, np.array([b["w"], b["h"]]) / 2, R[:, 1] * b["forca"]))
            continue
        if movel and b["nome"] != alvo:
            continue
        c = pose(b, u_alvo) if b["nome"] == alvo else np.array([b["x"], b["y"]], float)
        geo.append(dict(b=b, c=c, R=rot(b["rot"]), meia=np.array([b["w"], b["h"]]) / 2))

    # Contatos no início (a gosma está grudada neles)
    iniciais = {}
    for i, g in enumerate(geo):
        loc = (de - g["c"]) @ g["R"]
        q = np.clip(loc, -g["meia"], g["meia"])
        d = loc - q
        dist = np.linalg.norm(d)
        if dist < RAIO + 0.05:
            nl = d / dist if dist > 1e-6 else np.array([0, 1.0])
            iniciais[i] = nl @ g["R"].T

    triggers = []
    if alvo == "chegada":
        triggers.append((np.array([fase["chegada"]["x"], fase["chegada"]["y"]]), R_CHEGADA))
    elif alvo == "coracao":
        for c in fase.get("coracoes", []):
            triggers.append((np.array([c["x"], c["y"]]), R_CORACAO))

    grav = np.array([0, -G])
    t = 0.0
    while t < T_MAX and vivo.any():
        # Forças
        V[vivo] += grav * DT
        for c, R, meia, acel in ventos:
            loc = (P - c) @ R
            dentro = vivo & (np.abs(loc[:, 0]) <= meia[0]) & (np.abs(loc[:, 1]) <= meia[1])
            V[dentro] += acel * DT
        P[vivo] += V[vivo] * DT
        t += DT

        # Triggers (chegada / coração)
        for c, r in triggers:
            pega = vivo & (np.linalg.norm(P - c, axis=1) < r + RAIO)
            sucesso |= pega
            vivo &= ~pega

        # Colisões
        for i, g in enumerate(geo):
            b, tipo = g["b"], g["b"]["tipo"]
            loc = (P - g["c"]) @ g["R"]
            q = np.clip(loc, -g["meia"], g["meia"])
            d = loc - q
            dist = np.linalg.norm(d, axis=1)
            toque = vivo & (dist < RAIO)
            if not toque.any():
                continue
            dist_s = np.where(dist > 1e-6, dist, 1e-6)
            nl = d / dist_s[:, None]
            nl[dist <= 1e-6] = [0, 1]
            nw = nl @ g["R"].T
            vn = np.sum(V * nw, axis=1)

            if b["nome"] == alvo and tipo in GRUDA:
                if i in iniciais:
                    pode = toque & (t > T_SEM_GRUDAR)
                else:
                    pode = toque
                sucesso |= pode
                vivo &= ~pode
                toque &= ~pode
                if not toque.any():
                    continue

            if tipo == "Espinho" or (tipo == "Elastica" and sem_elastica):
                vivo &= ~toque
                continue

            if tipo in GRUDA:
                if i in iniciais:
                    n0 = iniciais[i]
                    outra_face = np.degrees(np.arccos(np.clip(nw @ n0, -1, 1))) > 45
                    batida = vn < -1.0
                    gruda = toque & (t > T_SEM_GRUDAR) & (outra_face | batida)
                else:
                    gruda = toque
                vivo &= ~gruda          # grudou em outro lugar: não é este salto
                toque &= ~gruda
                if not toque.any():
                    continue

            # Empurra para fora
            P[toque] += nw[toque] * (RAIO - dist[toque])[:, None]
            entrando = toque & (vn < 0)
            if tipo == "Elastica":
                q_el = b["quique"] if b["quique"] > 0 else QUIQUE_PADRAO
                V[entrando] = (V[entrando] - 2 * vn[entrando, None] * nw[entrando]) * q_el
            else:  # Gelo, Liso e lateral raspando: desliza
                if tipo in ("Liso", "Gelo"):
                    ultimo_apoio[toque & (nw[:, 1] > 0.5)] = t
                V[entrando] -= vn[entrando, None] * nw[entrando]
                if tipo == "Liso":  # metal freia o deslize (Gosma.atritoDoMetal)
                    tang = np.stack([-nw[:, 1], nw[:, 0]], axis=1)
                    vt = np.sum(V * tang, axis=1)
                    V[toque] -= (tang[toque] * vt[toque, None]) * (1 - math.exp(-ATRITO_METAL * DT))

        # Queda e parada sem grudar
        vivo &= P[:, 1] > ALTURA_MINIMA
        lento = np.linalg.norm(V, axis=1) < 0.2
        parado = np.where(lento, parado + DT, 0)
        # Parou em cima de metal/gelo: se apoia ali (Gosma.tempoParaApoiar). Não é o alvo,
        # mas vira um novo ponto de partida: guardado para procurar atalhos.
        apoiado = vivo & (parado > 0.25) & (t - ultimo_apoio < 0.15)
        if apoiado.any():
            REPOUSOS.extend(map(tuple, np.round(P[apoiado], 1)))
        vivo &= ~apoiado
        vivo &= parado < 3.0

    ok = int(sucesso.sum())
    ex = None
    if ok:
        k = np.flatnonzero(sucesso)[len(np.flatnonzero(sucesso)) // 2]
        ex = (round(math.degrees(A[k])), round(S[k] / VMAX * 100))
    return ok, ex


def main():
    dados = json.loads(ARQ.read_text(encoding="utf-8"))
    filtro = {int(a) for a in sys.argv[1:]}
    falhas = 0
    for i, fase in enumerate(dados["fases"], start=1):
        if filtro and i not in filtro:
            continue
        print(f"\n== {fase['nome']}: {fase.get('ensina', '')}")
        for passo in fase.get("rota", []):
            ok, ex = simular(fase, passo["de"], passo["alvo"])
            estado = "OK   " if ok else "FALHA"
            if not ok:
                falhas += 1
            dica = f"  (ex.: {ex[0]} graus, {ex[1]}% da forca)" if ex else ""
            print(f"  {estado} {passo['de']} -> {passo['alvo']}: {ok} lancamentos{dica}")
        for passo in fase.get("impossivel", []):
            ok, ex = simular(fase, passo["de"], passo["alvo"],
                             sem_vento=passo.get("semVento", False),
                             sem_elastica=passo.get("semElastica", False))
            extra = " sem vento" if passo.get("semVento") else " sem elastico" if passo.get("semElastica") else ""
            estado = "OK   " if ok == 0 else "ATALHO"
            if ok:
                falhas += 1
            dica = f"  (ex.: {ex[0]} graus, {ex[1]}% da forca)" if ex else ""
            print(f"  {estado} impossivel{extra}: {passo['de']} -> {passo['alvo']}: {ok} lancamentos{dica}")

        # Atalhos usando pontos de apoio (topo de metal/gelo onde a gosma pode parar e pular de novo)
        REPOUSOS.clear()
        for passo in fase.get("rota", []):
            simular(fase, passo["de"], "__nenhum__")
        grupos = {}
        for x, y in REPOUSOS:
            grupos.setdefault((round(float(x)), round(float(y))), []).append((float(x), float(y)))
        if grupos:
            print(f"  pontos de apoio em metal/gelo: {sorted(grupos)}")
        # Alvos que não podem ser alcançados a partir de um apoio (padrão: a chegada).
        proibidos = fase.get("proibidoAPartirDeApoio", ["chegada"])
        for chave, pts in sorted(grupos.items()):
            de = list(pts[len(pts) // 2])
            for alvo in proibidos:
                ok, ex = simular(fase, de, alvo)
                if ok:
                    falhas += 1
                    print(f"  ATALHO via apoio {[round(v, 1) for v in de]} -> {alvo}: {ok} lancamentos")
    print(f"\n{'Tudo certo.' if not falhas else f'{falhas} problema(s).'}")
    return 1 if falhas else 0


if __name__ == "__main__":
    sys.exit(main())
