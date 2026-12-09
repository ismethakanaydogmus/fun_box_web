# Kim Daha Muhtemel — Tasarım Belgesi

Fun Box'a dördüncü oyun. Ana belge: `2026-12-08-fun-box-design.md`. Odalar, lobi, yeniden bağlanma ve görsel dil oradaki gibidir. Masadaki oyunun tek bir resmî kural kitabı yoktur: kart okunur, herkes üçe kadar sayıp en uygun kişiyi işaret eder. Aşağıdaki farklar kullanıcının kararıdır.

## 1. Amaç

Arkadaş grubunun telefondan "Kim … ihtimali en yüksek?" oynaması. Eğlence, sonuç anında doğar: kim en çok seçildi ve kim kimi seçti. Puan iki şeyi birlikte ödüllendirir: grubu iyi tanımak ve grubun gözünde o kişi olmak.

## 2. Hedefler, hedef dışı ve anti-hedefler

**Hedefler**
- En az 3 oyuncu, üst sınır yok. Oda zaten en fazla 20 kişi alır. *(öneri, onaylandı)*
- Her turda bir soru gelir, herkes geri sayım içinde bir kişiye oy verir. Süre bitince sonuç açılır: önce oy alan kişiler, altında kimin kime oy verdiği. *(kullanıcı)*
- Puanlama hem en çok seçilene hem de çoğunluğu tahmin edenlere puan verir. *(kullanıcı)*
- Kendine oy verilebilir, ama bu yolla puan toplanamaz. *(kullanıcı; mekanizma §5'te)*
- 1000 özgün Türkçe soru. Sorular arkadaş ortamına uygun ve mantıklı olmalı. *(kullanıcı)*
- Arayüz sade ve güzel olmalı, telefonda tek elle oynanabilmeli. *(kullanıcı)*

**Hedef dışı**
- Alkollü oyun kuralları ve +18 soru paketi.
- Oyuncuların kendi sorusunu yazması.
- Gizli oylama modu. Kimin kimi seçtiği her zaman açılır.

**Anti-hedefler**
- Sonuç açılmadan önce kimin kime oy verdiğinin herhangi bir yoldan görünmesi (ağ trafiği dahil).
- Kendine oy vererek puan kazanılabilmesi.
- Saçma, kırıcı, aşağılayıcı, aynı kalıbı tekrarlayan ya da "sayı tamamlansın diye yazılmış" sorular.
- Aynı grubun art arda oyunlarda aynı soruları görmesi.

## 3. Kurulum

Oyun başlayınca ilk aşama kurulumdur. Ayarları yalnızca oda sahibi değiştirir; diğerleri ekranı canlı izler.

| Ayar | Seçenekler | Varsayılan |
|---|---|---|
| Soru sayısı | 10 / 15 / 20 | 10 |
| Oylama süresi | 10 / 15 / 20 sn | 10 sn |

Oyuncular, başlatma anında odada bağlı olanlardır. Sonradan gelen ya da o anda bağlı olmayan kişi oyunu izler. Bu, İsim Şehir'deki kuralla aynıdır. *(benim kararım)*

## 4. Tur akışı

1. **Soru:** Ekranda büyük harflerle soru ve geri sayım görünür. Altında oyuncuların listesi vardır; oyuncu kendisi de bu listededir ve "Sen" olarak işaretlidir.
2. **Oylama:** Bir isme dokunmak oy verir. Süre bitene kadar oy değiştirilebilir. Kimin oy verdiği görünür ("5/7 oy verdi"), kime verdiği görünmez. Sunucu oyları sonuç açılana kadar kimseye göndermez. *(benim kararım)*
3. **Sonuç:** Süre biter ya da bağlı tüm oyuncular oy verir. Bu durumda tur kilitlenir; geç gelen oy yok sayılır.
   - **Üst bölüm:** Başkalarından oy alan kişiler, oy sayısına göre çubuklarla sıralanır. En çok seçilen(ler) öne çıkar.
   - **Alt bölüm:** "Kim kime" listesi. Her satırda bir oyuncu, verdiği oy ve kazandığı puan (+2, +1) yer alır. Kendine oy verenler "kendine" diye işaretlenir. Oy vermeyenler "oy vermedi" diye görünür.
   - Genel sıralama küçük bir özet olarak sonuç ekranında görünür.
   - Sonuç ekranı kendiliğinden geçmez; süre sınırı yoktur. Herkes sonucu görüp konuşurken ekran bekler. Bir sonraki soruya yalnızca oda sahibi "Sonraki soru" düğmesine basarak geçer. Son soruda bu düğmenin adı "Sonuçları gör" olur. *(kullanıcı)*
4. **Bitiş:** Son sorudan sonra sıralama ve kazanan gösterilir. Eşitlikte birden çok kazanan olur. Ek olarak oyun boyunca en çok seçilen kişi "Oyunun en muhtemeli" olarak gösterilir. *(benim kararım)* Oda sahibi lobiye döndürür.

## 5. Puanlama

- **En çok seçilen:** Başkalarından en çok oyu alan kişi **+2** puan alır. Eşitlikte en çok oyu alanların hepsi +2 alır. *(kullanıcı: ikisi birlikte; değerler benim kararım)*
- **Doğru tahmin:** En çok seçilenlerden birine oy veren herkes **+1** puan alır.
- **Kendine oy (açığın kapatılması):** Kendine verilen oy, "en çok seçilen" sayımına **girmez**. Bu yüzden kendine oy vermek kimseyi en çok seçilen yapamaz.
  - Yine de tahmin olarak sayılır: başkaları da seni en çok seçtiyse, kendine oy verdiğin için +1 alırsın. Bu meşru bir tahmindir; bu durumda +2'yi zaten başkalarının oylarıyla kazanmışsındır.
  - Kendine oy, sonuçta herkese açık görünür.
  - Üst bölümdeki çubuklar yalnızca başkalarından gelen oyları sayar.
- Hiç kimse başkasından oy almadıysa (herkes kendine verdi ya da kimse oy vermedi), o turda puan verilmez.
- Oy vermeyen kişi o turda puan almaz. Başkaları ona oy verdiyse en çok seçilen olarak +2 alabilir.

**Örnek (5 kişi):** Ali → Can, Berk → Can, Can → Can, Deniz → Ali, Ece → Berk.
- Başkalarından gelen oylar: Can 2, Ali 1, Berk 1. En çok seçilen Can; Can +2.
- Ali, Berk ve Can (kendine oy, doğru tahmin) +1 alır. Deniz ve Ece 0 alır.

## 6. Sorular

- Sorular `Data/kim-daha-muhtemel.tr.json` dosyasında `{ "category": "...", "text": "..." }` biçiminde tutulur. Açılışta Tabu kartları gibi veritabanına eklenir ya da güncellenir.
- **Tekrar etmeme:** Aynı oyunda soru tekrar etmez. Oyunlar arasında da, oyunculardan hiçbirinin görmediği sorular önce gelir; hepsi görüldüyse en az ve en eski görülenler gelir. Fikir Tabu'daki "görülen kart" kaydıyla aynıdır, ama bu oyunun kendi tablolarıyla ayrıca yazılır (§10).
- **Soru biçimi:** Her soru tam bir cümledir ve "Kim" ile başlar, örneğin "Kim tatile gidip pasaportunu otelde unutur?". Soru, gündelik ve tanıdık bir durumu anlatır; okuyan birinin aklına hemen bir arkadaşı gelmelidir. Soruların çoğu bir kusuru değil, bir alışkanlığı, karakter özelliğini ya da komik bir olasılığı yoklar. Olumlu sorular da vardır, örneğin "Kim gece 3'te arasan açar?".
- **Konular** (yaklaşık eşit dağılım): arkadaşlık ve grup, tatil ve seyahat, okul ve iş, para ve alışveriş, yemek ve mutfak, teknoloji ve sosyal medya, aşk ve ilişkiler, alışkanlıklar ve ev hâli, gelecek ve hayaller, küçük felaketler ve sakarlıklar, cesaret ve macera, eğlence ve hobiler.
- **Kalite kapısı:** Tüm sorular yazıldıktan sonra tek tek okunur.
  - Anlamca aynı olanlar, aynı kalıbı tekrar edenler, zorlama ya da saçma olanlar, kırıcı olanlar (dış görünüş, kilo, din, etnik köken, hastalık) ve +18 olanlar elenir.
  - Elenenlerin yerine yenileri yazılır.
  - Otomatik denetim yapılır: birebir aynı ya da çok benzer metin olmaması, en fazla 90 karakter, "Kim" ile başlayıp "?" ile bitmesi.

## 7. Bağlantı

- Kopan oyuncu oyundan düşmez. Oylamada beklenmez; erken açılış yalnızca bağlı oyuncuların oy vermesine bakar. Dönünce kaldığı yerden devam eder; o anki oyu korunur.
- Oda sahibi koparsa ana belgedeki genel kural geçerlidir (sahiplik devri).
- Oylama sırasında bağlı oyuncu sayısı 0'a düşerse süre dolunca sonuç yine açılır.

## 8. Ekranlar ve arayüz

Ekranlar: Kurulum, Soru ve oylama, Sonuç, Bitiş.
- **Sade düzen:** Ekranın üst yarısında soru kartı vardır: büyük ve okunaklı yazı, altında ince bir geri sayım çubuğu. Alt yarıda iki sütunlu, büyük dokunma alanlı oyuncu düğmeleri bulunur; seçilen dolu görünür.
- Son 3 saniyede geri sayım çubuğu renk değiştirir. Oy verildiğinde kısa bir titreşim olur.
- Oyun sırasında ekran kapanmaz (`useWakeLock`, İsim Şehir'deki gibi).
- Sonuç ekranı kaydırılarak okunur. Üstte en çok seçilenin adı büyük yazılır, altında çubuklar ve "kim kime" listesi vardır. Oda sahibinin "Sonraki soru" düğmesi altta sabittir.
- Görsel dil ana belgedeki gibidir: ahşap zemin, kart, mobil öncelik.

## 9. Yaklaşımlar

- **Oy sırasında oy sayıları canlı görünsün mü?** Masada herkes aynı anda işaret ettiği için oylar gizli kalmalı. Canlı sayılar, son saniyede kalabalığa uymayı ödüllendirir ve tahmin puanını anlamsızlaştırır. Bu yüzden yalnızca "kaç kişi oy verdi" görünür. *(seçilen)*
- **Kendine oy:** Yasaklamak masadaki hissi bozuyordu. Serbest bırakıp saymak ise açık yaratıyordu. Kendine oyun açık görünmesi ama "en çok seçilen" sayımına girmemesi, ikisini de çözüyor. *(seçilen, kullanıcının "verilebilsin ama açık kullanılamasın" isteğine göre)*
- **Soru kaynağı:** Sorular istemcide sabit bir listede de tutulabilirdi. Ama oyunlar arası tekrar etmeme ve cevapların gizliliği için sunucu ve veritabanı gerekiyor. Tabu'daki fikir bu oyun için ayrıca yazılır. *(seçilen)*

## 10. Bağımsızlık

Her oyun birbirinden bağımsızdır. *(kullanıcı)*
- Kim Daha Muhtemel'in kodu yalnızca kendi klasörlerinde durur: `api/FunBox.Api/Games/KimDahaMuhtemel/` ve `web/src/games/kim-daha-muhtemel/`.
- Bu kod Tabu, Tombala ya da İsim Şehir klasörlerinden hiçbir şey kullanmaz. Diğer oyunlar da bu oyunun kodunu kullanmaz.
- Soru tablosu ile "görülen soru" tablosu ayrı tablolardır, yeni bir migration ile eklenir. Tabu tablolarına dokunulmaz.
- "Tabu'daki gibi" geçen yerler aynı fikrin bu oyun için ayrıca yazılması demektir; ortak kod değildir.
- Kullanılabilecek tek ortak parçalar platformun kendisidir: oda ve hub, `IGameModule`/`IGameSession`, tick servisi, `GameView` ve lobideki oyun listesi, `web/src/games/useWakeLock.ts`.
- Bu oyunu eklerken diğer oyunların dosyaları değişmez. Değişen ortak dosyalar yalnızca şunlardır: `Program.cs`'te modül kaydı ve seed çağrısı, `AppDbContext` ile migration, `Room.tsx`'te oyun listesi kaydı.

## 11. Yapıcıya bırakılanlar

İşlem ve görünüm adları, çubuk ve liste ayrıntıları, testlerin yapısı. Testler için İsim Şehir'deki `IsimSehirTable` benzeri bir yardımcı önerilir. Soruların konu başına tam dağılımı da yapıcıya kalır.
