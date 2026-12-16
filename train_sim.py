import math, random, json, sys, pickle, os, time
import numpy as np

HX, HY = 8.5, 4.5
DIAG = math.hypot(HX*2, HY*2)
CDMAX = [1.0, 4.0, 2.5]
DT = 1/30.0
BOT_DIST_FAR=7.0; BOT_DIST_NEAR=4.5; BOT_EVADE_RANGE=3.0; BOT_BOMB_RANGE=2.0
BOT_FIRE_MIN=.6; BOT_FIRE_MAX=1.0; BOT_AIM_ERR=18.0

def clamp(p, m=0.5):
    return np.array([min(max(p[0], -HX+m), HX-m), min(max(p[1], -HY+m), HY-m)])

def seg_dist(p, a, b):
    ab = b-a; ln = ab@ab
    if ln < 1e-6: return np.linalg.norm(p-a)
    t = min(max((p-a)@ab/ln, 0), 1)
    return np.linalg.norm(p-(a+ab*t))

class Net:
    def __init__(s, sizes, seed):
        r = np.random.RandomState(seed); s.sz = sizes
        s.W = []; s.b = []
        for l in range(len(sizes)-1):
            lim = math.sqrt(6.0/(sizes[l]+sizes[l+1]))
            s.W.append((r.rand(sizes[l+1], sizes[l])*2-1)*lim)
            s.b.append(np.zeros(sizes[l+1]))
    def run(s, x):
        s.a = [np.asarray(x, dtype=np.float64)]
        L = len(s.sz)-1
        for l in range(L):
            z = s.W[l]@s.a[l]+s.b[l]
            s.a.append(z if l == L-1 else np.tanh(z))
        return s.a[L]
    def train(s, x, k, t, lr):
        L = len(s.sz)-1
        o = s.run(x); err = o[k]-t
        d = np.zeros(s.sz[L]); d[k] = max(-1, min(1, err))
        for l in range(L-1, -1, -1):
            nd = s.W[l].T@d if l > 0 else None
            s.W[l] -= lr*np.outer(d, s.a[l]); s.b[l] -= lr*d
            if nd is not None:
                nd = nd*(1-s.a[l]**2); d = nd
    def copy(s, o):
        s.W = [w.copy() for w in o.W]; s.b = [b.copy() for b in o.b]

class DQN:
    def __init__(s, seed=1):
        sizes = [12, 32, 32, 4]
        s.on = Net(sizes, seed); s.tg = Net(sizes, seed); s.tg.copy(s.on)
        s.eps = 1.0; s.steps = 0; s.buf = []; s.wi = 0
        s.rng = random.Random(seed+1000)
        s.gamma = .95; s.lr = .003; s.epsmin = .05; s.decayr = .9992
    def select(s, st, mask, greedy=False):
        valid = [i for i in range(4) if mask[i]]
        if not greedy and s.rng.random() < s.eps:
            return s.rng.choice(valid)
        q = s.on.run(st).copy()
        return max(valid, key=lambda i: q[i])
    def remember(s, S, a, r, S2, d):
        t = (np.array(S), a, r, np.array(S2), d)
        if len(s.buf) < 6000: s.buf.append(t)
        else: s.buf[s.wi] = t; s.wi = (s.wi+1) % 6000
    def train(s, n):
        if len(s.buf) < 16: return
        for _ in range(n):
            S, a, r, S2, d = s.buf[s.rng.randrange(len(s.buf))]
            tgt = r
            if not d: tgt += s.gamma*float(np.max(s.tg.run(S2)))
            s.on.train(S, a, tgt, s.lr); s.steps += 1
            if s.steps % 150 == 0: s.tg.copy(s.on)
    def decay(s): s.eps = max(s.epsmin, s.eps*s.decayr)
    def export(s):
        ws = []; bs = []
        for l in range(3):
            for i in range(s.on.sz[l+1]):
                ws.extend(s.on.W[l][i].tolist()); bs.append(float(s.on.b[l][i]))
        return {"sizes": s.on.sz, "weights": [round(float(w), 6) for w in ws],
                "biases": [round(b, 6) for b in bs], "epsilon": round(s.eps, 6), "steps": s.steps}

class Game:
    def __init__(s, agent, rnd): s.ag = agent; s.R = rnd
    def play_round(s, learn=True, greedy=False, timeout=45.0, eps_override=None):
        R = s.R; ag = s.ag
        pp = np.array([-5., 0.]); ep = np.array([5., 0.])
        pv = np.zeros(2); php, ehp = 6, 10
        pcd = 0.0; botT = 0.0; botS = 0.0; botSign = 1.0; evel = np.zeros(2)
        cd = [0., 0., 0.]; dodge = 0.0; inv = False; orbT = 0.0; orbS = 1.0; dodgeDir = np.zeros(2)
        dtimer = 0.0; prevS = None; prevA = 0; acc = 0.0; hasPrev = False
        bullets = []  # [pos, vel, fromPlayer, life]
        bombs = []    # [pos, t]
        t = 0.0; result = 0
        def dmg_enemy(d):
            nonlocal ehp, acc
            if inv: acc += 0.4; return
            ehp = max(0, ehp-d); acc -= 0.5*d
        def dmg_player(d):
            nonlocal php, acc
            php = max(0, php-d); acc += 0.5*d
        while True:
            dt = DT; t += dt
            for i in range(3): cd[i] = max(0., cd[i]-dt)
            # player bot (guclu bot: nisan alir, mermiden ve bombadan kacar)
            pcd -= dt; botS -= dt; botT -= dt
            if botT <= 0:
                botT = R.uniform(.8, 1.8); botSign = -botSign
            toE = ep-pp; dE = np.linalg.norm(toE); dirE = toE/dE if dE > .01 else np.array([1., 0.])
            perpE = np.array([-dirE[1], dirE[0]])
            mv = perpE*botSign*.8 + dirE*(.5 if dE > BOT_DIST_FAR else (-.5 if dE < BOT_DIST_NEAR else 0.))
            for b in bullets:
                if b[2]: continue
                r = b[0]-pp; rd = np.linalg.norm(r)
                if rd < BOT_EVADE_RANGE and rd > 0:
                    vn = b[1]/np.linalg.norm(b[1])
                    if vn@(-r/rd) > .8:
                        pb = np.array([-vn[1], vn[0]])
                        sgn = -1.0 if (pp@pb) > 0 else 1.0
                        mv = mv + pb*sgn*2.0
            for bm in bombs:
                dd = pp-bm[0]; n = np.linalg.norm(dd)
                if n < BOT_BOMB_RANGE and n > 0: mv = mv + dd/n*2.5
            mn = np.linalg.norm(mv)
            if mn > 1: mv = mv/mn
            vel = mv*5.0
            np_ = clamp(pp+vel*dt)
            blocked = any(np.linalg.norm(np_-b[0]) < .75 and np.linalg.norm(np_-b[0]) < np.linalg.norm(pp-b[0]) for b in bombs)
            if not blocked: pp = np_
            else: vel = np.zeros(2)
            pv = vel
            if botS <= 0:
                botS = R.uniform(BOT_FIRE_MIN, BOT_FIRE_MAX)
                if pcd <= 0:
                    pcd = .28
                    tI = dE/11.0
                    aimp = ep + evel*tI
                    toA = aimp-pp
                    ang = math.radians(R.uniform(-BOT_AIM_ERR, BOT_AIM_ERR))
                    c, sn = math.cos(ang), math.sin(ang)
                    aim = np.array([c*toA[0]-sn*toA[1], sn*toA[0]+c*toA[1]])
                    if aim@aim > .01:
                        bullets.append([pp.copy(), aim/np.linalg.norm(aim)*11.0, True, 4.0])
            # enemy move
            toP = pp-ep; d = np.linalg.norm(toP)
            dirv = toP/d if d > .01 else np.array([1., 0.])
            perp = np.array([-dirv[1], dirv[0]])
            if dodge > 0: ev = dodgeDir*13.0
            else:
                orbT -= dt
                if orbT <= 0: orbS = -1.0 if R.random() < .5 else 1.0; orbT = R.uniform(1, 2.5)
                rad = 1.0 if d > 6.5 else (-1.0 if d < 4 else 0.0)
                v = dirv*rad*.8+perp*orbS*.7
                n = np.linalg.norm(v); ev = v/n*3.0 if n > 0 else np.zeros(2)
            ep2 = clamp(ep+ev*dt); evel = (ep2-ep)/dt; ep = ep2
            if dodge > 0:
                dodge -= dt
                if dodge <= 0: inv = False
            # projectiles
            nb = []
            for b in bullets:
                prev = b[0]; nxt = prev+b[1]*dt; b[0] = nxt; b[3] -= dt
                if b[3] <= 0 or abs(nxt[0]) > HX+1 or abs(nxt[1]) > HY+1: continue
                tgt = ep if b[2] else pp
                alive = ehp > 0 if b[2] else php > 0
                if alive and seg_dist(tgt, prev, nxt) < .45:
                    if b[2]: dmg_enemy(1)
                    else: dmg_player(1)
                    continue
                nb.append(b)
            bullets = nb
            nbm = []
            for b in bombs:
                b[1] += dt
                if b[1] >= 1.6:
                    if php > 0 and np.linalg.norm(pp-b[0]) < 1.7: dmg_player(2)
                else: nbm.append(b)
            bombs = nbm
            if php <= 0: result = 1; break
            if ehp <= 0: result = -1; break
            if t > timeout: result = 0; break
            # decision
            dtimer += dt
            if dtimer >= .35:
                dtimer = 0
                rel = pp-ep
                st = np.zeros(12)
                st[0] = rel[0]/(HX*2); st[1] = rel[1]/(HY*2); st[2] = np.linalg.norm(rel)/DIAG
                st[3] = pv[0]/5.0; st[4] = pv[1]/5.0; st[5] = ehp/10.0; st[6] = php/6.0
                for i in range(3): st[7+i] = 1-cd[i]/CDMAX[i]
                best = 1.0; inc = 0.0
                for b in bullets:
                    if not b[2]: continue
                    r = b[0]-ep; dist = np.linalg.norm(r)/10.0
                    if dist < best:
                        best = dist
                        vn = b[1]/np.linalg.norm(b[1]); rn = r/np.linalg.norm(r) if np.linalg.norm(r) > 0 else r
                        inc = 1.0 if vn@(-rn) > .7 else 0.0
                st[10] = min(max(best, 0), 1); st[11] = inc
                if hasPrev and learn:
                    ag.remember(prevS, prevA, acc-.005, st, False); ag.train(4)
                acc = 0.0
                if learn: ag.decay()
                mask = [cd[0] <= 0, cd[1] <= 0, cd[2] <= 0, True]
                a = ag.select(st, mask, greedy)
                if a == 0:
                    cd[0] = 1.0
                    lead = min(.5, np.linalg.norm(ep-pp)/9.0)
                    aim = pp+pv*lead
                    dv = aim-ep
                    if np.linalg.norm(dv) > 0: bullets.append([ep.copy(), dv/np.linalg.norm(dv)*9.0, False, 4.0])
                elif a == 1:
                    cd[1] = 4.0
                    bp = pp+(pv/np.linalg.norm(pv)*1.6 if pv@pv > .1 else 0)
                    bombs.append([clamp(bp, .6), 0.0])
                elif a == 2:
                    cd[2] = 2.5
                    dv = pp-ep; n = np.linalg.norm(dv); dv = dv/n if n > 0 else np.array([1., 0.])
                    pr = np.array([-dv[1], dv[0]])
                    dodgeDir = pr*(-1.0 if R.random() < .5 else 1.0); dodge = .25; inv = True
                prevS = st; prevA = a; hasPrev = True
        term = 2.0 if result == 1 else (-2.0 if result == -1 else 0.0)
        if hasPrev and learn:
            ag.remember(prevS, prevA, acc+term, prevS, True); ag.train(16)
        return result

if __name__ == "__main__":
    budget = float(sys.argv[1]); ck = "ck.pkl"
    if os.path.exists(ck):
        ag, rounds, hist, rr = pickle.load(open(ck, "rb"))
    else:
        ag = DQN(seed=7); rounds = 0; hist = []; rr = random.Random(123)
    g = Game(ag, rr); t0 = time.time()
    while time.time()-t0 < budget:
        hist.append(g.play_round()); rounds += 1
        if rounds % 100 == 0:
            w = hist[-100:]
            print(rounds, "AI win% last100:", sum(1 for x in w if x == 1), "draw", sum(1 for x in w if x == 0), "eps", round(ag.eps, 3), "steps", ag.steps, flush=True)
    pickle.dump((ag, rounds, hist, rr), open(ck, "wb"))
