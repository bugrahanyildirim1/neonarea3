# Kurulum ve Teslim Rehberi

## 1) Projeyi Unity'de açma
1. Unity Hub → **Add → Add project from disk** → bu klasörü (içinde `Assets`, `Packages`, `ProjectSettings` olan) seçin.
   Unity 2022.3 LTS önerilir (`ProjectSettings/ProjectVersion.txt` → 2022.3.47f1). Farklı bir 2022.3.x sürümü kuruluysa Hub sürüm yükseltme sorar, kabul edin.
2. İlk açılışta `ProjectBootstrap` betiği `Assets/Scenes/Main.unity` sahnesini oluşturur ve Build Settings'e ekler.
   Active Input Handling "yalnızca yeni Input System" ise otomatik "Both" yapılır ve Unity'yi yeniden başlatmanız istenir.
   (Elle: **Edit → Project Settings → Player → Other Settings → Active Input Handling = Both**.)
3. **Play**'e basın. `GameManager` oyunu kendi kurar; sahne boş olabilir.
4. Test: **Window → General → Test Runner → EditMode → Run All**.

## 2) Ön eğitimli model
Hazır model `Assets/Resources/enemy_pretrained.json` olarak repoda gelir; ek işlem gerekmez.
İsterseniz yenileyin: Play → **Hızlı Eğitim Modu** → 10-15 dk bekleyin → **Ana Menü**'ye dönün (model kaydedilir) →
`enemy_trained.json` dosyasını (konum: `Application.persistentDataPath`) `Assets/Resources/enemy_pretrained.json` üzerine kopyalayın.

## 3) Ekran görüntüleri (README için en az 2 adet şart)
Oyun çalışırken **F12** tuşuna basın; görüntüler `Application.persistentDataPath/screenshots/` klasörüne kaydolur
(Windows: `%USERPROFILE%\AppData\LocalLow\<şirket>\<ürün>\screenshots`). İkisini seçip repoya
`docs/screenshot-1.png` ve `docs/screenshot-2.png` adıyla koyun. (WebGL'de F12 çalışmaz; Editor veya Windows build'de alın.)

## 4) Build ve itch.io
1. Unity menüsü: **NeonArena → WebGL Build (itch.io)** (sıkıştırmayı kapatır, `Build/WebGL` klasörüne alır).
2. `Build/WebGL` klasörünün **içindekileri** ZIP'leyin (`index.html` ZIP'in kökünde olmalı).
3. itch.io → Upload new project → Kind of project: **HTML** → ZIP'i yükleyin → "This file will be played in the browser" → Viewport 960x600 → **Public** → Save.
4. İsteğe bağlı: **NeonArena → Windows Build** çıktısını da aynı sayfaya ekleyin (WebGL'de model kaydı tarayıcıya bağlı olduğundan yedek olur).

## 5) GitHub (PR + CI)
1. Repo oluşturun, içeriği yükleyin. Üyeleri **Settings → Collaborators** ile ekleyin.
2. **Settings → Branches → Add rule** (`main`): "Require a pull request before merging".
3. İlk push'tan sonra her değişikliği `feature/...` branch'inde yapıp PR ile birleştirin ([CONTRIBUTING.md](../CONTRIBUTING.md)).
4. CI için repo **Settings → Secrets and variables → Actions** altına `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` ekleyin (game.ci/docs/github/activation).
   Lisans ayarı yetişmezse bile `.github/workflows/ci.yml` ve `Assets/Tests` repoda görünür olmalıdır.

## 6) Teslim kontrol listesi
- [ ] Repo bir üyeye ait, diğer üyeler **Contributor/Collaborator**
- [ ] `main` korumalı; değişiklikler PR ile geldi; CI çalışıyor
- [ ] 2-5 dk oynanış videosu herkese açık (YouTube/Drive)
- [ ] itch.io sayfası **Public**, oyun açılıyor, ana menüde eğitimsiz/ön eğitimli seçenek görünüyor
- [ ] `README.md`: itch.io ve video linkleri dolduruldu, `docs/screenshot-1.png` ve `screenshot-2.png` eklendi, ekip isimleri yazıldı
- [ ] LinkedIn gönderisi (görsel/video + itch.io + GitHub bağlantısı) → taslak: `docs/linkedin-post.md`
- [ ] Ekampüs'e **yalnızca** GitHub ve LinkedIn bağlantıları girildi; **her üye** kendi hesabından gönderdi

## 7) Video için öneri akışı (2-5 dk)
1. Ana menü ve seçenekler (eğitimsiz / ön eğitimli) – 20 sn
2. Eğitimsiz modelde rastgele davranış – 45 sn
3. Hızlı Eğitim Modu'ndan kısa kesit, HUD'da başarı oranının artışı – 30 sn
4. Ön eğitimli model: bomba, mermi ve dodge kullanımı – 60 sn
5. Duraklatma menüsü, ses ve animasyon – 20 sn
6. Mimari özeti: DQN, durum/ödül tasarımı – 30 sn
