# Son Kart — Tasarım

Fun Box'a eklenecek yedinci oyun. Renk ve sayı eşleştirerek elindeki kartları ilk bitirmeye çalıştığın, kendi renkli destesiyle oynanan özgün bir kart oyunu.

## 1. Amaç ve neden

- Kullanıcı arkadaş grubuyla, masada kart oynuyormuş hissini veren bir "elini bitir" oyunu istiyor. *(kullanıcı)*
- Kullanıcının ilk isteği UNO'nun birebir kopyasıydı. Bu yapılmıyor: oyun aynı türde ama adı, destesi, kart görünümü ve kuralların bir kısmı bize ait. Kullanıcı bu yolu seçti. *(kullanıcı)*
- Kart atmak için süre 45 saniye. *(kullanıcı)*
- Geri kalan her şey bana bırakıldı. *(kullanıcı)* Aşağıda "benim kararım" denmeyen yer kalmadı sayılır; hepsi benim kararım.

**Hedefler**
- Telefonda tek elle rahat oynanır: elindeki kartlar altta, masa ortada, rakipler üstte.
- Gerçek masa hissi: sıranın kimde olduğu, kimin kaç kartı kaldığı, ortaya atılan kart, "Son kart!" diye bağırmak ve unutanı yakalamak.
- Sunucu her şeyi bilir ve denetler; kimse başkasının elini göremez.

**Hedef dışı**
- UNO adı, logosu, kart görünümü ya da destesinin birebir aynısı.
- Bilgisayar oyuncusu (bot).
- Sohbet.

**Anti-hedefler**
- Bir oyuncunun elinin herhangi bir yoldan (ağ trafiği dahil) başkasına görünmesi. Çekme destesinin sırası da gizlidir.
- Bağlantısı kopan ya da telefonu bırakan bir oyuncunun oyunu kilitlemesi.
- Kuralı bilmeyen birinin ne yapacağını anlayamaması: oynanabilir kartlar belli olur, oynanamayanlar soluk görünür.

## 2. Deste (104 kart)

Dört renk, sitenin paletinden:

| Renk | Ad | Ton |
|---|---|---|
| Kırmızı | Kiremit | `brick` |
| Sarı | Hardal | `mustard` |
| Yeşil | Çuha | `felt` |
| Mor | Mürdüm | `plum` |

Her renkte 24 kart:
- 1–9 arası sayılar, her sayıdan iki tane (18). Sıfır yok.
- **Atla** ×2: sıradaki oyuncu sırasını kaybeder.
- **Dön** ×2: oyunun yönü tersine döner.
- **+2** ×2: sıradaki oyuncu 2 kart çeker ve sırasını kaybeder (üst üste koyma için §5).

Renksiz 8 kart:
- **Renk** ×4: atan, oyunun devam edeceği rengi seçer.
- **+4 Renk** ×4: atan rengi seçer; sıradaki oyuncu 4 kart çeker ve sırasını kaybeder. Her zaman atılabilir: kısıt da itiraz da yok.

Toplam 4 × 24 + 8 = 104.

## 3. Kurulum

- Oyuncular, başlatma anında odada bağlı olanlardır; en az 2, en fazla 10 kişi. 10'dan fazla bağlı kişi varsa oda sahibinin seçtiği 10 kişi oynar, gerisi izler. Sonradan gelen, oyun bitene kadar izler; yeni ellerde de dağıtıma katılmaz. Oturma düzeni oyun boyunca değişmez.
- Ayarı yalnızca oda sahibi değiştirir; diğerleri canlı izler.

| Ayar | Seçenekler | Varsayılan |
|---|---|---|
| Oyun sonu | Tek el / 200 puan / 300 puan / 500 puan | 300 puan |
| Üst üste koyma | Açık / Kapalı | Açık |
| Oyuncular (10'dan fazla bağlı kişi varsa) | Oda sahibi 10 kişi seçer | İlk bağlanan 10 kişi |

- Her ele başlarken deste karıştırılır, herkese 7 kart dağıtılır, kalan kart çekme destesi olur ve en üstteki kart ortaya açılır.
  - Açılan kart **Renk** ya da **+4 Renk** ise desteye geri karıştırılır ve yeni kart açılır.
  - **Atla**, **Dön** ya da **+2** açılırsa etkisi ilk oyuncuya uygulanır, sanki dağıtıcı atmış gibi:
    - Atla: ilk oyuncu atlanır, sıradaki başlar.
    - Dön: yön ters döner, ilk oyuncu yine başlar.
    - +2: ilk oyuncu 2 kart çeker ya da (ayar açıksa) üst üste koyar.
- İlk elde başlayan oyuncu rastgele seçilir. Sonraki ellerde, bir önceki eli başlatanın solundaki oyuncu başlar. Yön başta saat yönündedir; oturma sırası, başlatma anındaki oda sırasıdır.

## 4. Sıra

Sıra kimdeyse, ortadaki kartla aynı **renkte**, aynı **sayıda** ya da aynı **sembolde** (Atla, Dön, +2) bir kart atar. **Renk** ve **+4 Renk** her zaman atılabilir. Bir sırada tek kart atılır.

- **Kart çek:** Oyuncu istediği zaman, kartı olsa bile, desteden 1 kart çekebilir.
  - Çektiği kart oynanabiliyorsa, aynı sırada onu atabilir ya da "Pas" der.
  - Oynanamıyorsa sıra kendiliğinden geçer.
- **Süre:** Her sıra 45 saniye. *(kullanıcı)*
  - Süre, kart çekince yeniden başlamaz; 45 saniye bütün sıra içindir.
  - Süre dolarsa oyuncu, henüz çekmediyse 1 kart çeker ve sıra geçer. Çekmişse doğrudan geçer.
  - Ceza kartı bekleyen (+2/+4) oyuncunun süresi dolarsa cezayı çeker ve sıra geçer.
  - Renk kartı atıp rengi seçmeyen olmaz: renk, kartı atarken aynı adımda seçilir.
- **Çekme destesi biterse** ortadaki en üst kart kalır, altındakiler karıştırılıp yeni deste olur. Hiç kart kalmamışsa çekme yapılamaz ve sıra geçer.

## 5. Özel kartlar

- **Atla:** Sıradaki oyuncu atlanır.
- **Dön:** Yön değişir. İki kişide Atla gibi çalışır: atan tekrar oynar.
- **+2:** Sıradaki oyuncu 2 kart çeker ve sırasını kaybeder.
- **Renk:** Atan, rengi seçer. Sıradaki oyuncu o renkte ya da herhangi bir Renk/+4 Renk kartı atar.
- **+4 Renk:** Atan rengi seçer; sıradaki oyuncu 4 kart çeker ve sırasını kaybeder.
- **Üst üste koyma (ayar açıksa):**
  - +2 atılan oyuncu, cezayı çekmek yerine bir +2 ya da +4 Renk atarak cezayı toplayıp sıradakine aktarabilir.
  - +4 Renk atılan oyuncu yalnızca +4 Renk ile aktarabilir.
  - Ceza birikir (2+2+4…). Aktaramayan ya da aktarmak istemeyen, toplamı çeker ve sırası geçer.
  - Ayar kapalıysa ceza hemen çekilir.
- İki kişide Atla ve +2/+4 sonrası sıra yine atana döner.

## 6. "Son kart!"

- Elinde iki kart varken bir kart atacak oyuncu, "Son kart!" düğmesine basabilir. Basmazsa, kartı attığı anda eli tek karta düştüğünde "unuttu" sayılır.
- Unutan oyuncu, sıradaki oyuncu bir şey yapana (kart atana ya da çekene) kadar yakalanabilir: diğer oyuncularda büyük bir **"Yakala!"** düğmesi çıkar. İlk basan yakalar; unutan 2 ceza kartı çeker.
- Bir unutma için ceza bir kez verilir: ilk yakalayan yakalar, aynı anda basan ikinci kişi ek ceza verdirmez. Oyuncu daha sonra yine "Son kart!" demeden tek karta düşerse yine yakalanabilir; kaç kez unutursa o kadar ceza çeker.
- Yakalanmadan sıradaki oyuncu hamlesini yaparsa ya da unutan oyuncu bu arada kendi "Son kart!" düğmesine basarsa, yakalama hakkı biter.
- Sıradaki oyuncunun süresi işler. Yakalama, onun hamlesini beklemez.
- Elinde tek kart kalan herkesin yanında herkese görünen bir "Son kart" işareti olur.

## 7. Elin sonu ve puan

- Bir oyuncu son kartını atınca el biter. Son kart +2 ya da +4 Renk ise sıradaki oyuncu kartları çeker ve bunlar puana sayılır. Üst üste koyma açıksa birikmiş ceza da çekilir.
- Eli bitiren, diğerlerinin elinde kalan kartların puanını alır:

| Kart | Puan |
|---|---|
| Sayı | Üzerindeki değer |
| Atla, Dön, +2 | 10 |
| Renk, +4 Renk | 25 |

- **Tek el:** Eli bitiren kazanır.
- **Puan hedefi:** Eller tekrarlanır. Hedefe ilk ulaşan ya da geçen kazanır. Bir elde birden fazla kişi geçemez; puanı yalnız eli bitiren alır.
- **El sonu ekranı:**
  - Herkesin kalan kartları açılır ve el puanları, toplam puanlar ile sıralama görünür.
  - Oda sahibi "Sonraki el" düğmesine basar. Kendiliğinden geçmez.
- **Bitiş ekranı:**
  - Kazanan ve sıralama gösterilir; eşitlikte aynı sıra paylaşılır.
  - Oda sahibi lobiye döndürür.

## 8. Bağlantı

- Kopan oyuncu oyundan düşmez. Sırası gelirse 45 saniye işler, süre dolunca kendiliğinden çeker ve geçer. Döndüğünde elini ve masayı aynen görür.
- Bütün oyuncular koparsa süre yine işler.
- **Odadan çıkan oyuncu** (kendisi çıkar ya da odadan düşer) oyundan çıkar:
  - Elindeki kartlar çekme destesinin altına konur. Deste toplamı 104 kalır.
  - Sırası ondaysa sıra sıradakine geçer. Toplam puanı sıralamada kalmaz.
  - Masada 2'den az oyuncu kalırsa oyun biter. Kalan oyuncu kazanır; eller arasında bitiş ekranı gösterilir.
- Oda sahibi koparsa ana belgedeki genel kural geçerlidir (sahiplik devri). "Sonraki el" düğmesi yeni sahibe geçer.

## 9. Ekranlar ve arayüz

Ekranlar: Kurulum, Masa (el sürerken), El sonu, Bitiş.

### Masa ekranı, telefonda yukarıdan aşağı

- **Rakipler şeridi:** Avatar, isim, kart sayısı (küçük kart yelpazesi + sayı) ve "Son kart" işareti.
  - Sırası gelen oyuncunun avatarının çevresinde 45 saniyelik dolan bir halka bulunur. Kalan 10 saniyede halka kırmızılaşır.
  - Çok oyuncu varsa şerit yana kayar, sırası gelen hep görünür tutulur.
  - Yön, şeridin üstünde bir ok ile gösterilir.
- **Masa:**
  - Ortada çekme destesi (kapalı, üstünde kalan kart sayısı) ve atma destesi bulunur. Atma destesinin en üst kartı büyük ve hafif yamuk durur; altındaki birkaç kart yer yer görünür.
  - Geçerli renk, masanın kenarında renkli bir çerçeve ve adıyla gösterilir ("Renk: Mürdüm").
  - Birikmiş ceza varsa ortada "+6" gibi bir rozet görünür.
- **Durum satırı:** "Sıra sende", "Sıra Ayşe'de" ya da "Ayşe +2 attı, 2 kart çekiyorsun / aktar". Kısa ve tek satırdır.
- **Elim:**
  - Altta, yana kayan bir yelpaze. Kartlar renge, sonra sayıya göre otomatik dizilir.
  - Oynanabilir kartlar hafif yukarı kalkık ve parlaktır, oynanamayanlar soluk görünür. Sıra bende değilken hepsi normal görünür ama atılamaz.
  - Karta bir dokunuş onu atar. Yanlışlıkla atmayı önlemek için ilk dokunuş kartı seçer (yukarı kaldırır), ikinci dokunuş atar.
  - Renk ve +4 Renk kartında ikinci dokunuşta 4 renkten birini seçtiren küçük bir panel açılır; seçim kartı atar.
- **Eylem çubuğu**, ekranın altında sabittir:
  - **Kart çek** düğmesi (desteye dokunmak da çeker).
  - Çektikten sonra **Pas** düğmesi.
  - Elimde 2 kart varken **Son kart!** düğmesi.
  - Ceza bekliyorsa **+N çek** düğmesi.

### Hareket ve his

- Atılan kart, atanın yerinden ortadaki desteye uçar; çekilen kart desteden ele uçar. Rakiplerin çektiği kartlar kapalı olarak onların yerine uçar.
- Sıra bana gelince telefon kısa titrer.
- Yakalanma, eli bitirme ve "Son kart!" anlarında ekranın ortasında kısa, büyük bir yazı görünür (Karışık Kelimeler'deki bildirim gibi).
- Hareket azaltma ayarı açıksa uçuşlar yerine kartlar yerinde belirir.
- Oyun sırasında ekran kapanmaz (`useWakeLock`).

### Kart görünümü

- Bize ait bir tasarım: köşeleri yuvarlak, kalın mürekkep çizgili, sitenin "taş" gölgesini taşıyan kartlar. Ortada büyük sayı ya da sembol, köşelerde küçük kopyaları bulunur.
- Semboller kendi çizimimizdir:
  - Atla: üstü çizili daire.
  - Dön: iki kavisli ok.
  - +2 / +4: üst üste kart siluetleri ve sayı.
  - Renk kartları: dört renge bölünmüş bir pervane.
- Renkler, renk körlüğüne karşı yalnız tonla ayrılmaz: her rengin kartın köşesinde kendi küçük deseni vardır (çizgi, nokta, dalga, kare).

### Diğer ekranlar

- **Kurulum:** Ayarlar ve tek satırlık kural özeti, altta "Oyunu başlat". En az 2 oyuncu gerekir.
- **İzleyici:** Masayı ve herkesin kart sayısını görür, kimsenin elini görmez. Altta "İzliyorsun" notu bulunur.

## 10. Güvenlik ve gizlilik

- Herkese giden görünümde yalnızca kendi elin, diğerlerinin kart sayısı, atma destesinin üstü (ve altındaki birkaç kart), geçerli renk, sıra, yön, süre ve birikmiş ceza bulunur. Çekme destesinin içeriği hiç gönderilmez.
- Rakibin çektiği kartın kendisi gönderilmez, yalnızca "1 kart çekti" bilgisi gider.
- Her eylem sunucuda denetlenir: sıra, oynanabilirlik, kartın gerçekten elde olması, el ve sıra numarası. Eski bir sıraya ait eylem sessizce yayın tetiklemez, reddedilir.

## 11. Bağımsızlık

Her oyun birbirinden bağımsızdır. *(kullanıcı)* Ortak dosyalara yalnızca kayıt satırları eklenir: oyun modülü kaydı, lobi listesi ve ekran eşlemesi. Veritabanı tablosu gerekmez; oyun bellekte yaşar.

## 12. Yaklaşımlar

1. **Kendi renkli destemizle özgün oyun** *(kullanıcının seçimi)*. Bu türün tanıdık hamleleri kalır; ad, deste, kart görünümü, puan tablosu ve bazı kurallar bize aittir. Kurallardaki farklar: sıfır yok, +4 Renk kısıtsız ve itirazsız, üst üste koyma ayarı var, farklı puanlar.
2. **İskambil destesiyle Mau-Mau / Crazy Eights.** Geleneksel ve ortak malı bir oyundur. Ancak renkli deste hissini vermez. Seçilmedi.
3. **UNO'nun birebir kopyası.** Var olan ticari bir oyunun kopyası olduğu için yapılmıyor.

## 13. Kurucuya bırakılanlar

- Kart uçuş animasyonlarının süresi ve eğrisi.
- Rakip şeridinin çok oyunculu (6–10 kişi) düzeni.
- Elde 20+ kart biriktiğinde yelpazenin nasıl sıkışacağı.
- Sunucu tarafında karıştırma için kullanılacak rastgelelik kaynağı. Testte belirlenebilir olmalı.
