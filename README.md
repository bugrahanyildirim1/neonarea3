# Neon Arena – Öğrenen Rakip

> BLM0364 Oyun Programlama Projesi · Bursa Teknik Üniversitesi

 Oyna: https://bugrahanyildirim1.itch.io/neon-arena-23360859047

 Oynanış videosu:https://www.youtube.com/watch?v=QIoAVm5eSrg

![Oyun içi görsel 1]<img width="1280" height="720" alt="image" src="https://github.com/user-attachments/assets/8e80ec86-0bce-4377-b0b4-9279b6aa7fa5" />

![Oyun içi görsel 2] <img width="1280" height="720" alt="image" src="https://github.com/user-attachments/assets/5d39e4de-f0d4-4da4-b9e9-29e6136d664f" />


## Hikâye
Neon Arena, yıllardır sessiz kalan bir eğitim simülasyonudur. Simülasyonun savunma robotu her karşılaşmada
oyuncunun hamlelerini izler ve bir sonraki turda daha akıllı davranır. Amacın robotu etkisiz hâle getirmek;
ama her turda biraz daha zorlaşan bir rakibe karşı hayatta kalmak zorundasın.

## Oynanış
| Kontrol | İşlev |
|---|---|
| WASD / Ok tuşları | Hareket |
| Fare sol tık / Boşluk | Ateş (fare yönüne) |
| Esc | Duraklatma menüsü |

Rakip robotun **üç benzersiz saldırı/savunma aksiyonu** vardır:
1. **Mermi atma** – oyuncuya doğru (hafif hedef önleyerek) ilerleyen mermi
2. **Bomba bırakma** – oyuncunun yoluna konur, geçişi kapatır ve kısa süre sonra patlar
3. **Hızlı kaçış (dodge)** – sağa/sola atılan, kısa süre dokunulmazlık veren hamle

Hangi aksiyonun ne zaman kullanılacağına **yalnızca yapay zeka modeli** karar verir.

## Yapay Zeka Mimarisi
- **Algoritma:** Deep Q-Network (DQN), sıfırdan C# ile yazıldı (`Assets/Scripts/AI`). Harici kütüphane/API yok; **tamamen lokalde** çalışır.
- **Ağ:** 12 girdi → 32 → 32 → 4 çıktı (tanh gizli katmanlar, lineer çıkış), kendi geri yayılım (backprop) uygulamamız.
- **Durum (12 girdi):** oyuncunun göreli konumu ve uzaklığı, oyuncu hızı, iki tarafın can oranı, 3 aksiyonun bekleme süresi hazırlığı, en yakın oyuncu mermisi ve üzerimize gelip gelmediği.
- **Aksiyonlar (4 çıktı):** Mermi, Bomba, Dodge, Bekle.
- **Ödül:** oyuncuya hasar +0.5/can, alınan hasar −0.5/can, başarılı dodge +0.4, tur sonu ±2, küçük zaman cezası.
- **Öğrenme:** ε-greedy keşif (başta tamamen rastgele), deneyim tekrarı (replay buffer), hedef ağ, her karar adımında çevrimiçi eğitim.
- **Kural tabanlı karar yoktur.** Rakibin tek “kural”ı hareketin (transform) yörünge hareketidir; bu puanlanan aksiyon değildir.

### Eğitimsiz / Ön eğitimli model
Ana menüde açıkça sunulur:
- **Eğitimsiz:** sıfırdan başlar, yalnızca `enemy_untrained_session.json` dosyasına yazar.
- **Ön eğitimli:** `enemy_trained.json` (yoksa oyunla gelen `Resources/enemy_pretrained.json`) yüklenir; eğitim devam eder.
  Repodaki hazır model, oyunun Python kopyasında aynı DQN algoritmasıyla eğitilmiştir (bkz. [tools/](tools/README.md)).
- Eğitimsiz mod, eğitimli model dosyasının **üzerine asla yazmaz**.
- **Hızlı Eğitim Modu:** nişan alan ve kaçan bir bot oyuncuya karşı 4x hızda eğitim; `enemy_trained.json` dosyasını üretir.
- Simülasyonda ölçülen sonuç: rastgele hamle yapan rakip botu yaklaşık %40-50 yenerken, eğitilmiş model yaklaşık %90 yeniyor.

## Özellikler
- Ana menü ve duraklatma menüsü
- Aksiyona bağlı ses efektleri (atış, isabet, patlama, dodge, menü tıklaması) ve oynanış sırasında arka plan müziği
- Karakter animasyonları (hareket/bekleme, hasar yanıp sönmesi, dodge saydamlığı)
- Tur sayacı, galibiyet sayıları, “son 10 turda YZ başarısı” ve ε (keşif oranı) göstergesi: öğrenmeyi canlı izleyin

## Geliştirme Süreci
- Özellik başına ayrı branch, her değişiklik Pull Request ile `main`'e girer; `main`'e doğrudan commit yok ([CONTRIBUTING.md](CONTRIBUTING.md)).
- Her özelliğin EditMode testleri `Assets/Tests` altındadır; GitHub Actions CI (`.github/workflows/ci.yml`) her PR'da çalışır.

## Ekip (kendi bilgilerinizle değiştirin)
Buğrahan Yıldırım https://github.com/bugrahanyildirim1

## Kurulum
Unity Hub → **Add → Add project from disk** ile bu klasörü açın (Unity 2022.3 LTS önerilir; Unity 6 da açabilir).
İlk açılışta gerekli sahne ve Build Settings otomatik hazırlanır. **Play**'e basmanız yeterlidir. Ayrıntı: [docs/KURULUM.md](docs/KURULUM.md).
