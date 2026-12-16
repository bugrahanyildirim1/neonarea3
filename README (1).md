# tools/ – Ön eğitimli modelin üretimi

`Assets/Resources/enemy_pretrained.json`, oyunun başsız (headless) Python kopyasında eğitildi:
`train_sim.py` aynı arena, aynı 12 girdili durum vektörü, aynı ödüller ve **aynı DQN algoritmasıyla**
(12→32→32→4, tanh, deneyim tekrarı, hedef ağ, ε-greedy) yazılmıştır; C# tarafındaki `DQNAgent` ile birebir uyumlu JSON üretir.
Oyun tamamen lokal çalışır; Python yalnızca bu modeli önceden üretmek için kullanıldı.

Kendi modelinizi üretmek için (Python 3 + numpy):

    cd tools
    python train_sim.py 270     # 270 sn eğitim, ck.pkl'e kaydeder; ister tekrarlayın
    python export_model.py      # ../Assets/Resources/enemy_pretrained.json dosyasını günceller

Alternatif: oyunda **Hızlı Eğitim Modu**'nu çalıştırın; `enemy_trained.json` oluşur,
`Assets/Resources/enemy_pretrained.json` olarak kopyalayın.
