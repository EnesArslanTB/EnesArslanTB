# KAMODA

Birinci şahıs bir hayatta kalma oyunu. Windows ve Android uygulaması olarak oynanır: oyuncu adını ve şifresini girer, "Oyna" düğmesi onu ötekilerle aynı adaya götürür. (Klasörlerin adı `korada`, oyunun ilk adından kaldı.)

Bu klasör oyunun kendisidir. Uygulamalar `korada-uygulama/`, ortak adanın sunucusu `korada-sunucu/`, İngilizcesi `korada-dil/`, geliştirme notları `korada-atolye/DURUM.md` içindedir.

## Ne var?

Volkanik bir adada kaynak toplanır, üs kurulur, gece baskınlarına karşı savunulur; amaç eski deniz fenerini yeniden yakmaktır.

Haritada terk edilmiş araçların durduğu bir yol, tamir edilip sürülebilen dört kamyon ve basılıp ele geçirilebilen altı düşman üssü var. Kumsalın doğusundaki Takas Kampı'nda üç gezginle mal değiş tokuş edilir; orada silah çekilmez, düşmanlar da yaklaşmaz. Kıyılarda sekiz kürekli kayık bekler: onlarla balık ağlarına, denizde sürüklenen sandıklara ve kumsalın karşısındaki Martı Kayası'na gidilir. Tuzlada ve Funda Düzlüğünde birer bozuk otojir durur: onarılınca düz yerde hızlanıp kalkar, adanın üstünde uçar, el bombası bırakır; motoru sussa bile rotoruyla yavaşça iner. Üçüncü günden sonra Külcülerin silahlı zeplini Kül Gemisi adanın üstünde dolaşmaya başlar: silahlı oyuncuyu avlar, motorları vurulunca yanarak düşer ve enkazında üç sandık bırakır. Haritaya en çok beş işaret dikilir, pusulada da görünürler. Düzlüklerde yılkı atları otlar; beslenip alıştırılan at eyerlenir, dörtnala koşar, yüzer, heybesinde eşya taşır ve ıslıkla çağrılır. Kendi üssün saz, kütük, taş ve demirden kurulur; çekiçle bir üst malzemeye geçirilir.

## Çalıştırma

Geliştirirken tarayıcıda da açılır. Dosyalar doğrudan açılmaz, küçük bir yerel sunucu gerekir (tarayıcıda online yoktur, tek kişilik oyun açılır):

```bash
cd korada && python3 -m http.server 8080
```

Sonra tarayıcıda `http://localhost:8080` adresini aç. WebGL2 destekleyen güncel bir tarayıcı yeterlidir.

## Klasörler

- `js/` oyunun kodu (paketlenmemiş ES modülleri)
- `data/` modeller, hareketler ve dünya; `snd/` sesler. Buradaki `.png` dosyaları resim değil, küçültülmüş veri paketleridir; `js/core/pack.js` açar
- `tex/` dokular: `_a` dosyaları renk, `_n` dosyaları yüzey kabartısı, pürüz ve metal katmanları
- `ui/` ve `css/` arayüz
- `lib/` three.js'in oyunda kullanılan kısmı

## Kaynaklar

Kullanılan modellerin, dokuların ve seslerin sahipleri oyunun içindeki "Emeği geçenler" sayfasında yazar. Ana karakterin kaynağı yazılı değil. Öteki bütün modeller ticari kullanıma da açık (CC BY 4.0: sahibinin adı yazılır; CC0: serbest).
