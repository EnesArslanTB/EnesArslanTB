# Korada

Tarayıcıda çalışan, birinci şahıs bir hayatta kalma oyunu. Volkanik bir adada kaynak toplanır, üs kurulur, gece baskınlarına karşı savunulur; amaç eski deniz fenerini yeniden yakmaktır.

## Çalıştırma

Dosyalar doğrudan açılmaz, küçük bir yerel sunucu gerekir:

```bash
cd korada && python3 -m http.server 8080
```

Sonra tarayıcıda `http://localhost:8080` adresini aç. WebGL2 destekleyen güncel bir tarayıcı yeterlidir.

## Klasörler

- `js/` oyunun kodu (paketlenmemiş ES modülleri)
- `data/` modeller, hareketler ve dünya
- `tex/` dokular, `snd/` sesler, `ui/` ve `css/` arayüz
- `lib/` three.js

## Kaynaklar

Kullanılan modellerin, dokuların ve seslerin sahipleri oyunun içindeki "Emeği geçenler" sayfasında yazar. Ana karakter, kurt, ayı, geyik ve iki ağaç modeli oyunun sahibi tarafından verildi; bunların lisansları ayrıca kontrol edilmelidir.
