# Katkı Kuralları

1. `main` korumalıdır: **doğrudan commit/push yok.** (GitHub → Settings → Branches → Branch protection rule: "Require a pull request before merging" + "Require status checks to pass" → `Unity EditMode testleri`.)
2. Her özellik kendi branch'inde geliştirilir: `feature/ai-dqn`, `feature/menus`, `feature/audio` …
3. Özellikle birlikte test yazılır (`Assets/Tests/EditMode`).
4. Branch'ten `main`'e Pull Request açılır, CI yeşil olunca ve en az bir kişi incelediğinde birleştirilir.
5. Commit mesajları kısa ve açıklayıcı olur ("DQN: hedef ağ senkronizasyonu eklendi").
