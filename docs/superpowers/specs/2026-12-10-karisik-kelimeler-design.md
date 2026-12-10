# Karışık Kelimeler — Tasarım Belgesi

Fun Box'a beşinci oyun. Ana belge: `2026-12-08-fun-box-design.md`. Odalar, lobi, yeniden bağlanma ve görsel dil oradaki gibidir. Kurallar kullanıcının kararıdır; *(benim kararım)* yazan yerler öneridir ve kullanıcı itiraz etmemiştir.

## 1. Amaç

Arkadaş grubunun telefondan oynadığı hızlı bir kelime yarışı. Harfleri karışık bir kelime çıkar, herkes yazarak tahmin eder, ilk bilen turu kazanır. Eğlence iki yerden gelir: yarışın gerilimi ve sohbet akışında herkesin yanlış tahminlerini görmek.

## 2. Hedefler, hedef dışı ve anti-hedefler

**Hedefler**
- En az 2 oyuncu. Oda zaten en fazla 20 kişi alır. *(benim kararım)*
- Her turda bir kelime, 45 saniye. İlk doğru tahmin turu bitirir ve puanı yalnızca o kişi alır. *(kullanıcı)*
- Tahminler sohbet gibi bir akışta herkese görünür ("Ali → masa"). Doğru tahmin yeşil görünür ve akışta kalır. *(kullanıcı)*
- Tur bitince ekran bekler; sonraki kelimeye oda sahibi geçer. *(kullanıcı)*
- Yaklaşık 2500 yaygın, herkesin bildiği Türkçe kelime. *(kullanıcı)*
- Arayüz ve deneyim çok iyi olmalı; telefonda yazarak rahat oynanmalı. *(kullanıcı)*

**Hedef dışı**
- Harfleri oyuncunun kendi ekranında yeniden karıştırması. Herkes aynı sırayı görür. *(kullanıcı)*
- Tur dışında serbest sohbet. Akış yalnızca tahminlerden oluşur.
- Oyuncuların kendi kelimesini eklemesi, zorluk seçimi.

**Anti-hedefler**
- Doğru kelimenin tur bitmeden herhangi bir yoldan (ağ trafiği dahil) görünmesi. İpucu harfi de ancak zamanı gelince gönderilir.
- Aynı harflerden başka anlamlı bir kelime yazan oyuncunun "yanlış" sayılması. Bu, havuza böyle kelime almayarak önlenir (§6).
- Az bilinen, eski, teknik, argo ya da kaba kelimeler; çekimli haller ("evine", "geliyorum").
- Hızlı yazan birinin rastgele denemelerle yarışı bozması ya da akışı doldurması.

## 3. Kurulum

Oyun başlayınca ilk aşama kurulumdur. Ayarı yalnızca oda sahibi değiştirir; diğerleri ekranı canlı izler.

| Ayar | Seçenekler | Varsayılan |
|---|---|---|
| Kelime sayısı | 10 / 15 / 20 / 30 / 40 / 50 | 10 |

Süre ayar değildir: her tur 45 saniyedir. *(kullanıcı)* Oyuncular, başlatma anında odada bağlı olanlardır. Sonradan gelen ya da o anda bağlı olmayan kişi izler; tahmin yazamaz ama akışı görür. *(benim kararım, diğer oyunlarla aynı)*

## 4. Tur akışı

1. **Kelime açılır.** Karışık harfler büyük kutucuklarda görünür. Altında kelimenin uzunluğu kadar boş cevap kutucuğu vardır. 45 saniyelik geri sayım başlar. Herkes aynı karışık sırayı görür. *(kullanıcı)*
2. **İpucu.** 20 saniye kala ilk harf açılır: ilk cevap kutucuğu dolar ve karışık harflerden o harfin bir kopyası soluk görünür. En fazla bir harf açılır. *(kullanıcı; soluk gösterim benim kararım)*
3. **Tahmin.** Oyuncu yazıp gönderir. Her tahmin akışa "isim → tahmin" olarak düşer. Tahmin sayısı sınırsızdır, ama iki tahmin arasında 1 saniye beklenir. *(bekleme benim kararım)*
4. **Tur biter**, iki yoldan biriyle:
   - **Doğru tahmin:** Sunucuya ilk ulaşan doğru tahmin kazanır. Herkesin yazma alanı anında kapanır, doğru bilenin de. Akışta o satır yeşil olur: "Ali → kalem ✓ doğru bildi, +5". Ekranın ortasında büyük, hareketli bir "Ali doğru bildi! +5" bildirimi belirir ve yaklaşık 2 saniye sonra kaybolur. Telefon kısa titrer. *(kullanıcı; titreşim benim kararım)*
   - **Süre doldu:** Kimse puan almaz. Kelime açılır ("Kelime: kalem") ve akışa "Süre doldu" satırı düşer. *(kullanıcı)*
5. **Tur sonu.** Akış ekranda kalır, cevap kutucukları doğru kelimeyle dolar, küçük bir sıralama görünür. Ekran kendiliğinden geçmez. Oda sahibi "Sonraki kelime"ye basınca yeni kelime ve yeni 45 saniye başlar; akış temizlenir. Son kelimede düğmenin adı "Sonuçları gör" olur. *(kullanıcı)*
6. **Bitiş.** Kazanan(lar) ve sıralama gösterilir. Eşit puanlılar aynı sırayı paylaşır. Oda sahibi lobiye döndürür.

## 5. Puanlama

- Puan, doğru tahmin anında **boş kalan cevap kutucuğu** sayısıdır. *(kullanıcı)*
  - İpucundan önce: kelimenin harf sayısı. "kalem" → 5.
  - İpucundan sonra: harf sayısı − 1. "kalem" → 4.
- Kimse bilemezse kimse puan almaz.
- Puanı yalnızca ilk doğru tahmin eden alır.

## 6. Kelime havuzu

- Kelimeler `Data/karisik-kelimeler.tr.json` dosyasında tutulur. Açılışta veritabanına eklenir ya da güncellenir; dosyada artık olmayan kelimeler silinir (Kim Daha Muhtemel'deki son davranış gibi, bu oyun için ayrıca yazılır).
- **Kapsam:** Sözlükteki yalın haliyle isim ve sıfatlar. 4–9 harf. Yalnız Türkçe küçük harfler (`a–z` + `ç ğ ı ö ş ü`; `q w x` ve şapkalı harf yok). Boşluk, kesme işareti, özel isim, marka, kısaltma, argo ve kaba söz yok.
- **Uzunluk dengesi:** Kısa (4–5), orta (6–7) ve uzun (8–9) bantlar havuzda yaklaşık eşittir. *(benim kararım: puan uzunluğa bağlı olduğu için şansı azaltır)*
  - Her oyunda bantlar dönüşümlü gelir: oyunun başında üç bandın sırası karıştırılır (ör. uzun, kısa, orta) ve kelimeler bu sırayı tekrar ederek seçilir. Kelime sayısı 3'e bölünmüyorsa fazlalık, döngünün doğal devamıdır (10 kelimede ilk band 4, diğerleri 3'er). *(benim kararım)*
  - Bir bandın görülmemiş kelimesi biterse, o bant için de "en az ve en eski görülen" kuralı uygulanır; bant hiç boş kalmaz.
- **Kurallar çatışırsa öncelik** *(benim kararım)*: 1) yaygınlık, 2) "harfleri başka kelime oluşturmaz", 3) toplamın ~2500 olması, 4) bantların eşitliği. Yani uzun kelimelerde yaygın kelime azsa bantlar eşit olmaz; az bilinen kelime eklenmez. Yaygınlık sınırı ilk ~20 bindir, gerekirse en fazla ~30 bine genişletilir.
- **Nasıl seçilir** (kullanıcının onayladığı yol): Kelimeleri gündelik konulardan (ev, mutfak, yiyecek, doğa, hayvanlar, beden, giyim, meslekler, şehir, ulaşım, okul, spor, müzik, zaman, duygular, renkler ve sıfatlar…) ben yazarım. Sonra bir denetim betiği her kelimeyi iki listeye karşı sınar:
  - **Yaygınlık:** Açık bir Türkçe sıklık listesinde ilk ~20 binde değilse elenir.
  - **Başka kelime:** Harfleri, geniş bir Türkçe kelime listesinde (TDK madde başları ve sıklık listesi) başka bir kelime oluşturuyorsa elenir.

  Bu listeler yalnızca denetim aracıdır, projeye girmez. Siteye sadece bizim kelime listemiz konur.
- **Depodaki otomatik testler:** en az 2200 kelime; 4–9 harf; izinli harfler; tekrar yok; her bantta en az 500 kelime (50 kelimelik oyunlar arasında tekrarı azaltmaya yeter); havuz içinde birbirinin harflerinden oluşan iki kelime yok; yasaklı kök listesi.
- **Tekrar etmeme:** Aynı oyunda kelime tekrar etmez. Oyunlar arasında, oyunculardan hiçbirinin görmediği kelimeler önce gelir; hepsi görüldüyse en az ve en eski görülenler gelir. Kelime, turu açıldığında yalnız o oyunun oyuncuları için "görüldü" sayılır; izleyiciler sayılmaz. Kendi tablolarıyla yazılır (§10).
- **Karıştırma:** Sunucu yapar. Karışık sıra kelimenin kendisiyle aynı olamaz. *(benim kararım)*

## 7. Tahminlerin denetimi

- Karşılaştırma Türkçe kurallarıyla yapılır: büyük/küçük harf farkı yok ("İ"↔"i", "I"↔"ı"), baştaki ve sondaki boşluk yok sayılır.
- Tahmin en fazla 20 karakter olur. Boş tahmin gönderilmez.
- Bekleme süresi dolmadan gelen tahmin reddedilir ve akışa düşmez.
- Tur bitince ya da süre dolunca gelen tahmin reddedilir ("Tur bitti.").
- İzleyiciler tahmin gönderemez.
- Akış, turdaki tahminleri gönderiliş sırasıyla tutar. Bir turda en fazla 100 satır gösterilir; fazlası en eskiden düşer. *(benim kararım)*

## 8. Bağlantı

- Kopan oyuncu oyundan düşmez; döndüğünde turun akışını ve durumunu görür.
- Oda sahibi koparsa ana belgedeki genel kural geçerlidir (sahiplik devri).
- Tur, kimse bağlı olmasa da süre dolunca kapanır.

## 9. Ekranlar ve arayüz

Ekranlar: Kurulum, Tur (oynarken), Tur sonu, Bitiş.
- **Tur ekranı, yukarıdan aşağı:**
  - Üstte sabit bir kart: kelime numarası ("Kelime 3/10"), geri sayım, karışık harf kutucukları ve altında cevap kutucukları. Son 10 saniyede geri sayım renk değiştirir.
  - Ortada kayan akış: her satırda küçük avatar, isim ve tahmin. Yeni satır altta belirir ve akış en alta kayar. Oyuncunun kendi tahminleri hafifçe ayrışır.
  - Altta sabit giriş alanı ve "Gönder". Enter da gönderir. Gönderince alan temizlenir, klavye açık kalır. Bekleme süresinde düğme kısa bir dolum gösterir.
- **Telefonda klavye:** Klavye açılınca üst kart ve giriş alanı görünür kalır, akış aradaki alanda kayar. Otomatik düzeltme ve otomatik büyük harf kapalıdır.
- **Doğru bildi bildirimi:** Ekranın ortasında büyük yazı, hafif büyüyerek gelip sönerek gider. Hareket azaltma ayarı açıksa yalnız belirip kaybolur.
- **Tur sonu:** Cevap kutucukları doğru kelimeyle dolar. Akış yerinde kalır. Kısa sıralama ve oda sahibinin altta sabit "Sonraki kelime" düğmesi görünür.
- Oyun sırasında ekran kapanmaz (`useWakeLock`).
- Görsel dil ana belgedeki gibidir: ahşap zemin, kart, mobil öncelik. Harf kutucukları masa oyunu taşı hissi verir.

## 10. Bağımsızlık

Her oyun birbirinden bağımsızdır. *(kullanıcı)*
- Kodu yalnızca kendi klasörlerindedir: `api/FunBox.Api/Games/KarisikKelimeler/` ve `web/src/games/karisik-kelimeler/`.
- Tabu, Tombala, İsim Şehir ya da Kim Daha Muhtemel klasörlerinden hiçbir şey kullanmaz; onlar da bunu kullanmaz. "… gibi" geçen yerler fikrin bu oyun için ayrıca yazılmasıdır.
- Kelime tablosu ve "görülen kelime" tablosu yeni tablolardır, yeni bir migration ile eklenir.
- Kullanılabilecek ortak parçalar platformdur: oda ve hub, `IGameModule`/`IGameSession`, tick servisi, `GameView`, lobideki oyun listesi, `web/src/games/useWakeLock.ts`, `useCountdown`, `useGameAction`, `ui/` bileşenleri.
- Değişen ortak dosyalar yalnızca: `Program.cs` (modül kaydı ve seed), `AppDbContext` ve migration, `FunBox.Api.csproj` (veri dosyası), `Room.tsx` ve testi (oyun listesi).

## 11. Yaklaşımlar

- **Kim puan alır?** Bilen herkes, ilk bilen bonuslu ya da yalnızca ilk bilen. Kullanıcı yalnızca ilk bileni seçti: ilk doğru tahmin turu bitirir. *(seçilen)*
- **Kelime kaynağı:** Hazır sıklık listesinin başını temizlemek gerçek kullanıma yakın ama çekimli haller, isimler ve argo yüzünden kirli. Kelimeleri yazıp sıklık ve sözlük listeleriyle denetlemek daha temiz. *(seçilen)*
- **Karıştırma:** Oyuncunun kendi ekranında karıştırması kelimeyi görmeyi kolaylaştırırdı. Kullanıcı herkesin aynı sırayı görmesini istedi. *(seçilen)*

## 12. Yapıcıya bırakılanlar

İşlem ve görünüm adları, akış satırının tam görünümü, animasyon ayrıntıları, testlerin yapısı (`MuhtemelTable` benzeri bir yardımcı önerilir), denetim betiğinin hangi açık listeleri kullanacağı.
