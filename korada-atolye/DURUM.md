# KORADA: proje durduruldu (28.12.2026, 16.40)

Kullanıcı "geri açtırana kadar durdur" dedi. O isteyene kadar yeni iş yapılmaz.

## Hazır ve denenmiş
- `korada/`: web oyunu. Ana menü, tek tıkla başlama, Türkçe + İngilizce (`js/` Türkçe kaynak, `js-en/` ondan üretilir), telefonda dokunmatik kumanda, vuruşlarda kan yerine toz.
- `korada-unity/`: Unity projesi (6000.7.1f1). Web oyununu kendi penceresinde açar. `KORADA-AC.bat` projeyi Hub'a uğramadan Unity'de açar (Unity gerekir; Windows'ta denenmedi). Paket: `sh korada-unity/guncelle.sh cikti.zip`.
- Site (yalnız kullanıcıya açık): https://claude.ai/artifact/7T356Jfz2bi9NEM69kTJzv

## Geri açılınca sıra (kullanıcının son istekleri)
1. **Online**: menüde "Online oyna", isim yazma yeri, basınca doğrudan giriş, isimler karakterlerin üstünde, ortak ada (yapılar, kutular, kesilen ağaçlar, hayvanlar, saat), oyuncular birbirine vurabilir. Hiçbir satırı yazılmadı.
   - Plan: Cloudflare Workers + Durable Object (SQLite). Ücretsiz sınırlar (28.12.2026'da sayfadan okundu): günde 100.000 istek, gelen WebSocket iletileri 20'de 1 sayılır (günde 2 milyon ileti), 13.000 GB-s (bir oda için yaklaşık 28 saat), günde 100.000 satır yazma, 5 GB. Hesabı kullanıcı açar; anahtar yalnız güvenli formla istenir (host api.cloudflare.com). Yerelde `wrangler`/`miniflare` ile denenir.
   - Oyuncu durumu saniyede en çok 8 ileti; hayvanları yakındaki oyuncunun bilgisayarı yürütür; dünya değişiklikleri sunucuda saklanır; isimler süzülür; Esc online'da dünyayı durdurmaz, uyuyarak saat atlanmaz.
2. **Uygulama**: tarayıcı ve link olmadan. Windows için Electron (45.8.2, https://registry.npmmirror.com/-/binary/electron/ adresinden, SHA256 npm paketindeki `checksums.json` ile karşılaştırılır; win32-x64 zip 159 MB) ya da WebView2'li küçük bir exe (oyunla birlikte yaklaşık 32 MB, burada denenemez). Sonra Android APK (WebView). `korada/js/core/host.js` içindeki `host.quit()` uygulamanın çıkış düğmesi içindir.
   - CrazyGames yalnız tarayıcı oyunu alır; uygulama itch.io'ya indirme olarak konur (kapak 630x500, ekran resimleri, Türkçe + İngilizce tanıtım yazısı).
3. **Satışa kapalı iki model** hâlâ oyunda: "Wolf with Animations" (CC BY-NC-SA) ve "Old Car Wreck" (CC BY-NC). Para kazanmadan önce değişecek.
   - Kurt yarım: `kurt/` (taslak: Tari Buttaccio "Wolf", CC BY 4.0, gövde yeniden yapıldı; iskelet, ağırlıklar, yürüyüş ve tırıs hazır, koşu ve sinsi yürüyüş bakılacaktı; doku, kürk, oyuna koyma kaldı). Hurda araca başlanmadı.
4. **Ana karakter** (`RTC7d.fbx`): kaynağı bilinmiyor. Dosyada "Camille RTC" adı var. Kullanıcıya hangi siteden indirdiği soruldu, yanıt yok. Lisansı uygun değilse serbest lisanslı bir karakterle değişecek (önce sor).
5. **Tam Unity (C#) sürümü**: yarım, aşağıda.

## Tam Unity sürümü
- `korada-unity/Assets/Korada/Core`, `Engine`: C# temel, çizim, doku, ses (bitti), arayüz motoru (`Engine/Dom`, son hatalar düzeltiliyordu: tablolarda bir hata ve `display:none`dan dönen öğenin çocukları; yazı paketi `arayuz/jost.bytes`). Gerçek Unity'de hiç açılmadı.
- `ceviri/`: JS → C# çevirici (`run.sh`). Son sonuç 65 dosya, 0 derleme hatası; menü eklenmeden önceydi, yeniden çalıştırılacak.
- `kosucu/`: C# oyununu Unity olmadan çalıştırır (`go.sh`). `WorldRoads.roads()` içinde duruyor: `patches.mjs`e `world/roads.js` için `[x / 10, z / 10, y / 10, 0]` düzeltmesi yazılacak.
- `golge/`: gölgelendirici çevirici ve deneme çizimi. `beam.js` değiştiği için `golge.py` yeniden çalıştırılacak. `Renderer.cs`: `IGpu`ya `void Size(int w, int h)` ve `setSize` içinde çağrısı; `Assets/csc.rsp` içine `-unsafe`; `Host.cs`e `lang`.
- `guncelle.sh` bu yarım klasörleri pakete koymaz.

## Kurallar
- Rust'ın adı, eşyaları, modelleri, sesleri kullanılmaz; kullanıcının gönderdiği rust-nomad ve rust-scientist dosyaları kopyalanmadı, kıyafetler özgün.
- Yalnız CC0 / CC BY ya da kendi işimiz; yazar ve lisans "Emeği geçenler"de yazar.
- Parola veya anahtar sohbette istenmez. Pull request yalnız istenirse açılır. İş dalı: `claude/modest-mccarthy-wzn941`.
- `js/` değişince: `ACORN=<acorn klasörü>/ node korada-dil/dil.mjs make`.
- Betiklerdeki yollar eski geçici klasörü gösterir (`/tmp/claude-0/s/501060920150/scratchpad`); başlarken oraya kopyala ya da yolları değiştir. three 0.188, acorn, playwright-core npm'den; indirilen modeller depoda yok.
