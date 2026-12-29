# KAMODA: durum (29.12.2026)

Kullanıcı 29 Aralık 13.00'e (Türkiye saati) kadar geliştirmeye devam edilmesini istedi. Sıra: online, uygulama, göl ve nehir görüntüsü, satışa kapalı iki model, itch.io sayfası, sonra tam Unity sürümü.

## Hazır ve denenmiş
- `korada/`: oyun (`js/` Türkçe kaynak, `js-en/` ondan üretilir). Depo klasörünün adı ve kayıt anahtarları (`korada.*`) eski adla kaldı, oyunun adı KAMODA.
- `korada-sunucu/`: online sunucu. Cloudflare Workers + Durable Objects, adı `kamoda`, adresi `korada/js/net/adres.js` içinde. Beş ada, ada başına 40 kişi. `node dene.mjs` bütün kuralları dener, `node yukle.mjs` sunucuyu yükler (anahtar yalnız ortamdaki güvenli formdan gelir, depoda yoktur). `node yerel.mjs 8787 klasör` yerelde çalıştırır.
- Online 0.10.0: ortak ada, yapılar, sandıklar, kapılar ve şifreleri, ağaçlar, saat, oyuncular, savaş, hayvanlar ve düşmanlar.
- Online 0.11.0: kamyon, kayık, otojir ve atlar; Külcü üsleri, ikmal yükü, kor taşları, hurda araçlar; takımlar (B tuşu: isimle ara, davet et; Y kabul, N ret; takım içinde zarar yok).
- 0.12.0: göl ve dereler baştan (gerçek kıyı, su altı uzağa kadar görünür, şelaleler, yolun altında taş menfezler: `world/island.js` `brooks()`, `gfx/water.js`, `world/menfez.js`). Sandıkların ve araçların yeri ve numarası değişmedi.
- Satışa kapalı iki model oyundan çıktı: kurt artık "Wolf" (Tari Buttaccio, CC BY 4.0) heykelinden yapıldı (`kurt/w1.py`…`w6.py`, `acts.py`, `coat.py`, `fpack.py`, `repack.mjs`), hurda araba "Rusted alfa romeo old car" (mimekiru, CC BY 4.0) modelinden (`kurt/wreck.py`, `carpack.py`).
- `korada-uygulama/`: Windows uygulaması (`yap.mjs`, tek dosya KAMODA.exe) ve Android paketi (`yap-android.mjs`). Android imza anahtarı depoda yoktur.
- `korada-atolye/denemeler/online/`: iki kişilik denemeler (`alle.sh` hepsini çalıştırır).

- Kül Gemisi (zeplin) herkes için aynı: `js/net/ash.js` (kim yönetir, kimi avlar, isabetler, enkaz ve sandıkları), satır türü `g`. Yöneten oyuncu düşerse sıradaki devralır.
- Yazışma: Enter, `js/ui/chat.js`; sunucuda `soz.js` (kötü söz ve bağlantı süzgeci, hız sınırı; hiçbir şey saklanmaz), harf `i`. Susturma B penceresinde, kapatma Ayarlar'da.
- Fener savaşı herkes için aynı: `js/net/lamp.js`, tek satır `gfener`. Yakan kişinin çekirdeği biter, fener iki ada günü yanar; başında duranlar birlikte korur, yöneten düşerse sıradaki devralır. Denemeler `two16.mjs` (iki kişi), `fener1.js` (tek kişi).
- Takım arkadaşını kaldırma ve ortak harita işaretleri: `js/net/rescue.js` (yere düşenin oyunu süreyi sayar: 45 saniye, kaldırma 4,5 saniye), `Team.share/pinned` (`js/net/team.js`), gösterge `Fallen` (`js/ui/team.js`). Sözler `['q', pid, 'R'|'M', …]`; eski sürümler anlamazsa yok sayar. Deneme `two17.mjs`.
- Hareketler (O tuşu, telefonda düğme): el salla, göster, alkışla, selam ver, otur, ellerini kaldır. `js/game/signs.js`, şerit `js/ui/signs.js`; ötekilere `['a', 160, 'E', ad]`. Deneme `two18.mjs`.
- "Görünüm" sayfası: saç, ten, kulaklık, üst, pantolon rengi. `js/game/looks.js` (tek sayı: parça başına üç bit), renkler `DYES` (`js/gfx/materials.js`), sayfa `js/ui/looks.js`. Ötekilere kıyafet listesinin sonunda `%` ile başlayan söz olarak gider, eski sürümler onu görmezden gelir. Deneme `two19.mjs`.
- Evine saldırı haberi: `js/net/alarm.js` (45 m'den uzaktayken yazı, boru sesi, haritada işaret; dönünce "Sen yokken"). Deneme `two20.mjs`.
- Yönetici araçları: `korada-sunucu/yonetim.js` (harf `z`: kod, oyundan atma, yasak, af, duyuru), oyunda `js/net/owner.js` (yazışmada `/yardim`, B penceresinde düğmeler). Kod Cloudflare'de `YONETICI` gizli değeridir, depoda yoktur; ilk kez ya da değiştirmek için `YONETICI=... node yukle.mjs`, sonraki yüklemeler ona dokunmaz. Deneme `two21.mjs`.
- Sürüm: `korada/js/net/adres.js` `SURUM` ile `korada-uygulama/package.json` aynı olmalı, `yap.mjs` ve `yap-android.mjs` farklıysa durur. `node yukle.mjs` bu numarayı sunucuya yazar; ilk sayfa `/durum`dan adadaki oyuncu sayısını ve yeni sürümü okur (`js/ui/cover.js` `told`, `ask`). Yeni bir program dosyası gerekiyorsa önce o gönderilir, sonra sunucu yüklenir.
- Ölünce takım arkadaşının yatağında da uyanılır: `online.js` `beds()`, `menus.js` `Death.open`. Deneme `two22.mjs`.
- Dükkân: `js/net/shop.js` (kural), `js/ui/shop.js` (pencere); sen yokken de satar, fiyat satırları eşyanın verisinde `f`, satışlar `e`. Tabela: `js/gfx/boards.js` (boyanan yazı), `js/ui/board.js`, yazı `x` (en çok 48 harf, süzgeç sunucuda). Denemeler `two24.mjs`, `two25.mjs`.
- Uygulama kendini yeniler: `korada-uygulama/paket.mjs` depodaki oyunu `taban.json` ile (en eski programın dosyaları) karşılaştırır, değişenler tek küçük paket olur; `korada-sunucu/yukle.mjs` paketi sunucuyla birlikte yükler (`/yenile`, `/yenile/<özet>`). Program (`main.js` `renew`, `lay`, `drop`) açılırken sorar, her dosyanın SHA-256 özetini denetler, oyuncunun klasörüne koyar. Oyun onunla açılmazsa bir önceki çalışan sürüme döner. Yani yeni sürüm vermek için: `adres.js` + `package.json` sürümünü yükselt, `js/ui/news.js`e satır ekle, commit et, `node yukle.mjs`. **Yeni program dosyası (KAMODA.exe) yalnız `main.js`, `preload.js` ya da Electron değişince gerekir; o zaman `node paket.mjs taban <oyun>` ile `taban.json` da yenilenir.** Denemeler `denemeler/uygulama/yenile.mjs`.
- **Küçük sürüm çıkarma** (program değişmediyse, yani `main.js`, `preload.js`, Electron aynıysa): `SURUM` (`js/net/adres.js`) ve `korada-uygulama/package.json` sürümünü artır, `js/ui/news.js` başına yazısını ekle (İngilizcesi `korada-dil/en.json`), denemeler, commit, `/ada/1..5` boş mu bak, `korada-sunucu/yukle.mjs`. Uygulamalar açılınca kendileri alır. `taban.json` değişmez (yeni exe çıkınca `node paket.mjs taban <oyun klasörü>`). Gerçek sunucudan yenilenme denemesi: `denemeler/uygulama/canli.mjs <sürüm>` (paketlenmiş Linux uygulamasıyla).
- Pencerelerin kapanınca çalışan işlevi `closing()` adını taşır (`ui.js` `shut`). `done()` şifre kutusunda "şifre bitti" demektir; ikisi aynı adı taşıyınca 0.16.0'da kilitler geri sökülüyordu.
- Kilitli kapıyı, kilidi takanın takımı şifresiz açar: sunucuda `oda.js` `opens`, oyunda `online.js` `mate` (`p.by` = kilidi takan). Deneme `two28.mjs`.
- Sıralama (L tuşu): sayılar oyuncunun kaydında (`P.stat`: `kul`, `hay`, `us`, `gemi`, `sag`, `uzun`), oyun onları harf `n` ile söyler (`js/net/rank.js`), sunucu adanın kaydında tutar (`korada-sunucu/sira.js`): sayılar yalnız artar, olabileceğinden hızlı artana inanılmaz, oyuncu yenmeyi sunucu kendi sayar (takım arkadaşı sayılmaz). Pencere `js/ui/rank.js`, birincinin adı altın renkte (`others.js`). Puan ağırlıkları `sira.js` `WORTH`; değişirse pencerenin altındaki yazı da değişmeli. Deneme `two29.mjs`.
- Gece birlikte uyku: `js/net/sleep.js`, harf `y` (oyun: yattım 1 / kalktım 0), `v` (sunucu: yatan, gereken, sabah olunca adanın yeni başlangıç zamanı `t0`). Adadakilerin yarısından fazlası yatınca sunucu (`oda.js` `night`) adayı gecenin kalanı kadar yaşlandırır, saat herkeste aynı kalır. Oyunu eski olan biri adadaysa gereken 0 gelir ve sabah olmaz. Bağlantı kopunca `again()` yeniden söyler. Deneme `two30.mjs` (ada ilk gecesinde olmalı: `YAS=1400 ./zwei.sh`).
- Takım görevleri: `net/team.js` `did`/`helped`, söz `['q', pid, 'T', olay, kelime]`; 120 m içindeki takım arkadaşının kurduğu, yaktığı, güçlendirdiği, aradığı ve onardığı da görev listesinde sayılır. Malzeme toplama, hikâye parçaları ve yer keşfi bilerek ayrı kaldı.
- Adanın işi (0.19.0): her ada gününde herkesin birlikte bitirdiği tek iş. Sunucu `korada-sunucu/is.js` (`meta.is`; tür sırayla değişir, hedef o an adada olan kişi sayısına göre, `WORK`), oyun `js/net/job.js` (`JOBS` hangi sayaca bakılacağı, `PRIZE` ödüller), harf `n`, sözler `is` ve `odul`. Oyun yalnız `['n','is']` diye sorarsa sunucu ona anlatır (eski sürümler hiç duymaz). Payı hedefin yirmide birine varan herkes ödül ve 10 puan alır; o an adada olmayan geri gelince alır. Ekrandaki satır `hud.js` `tasks` (ilk bölüm bitince görünür), ayrıntısı L penceresinde. Deneme `two31.mjs` ve `dene.mjs`.
- Koruma (0.20.0): adaya ilk kez gelen 30 dakika korunur (`js/net/guard.js`, süre karakter kaydında `gk`). Öteki oyuncular ona, o da onlara, evlerine ve sandıklarına zarar veremez; ilk denemede uyarılır, 2,5-20 saniye içinde yinelerse koruma biter. Ötekiler bunu görünüş listesindeki `+` sözünden bilir (`others.js` `guarded`), adın yanında kalkan durur. Eski sürümlerin vuruşunu korunan kişinin kendi oyunu geri çevirir; Külcü mermisi `v` sözünün son sayısıyla (1) ayrılır. Sahibi yokken evin dayanıklılığı sunucuda: `oda.js` `weak` (ocağı yanan ve hiçbir yetkilisi adada olmayan ya da çıkalı 10 dakika geçmiş ev yarı hasar alır), vurana 90 saniyede bir `j` harfiyle söylenir. Denemeler `two32.mjs`, `dene.mjs`. İki kişilik denemelerde `gir.js` korumayı kapatır.
- Oturan, yatan ya da araçtaki oyuncunun adı başının yüksekliğini izler (`others.js` `names`).
- Uzun deneme: `denemeler/uygulama/uzun.mjs <dakika>` (iki paketlenmiş oyun gerçek sunucuda dolaşır, keser, yazışır, uyur; dakikada bir satır). 0.18.0 ile 22 dakika: kopma yok, hata yok, bellek 155-180 MB arasında sabit, geride hiçbir şey kalmadı. Windows'ta kendini yenileme: `winyol.sh` (programın kendi kodu Windows Electron içinde, penceresi taklit), 0.16.0 → 0.18.0 oldu.
- Eritme ocağına cevher koyunca iki göze bölünür (`panels.js` `share`), bir parça 5 saniye; tezgâhın menzili 5,4 m (`deploy.js`).
- Yarı saydam (noktalı, `cover`) çizilen şeyler hareket edince kenar yumuşatmasında kaybolur: otojirin pervaneleri bu yüzden gerçek kanatlarıyla da çizilir (`flyer.js` `oj.rs`, `oj.p`).
- "Yanına git" (`js/net/visit.js`): ilk iki ada gününde bir kez takım arkadaşının yanına geçer. Deneme `two26.mjs`; sunucu yenilenince herkesin geri gelmesi `two27.mjs`; 40 kişi yük denemesi `yuk.mjs`.
- Yeni oyuncu için ilk gün daha kolay (`ai.js` `first`): az kurt, ayı yok, yaban domuzu bir kez vurup kaçar. Kor Ocağında "Koy" 200 odun bırakır, ikinci basış kalanı da koyar. Yay iki türlü atar (sol tuşu basılı tutup bırak ya da sağ tuşla ger, sol tıkla).
- `lib/three.min.js` kırpılmış bir yapıdır (54 dışa aktarım). `THREE.SRGBColorSpace` gibi sabitler yoktur, `'srgb'` yaz. İki kişilik denemeler çizim yapmaz; yeni çizilen her şeye ayrıca resimle bak.
- Takıma işaret atma: `js/net/ping.js` (K, orta tık ya da "İleriyi göster" hareketi; söz `['q', pid, 'F', x, y, z, tür]`). Deneme `two23.mjs`.
- Tanımsız ad denetimi: `denemeler/denetim/bak.sh` (ESLint `no-undef`), `js/` değişince çalıştır.
- Bir parçadaki hata bütün oyunu dondurmaz: `G.part()` (`js/main.js`), `stumble()` (`js/core/util.js`). Denemelerde (`?test=1`) hatalar bilerek fırlatılır, `K.soft = true` gerçek oyundaki gibi davranır.
- Gün batımından sonra yer simsiyah kalıyordu: `world/weather.js` `uGlow` kalan ışığı verir. Ayarlar'da Parlaklık (`uGam`).

## Oyuncu başına ayrı kalanlar
Toplanan malzemeyle ve hikâye parçalarıyla ilgili görevler, keşfedilen yerler, deniz ağları.

## Kalanlar
1. Ana karakter (`RTC7d.fbx`): kaynağı bilinmiyor. Dosyada "Camille RTC" adı var. Kullanıcıya soruldu, yanıt yok. Lisansı uygun değilse serbest lisanslı bir karakterle değişecek (önce sor).
2. itch.io sayfası hazır: `korada-itch/` (kapak, 12 resim, Türkçe + İngilizce yazı, `REHBER.txt`), kullanıcıya gönderildi. Karakterin lisansı belli olana kadar sayfa taslak kalmalı. CrazyGames yalnız tarayıcı oyunu alır. Resim araçları `denemeler/resim/itch/`.
3. Tam Unity (C#) sürümü, aşağıda.

## Tam Unity sürümü (ara verildi)
- `korada-unity/`: Unity projesi (6000.7.1f1), adı artık Kamoda. Güncel oyunu kendi penceresinde açar, online da çalışır (sayfa `?pencere=1` ile açılınca `host` vardır). Paket: `sh korada-unity/guncelle.sh cikti.zip`.
- `korada-unity/Assets/Kamoda/Core`, `Engine`: C# temel, çizim, doku, ses (bitti), arayüz motoru (`Engine/Dom`, son hatalar düzeltiliyordu: tablolarda bir hata ve `display:none`dan dönen öğenin çocukları; yazı paketi `arayuz/jost.bytes`). Gerçek Unity'de hiç açılmadı.
- `ceviri/`: JS → C# çevirici (`run.sh`). Son sonuç 65 dosya, 0 derleme hatası; menü ve online eklenmeden önceydi, yeniden çalıştırılacak.
- `kosucu/`: C# oyununu Unity olmadan çalıştırır (`go.sh`). `WorldRoads.roads()` içinde duruyor: `patches.mjs`e `world/roads.js` için `[x / 10, z / 10, y / 10, 0]` düzeltmesi yazılacak.
- `golge/`: gölgelendirici çevirici ve deneme çizimi. `beam.js` değiştiği için `golge.py` yeniden çalıştırılacak. `Renderer.cs`: `IGpu`ya `void Size(int w, int h)` ve `setSize` içinde çağrısı; `Assets/csc.rsp` içine `-unsafe`; `Host.cs`e `lang`.
- `guncelle.sh` bu yarım klasörleri pakete koymaz.

## Kurallar
- Rust'ın adı, eşyaları, modelleri, sesleri kullanılmaz; kullanıcının gönderdiği rust-nomad, rust-scientist ve kapı dosyaları kopyalanmadı, kıyafetler ve kapılar özgün.
- Yalnız CC0 / CC BY ya da kendi işimiz; yazar ve lisans "Emeği geçenler"de yazar.
- Parola veya anahtar sohbette istenmez. Pull request yalnız istenirse açılır. İş dalı: `claude/modest-mccarthy-wzn941`.
- `js/` değişince: `ACORN=<acorn klasörü>/ node korada-dil/dil.mjs make`.
- Betiklerdeki yollar eski geçici klasörü gösterir (`/tmp/claude-0/s/501060920150/scratchpad`); başlarken oraya kopyala ya da yolları değiştir. three 0.188, acorn, playwright-core npm'den; indirilen modeller depoda yok.
