"""Eğitilmiş ajanı (ck.pkl) oyunun okuduğu JSON biçimine çevirir.
Kullanım:  python train_sim.py 270   (süre sn, tekrar tekrar çalıştırılabilir)
           python export_model.py    -> Assets/Resources/enemy_pretrained.json
"""
import json, pickle, random, sys
import train_sim as sim
import __main__
__main__.DQN = sim.DQN; __main__.Net = sim.Net   # pickle, sınıfları __main__ altında kaydetti

ag, rounds, hist, rr = pickle.load(open("ck.pkl", "rb"))
g = sim.Game(ag, random.Random(99))
w = [g.play_round(learn=False, greedy=True) for _ in range(400)]
print("Eğitilen tur:", rounds, "| YZ kazanma oranı (greedy, 400 tur): %", round(100 * sum(x == 1 for x in w) / 400, 1))
ag.eps = 0.05
json.dump(ag.export(), open("../Assets/Resources/enemy_pretrained.json", "w"), separators=(",", ":"))
