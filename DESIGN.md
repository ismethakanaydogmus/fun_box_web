---
name: Fun Box — Oyun Masası
colors:
  paper: "#f4ecdc"      # masa örtüsü / sayfa zemini
  paper-dot: "#e6dbc4"  # zemin nokta dokusu
  card: "#fffaf0"       # karton yüzeyi (kartlar, girdiler)
  ink: "#2a2118"        # metin, çizgiler, sert gölge
  ink-soft: "#6b5d4f"   # ikincil metin
  brick: "#b8432f"      # tuğla kırmızısı: tehlike, Tabu, vurgu
  felt: "#1f5c45"       # masa yeşili: birincil eylem, onay, çevrimiçi
  mustard: "#d9a441"    # hardal: sahip rozeti, bekleyen durumlar
typography:
  display: "Fraunces Variable (opsz 9–144, wght 600–800)"
  body: "Inter Variable (400, 600)"
  scale: [13, 16, 20, 25, 31, 39, 49]   # 1.25 oranı, px
radius: { piece: 12, button: 10, pill: 999 }
shadow:
  piece: "4px 4px 0 #2a2118"
  pressed: "1px 1px 0 #2a2118"
spacing: [4, 8, 12, 16, 24, 32, 48]
touch-target: 48
motion: { quick: 120ms, base: 200ms, easing: "cubic-bezier(.2,.8,.2,1)" }
---

# Fun Box tasarım dili: Oyun Masası

Fun Box, arkadaşların telefonlarıyla etrafına toplandığı bir **oyun masası**. Arayüz dijital bir uygulama gibi değil, masaya serilmiş kutu oyunu parçaları gibi hissettirir: kâğıt zemin, kalın mürekkep çizgili karton parçalar, yere basan sert gölgeler.

## İlkeler

1. **Her etkileşimli öğe bir oyun parçasıdır.** Butonlar ve kartlar 2px mürekkep kenarlı, `piece` gölgeli karton parçalardır. Basıldığında parça masaya "oturur": `translate(3px,3px)` ve `pressed` gölge. Yumuşak bulanık gölge kullanılmaz.
2. **Cesaret tek yerde.** Her ekranda tek bir öğe sahneye çıkar: ana sayfada "Oda oluştur", lobide oda kodu bileti, oyunda kart. Gerisi sakin kalır.
3. **Renk anlam taşır.** Yeşil (`felt`) ilerlemek, onaylamak ve çevrimiçi demektir. Kırmızı (`brick`) durdurmak, Tabu ve tehlike demektir. Hardal (`mustard`) sahip ve bekleyen demektir. Süs için renk kullanılmaz.
4. **Yazı kişiliği taşır.** Başlıklar Fraunces ile, sıkı satır aralığında ve büyük boyda yazılır. Gövde metni Inter ile yazılır. Büyük harfle yazılmış etiket ve göz başlığı (eyebrow) kullanılmaz; cümle düzeni geçerlidir.
5. **Telefonda başparmak.** Dokunma alanı en az 48px olur, birincil eylemler ekranın alt yarısındadır, içerik tek sütundur ve en geniş hâli 28rem'dir.
6. **Hareket yalnızca cevap verir.** Basma, açılma ve onay hareketleri kısa sürer (120–200ms). Sayfa açılışında tek bir giriş anı olur. `prefers-reduced-motion` açıksa tüm hareketler kapanır.

## Bileşenler

- **Buton:** `primary` (felt zemin, krem yazı), `danger` (brick), `plain` (card zemin). Hepsi parça gölgeli, 48px yüksekliğinde, 10px yarıçaplıdır.
- **Kart:** card zemin, 2px ink kenar, 12px yarıçap, parça gölgesi.
- **Girdi:** card zemin, 2px ink kenar, odakta 3px felt halka. Hata mesajı girdinin altında brick renginde, ne yapılacağını söyler.
- **Avatar:** daire, 2px ink kenar. Fotoğraf yoksa baş harf, `Tag`'den seçilen sabit palet rengi (felt, brick, mustard, mürdüm `#6d3b5e`, deniz `#2d5f7a`, zeytin `#5f6b2d`).
- **Oda kodu bileti:** delikli kenarlı tombala bileti görünümü, Fraunces rakamlar, 4+4 gruplama (`4821 3907`).

## Metin

Sade Türkçe, cümle düzeni, edilgen yapı yok. Buton ne yapacağını söyler ("Oda oluştur", "Katıl", "Davet et"). Hata mesajları özür dilemez, sorunu ve çözümü söyler ("Bu kullanıcı adı alınmış").
