# İsim Şehir — Tasarım Belgesi

Fun Box'a üçüncü oyun. Ana belge: `2026-12-08-fun-box-design.md` (odalar, lobi, yeniden bağlanma, görsel dil oradaki gibi). Kaynak kurallar: kullanıcının gönderdiği "İsim Şehir Oyunu" PDF'i; aşağıdaki farklar kullanıcının kararıdır.

## 1. Amaç

Arkadaş grubunun telefondan, kâğıt-kalemsiz İsim Şehir oynaması. Puanlama oyuncunun kendi dürüstlüğüne kalır: herkes kendi cevaplarını puanlar, verdiği puanlar herkese açıktır. Sunucu kelimelerin doğruluğuna karar vermez.

## 2. Hedefler / Hedef dışı / Anti-hedefler

**Hedefler**
- En az 2 oyuncu; üst sınır yok (oda zaten en fazla 20 kişi). *(kullanıcı)*
- Tur: harf → yazma → cevaplar açılır → herkes kendini puanlar → tur sonucu. Turlar bitince toplam puanla kazanan. *(kullanıcı)*
- Puan butonları her cevabın yanında: **10** (yalnızca ben yazdım), **5** (başkası da yazdı), **0** (boş / kategoriye uymuyor). *(kullanıcı)*
- Kendine verilen puanlar herkese görünür. *(kullanıcı)*
- Tur bitişi: süre üst sınırdır; biri **Bitti!** derse herkese 10 sn son geri sayım. *(kullanıcı)*

**Hedef dışı**
- Kelime sözlüğü / otomatik doğruluk kontrolü (yalnızca harf kontrolü var, bkz. §5).
- Başkasının puanına itiraz/oylama.

**Anti-hedefler**
- Yazma bitmeden başka oyuncuların cevaplarının **herhangi bir yoldan** (ağ trafiği dahil) görünmesi.
- Kilitlenen bir turda cevabın değiştirilebilmesi; puanlama bitmiş bir turda puanın değiştirilebilmesi.
- Bağlantısı kopan oyuncunun yazdıklarının kaybolması.

## 3. Kurulum (oyun başlayınca ilk aşama, yalnızca oda sahibi değiştirir)

| Ayar | Seçenekler | Varsayılan |
|---|---|---|
| Kategoriler | İsim, Şehir, Ülke, Hayvan, Bitki, Eşya, Meslek, Ünlü, Yemek, Marka — en az 3 | İsim, Şehir, Ülke, Hayvan, Bitki, Eşya |
| Tur sayısı | 5 / 10 | 5 |
| Yazma süresi | 60 / 90 / 120 sn | 90 sn |
| Zor harfler | J, V (ayrı ayrı açılıp kapatılabilir) | kapalı (çıkmaz) |

Diğerleri kurulum ekranını canlı görür. Oda sahibi "Başlat"a basar. Oyuncular: başlatma anında odada olanlar; sonradan gelen izler (ana belge §8). *(öneri, kullanıcı onayladı)*

## 4. Tur akışı

1. **Harf:** 29 harflik Türk alfabesinden rastgele; Ğ hiç çıkmaz, kapalı zor harfler çıkmaz, aynı oyunda tekrar etmez. *(öneri, onaylandı)*
2. **Yazma:** Her oyuncu kategorilere yazar. Yazılanlar sunucuya yazarken gönderilir (kısa gecikmeyle), böylece bağlantı koparsa kaybolmaz; dönen oyuncu kaldığı yerden devam eder. Başkalarının cevapları bu aşamada sunucudan kimseye gönderilmez; yalnızca "kaç kategori dolu" sayısı görünür. *(benim kararım)*
3. **Bitti!:** Tüm kategorileri harfe uygun dolu olan oyuncu "Bitti!"e basabilir. Herkese 10 sn son geri sayım başlar (kalan süre 10 sn'den azsa o geçerli). Süre veya geri sayım bitince tur kilitlenir; sunucu o anki cevapları alır, sonradan gelen yazımı yok sayar. *(kullanıcı)*
4. **Puanlama:** Cevaplar açılır, kategori kategori, her oyuncunun cevabı ve verdiği puan yan yana.
   - Boş ya da seçilen harfle başlamayan cevap otomatik **0**, butonu yok.
   - Aynı kategoride birden çok kişinin yazdığı aynı kelime işaretli görünür ("2 kişi yazdı"). Puanı yine oyuncu verir.
   - Oyuncu yalnızca kendi cevaplarını puanlar; tümünü puanlayınca "Puanlamayı bitir"e basar, ondan sonra değiştiremez.
   - Bağlı tüm oyuncular bitirince ya da 60 sn dolunca puanlama kapanır; puanlanmamış cevap 0 sayılır. *(öneri, onaylandı)*
5. **Tur sonucu:** Tur puanları ve genel sıralama. Oda sahibi "Sonraki tur"a basar. *(benim kararım — herkes sonuca bakıp konuşabilsin)*
6. Son turdan sonra **bitiş ekranı**: sıralama, kazanan. Eşitlikte birden çok kazanan ilan edilir (PDF'teki ek tur yok). *(benim kararım)* Oda sahibi lobiye döndürür.

## 5. Cevap kuralları

- Cevap baştaki/sondaki boşluklar kırpılıp tekrarlı boşluklar teke indirilerek saklanır; en fazla 30 karakter.
- **Harf kontrolü:** Türkçe kurallarla ilk harf seçilen harf olmalı (İ/I, Ç/C, Ş/S, Ö/O, Ü/U ayrı; büyük/küçük fark etmez). Arayüz uymayan cevabı yazarken işaretler.
- **Aynı kelime:** karşılaştırma Türkçe küçük harfe çevrilmiş, boşlukları normalleştirilmiş hâlde ve aynı kategoride yapılır.
- Aynı kelimeyi farklı kategorilere yazmak engellenmez; puanlamada oyuncunun vicdanına kalır.

## 6. Bağlantı

- Kopan oyuncu oyundan düşmez; yazdıkları sunucuda durur. Puanlamada beklenmez (yalnızca bağlı oyuncular beklenir; 60 sn sınırı zaten var).
- Oda sahibi koparsa ana belgedeki genel kural geçerli (sahiplik devri).

## 7. Ekranlar

Kurulum · Yazma (harf büyük, sayaç, kategori alanları, Bitti! butonu, diğerlerinin dolu sayısı) · Puanlama (kategori kartları; kendi satırında 10/5/0, diğerlerinde verilen puan) · Tur sonucu · Bitiş. Görsel dil ana belgedeki gibi (ahşap zemin, mobil öncelikli, büyük dokunma alanları).

## 8. Yapıcıya bırakılanlar

Yazarken gönderme gecikmesi, görünüm/işlem adları, ekran düzeni ayrıntıları, testlerin yapısı (Tabu'daki `TabuTable` benzeri bir tablo yardımcısı önerilir).
