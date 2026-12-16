# Ben Kimim — Tasarım

Fun Box'a eklenecek dokuzuncu oyun. Her oyuncunun "kafasında" bir kişi vardır: herkes onu görür, kendisi göremez. Önünde aynı kişilerden oluşan bir tahta durur. Sırası gelen, ortamdakilere sesli evet/hayır soruları sorar, tahtasındaki kişileri indirerek eler ve kim olduğunu tahmin eder.

## 1. Amaç ve neden

- Kullanıcı insan avatarlarıyla oynanan bir "kim olduğunu bul" oyunu istiyor. *(kullanıcı)*
- Oyun çoğunlukla aynı ortamda, yüz yüze oynanacak. Sorular sesli sorulur, cevaplar sesli verilir; uygulama sesi taşımaz. *(kullanıcı)*
- Uzaktan katılanlar için oyun içinde sohbet olur. *(kullanıcı)*
- Avatarlar çok özenli ve güzel olmalı. *(kullanıcı)*

Tür, iki bilinen oyunun karışımıdır: önündeki tahtadan kişi eleme ("Guess Who?" türü) ve kartın alnında durması ("Hedbanz" türü). Kuralların fikri serbesttir. Ad, karakterler, çizimler ve arayüz bize aittir; o oyunların adı, karakterleri ve görünümü kullanılmaz.

**Hedefler**
- Herkes diğerlerinin kafasındakini görür ve bunları kendi tahtasından baştan eleyebilir. Bu yüzden herkesin tahtası aynı kişilerden oluşur. *(kullanıcı)*
- Sıra hızlı döner: soru cevaplanınca sıra geçer, oyuncu kartlarını indirmeye sırası geçtikten sonra da devam eder. *(kullanıcı)*
- Avatarlar telefonda küçük boyutta bile kolayca ayırt edilir.

**Hedef dışı**
- Evet/Hayır düğmeleri, otomatik cevap ve hazır soru listesi. *(kullanıcı)*
- Mikrofon ya da sesli görüşme.
- Bilgisayar oyuncusu.

**Anti-hedefler**
- Bir oyuncunun kendi kafasındaki kişiyi oyun sırasında görebilmesi. Ağ trafiği dahil.
- Görülen kişilerin sistem tarafından otomatik elenmesi. Herkes diğerlerini kendisi takip etmeli; takip etmeyen yanlış cevap verir. *(kullanıcı)*
- Bağlantısı kopan ya da telefonu bırakan birinin oyunu kilitlemesi.
- Yanlışlıkla yapılan bir tahminle elenmek.

## 2. Ad ve kayıt

- Ad: **Ben Kimim**. Anahtar `ben-kimim`.
- Lobideki tanım: "Herkes kafandakini görüyor, bir tek sen bilmiyorsun. Sor, ele, bul."
- Oyuncu sayısı rozeti: **2–8**.
- Üst sınır 8'dir *(benim kararım, kullanıcı onayladı)*. Daha fazlasında el çok uzar, tahta da telefonda okunmayacak kadar küçülür.

## 3. Kurulum (oda sahibi)

- **El sayısı:** 3, 5, 7, 9, 11, 13. *(kullanıcı)* Varsayılan 5 *(benim kararım)*.
- **Kimler oynar:** 8 ya da daha az bağlı kişi varsa hepsi oyuncudur. Sonradan gelen izleyicidir.
- Odada 8'den fazla bağlı kişi varsa oda sahibi en fazla 8 oyuncu seçer. Diğerleri izleyicidir. Seçim, Son Kart'taki gibi kişilere dokunarak yapılır; kod ayrı yazılır.
- **Sohbet:** Açık ya da kapalı. *(kullanıcı)* Varsayılan açık *(benim kararım)*.
- Ayarlar son seçilenle hatırlanır (oda belleği, diğer oyunlardaki gibi).
- Kural satırı: "Sıran gelince kafandaki kişiyle ilgili ortamdakilere sesli bir evet/hayır sorusu sor. Cevaba göre tahtandan kişileri indir. Emin olunca tahmin et; yanlışsa bu elden elenirsin."
- Başlatmak için en az 2 oyuncu gerekir.
- Oyuncu sırası oyun başında karıştırılır. Her el bir sonraki oyuncudan başlar.

## 4. Avatar havuzu ve tahta

**Havuz:** 64 avatar. *(kullanıcı: tahtanın en büyük hâlinin 2 katı)*

**Tahta boyutu**, elin başındaki oyuncu sayısına göre *(benim kararım, kullanıcı onayladı)*:

| Oyuncu | Tahta | Telefonda düzen |
|---|---|---|
| 2–3 | 24 | 4 × 6 |
| 4–6 | 28 | 4 × 7 |
| 7–8 | 32 | 4 × 8 |

Her oyuncu başta oyuncu sayısı − 1 kişiyi görüp eleyebilir. Geriye 22–26 aday kalır.

**Her elin çekimi:**
- Havuzdan tahta boyutu kadar avatar rastgele seçilir. Herkesin tahtası bu avatarlardır. *(kullanıcı)*
- Sıra herkeste aynıdır ve her el yeniden karıştırılır *(benim kararım, kullanıcı onayladı)*.
- **Dengeli çekim:** Her evet/hayır özelliği tahtadaki avatarların yaklaşık %30–70'inde bulunmalı. Bu özellikler gözlük, şapka, sakal ya da bıyık, küpe, kadın/erkek ve yaşlı/genç'tir. Ayrıca her saç rengi tahtada en az 2 kez geçmeli. Tutmazsa yeniden çekilir. Belli sayıda denemede tutmazsa en iyi çekim kullanılır; oyun asla takılmaz.
- **Kafalar:** Oyunculara tahtadaki avatarlardan **birbirinden farklı** birer tane rastgele verilir. Aynı kişi iki kafada olursa, gördüğünü eleyen oyuncu kendi kişisini de eler.

## 5. Bir elin akışı

**Sıra sendeyken** *(kullanıcı)*:
1. Ortamdakilere sesli bir soru sorarsın, ya da sohbete yazarsın.
2. Cevabı alırsın.
3. İki düğmeden birine basarsın:
   - **Atla:** Sıra bir sonraki oyuncuya geçer. Sonra kartlarını indirmeye devam edebilirsin.
   - **Tahmin et:** Tahtadan bir kişi seçersin. Soru sormadan da tahmin edebilirsin; o elde önceki turlarında öğrendiklerine dayanabilirsin.

**Soru sayısı = sıranın sana kaç kez geldiği.** *(kullanıcı)*
- Her sıra, Atla'ya bassan da, süre dolsa da, o sırada tahmin etsen de bir soru sayılır.
- Uygulama sesli soruyu bilemez; böylece adil olur. Soruyu sorup cevaba kesin eminsen aynı sırada tahmin edersin, emin değilsen sonraki sıranı beklersin.

**Tahmin:**
- Tahmin et'e basınca tahta seçim moduna geçer. Bir kişiye dokununca onay penceresi açılır: büyük avatar, adı ve "Zeynep olduğunu tahmin ediyorsun. Yanlışsa bu elden elenirsin." Altında Tahmin et / Vazgeç.
- **Gerilim anı** *(kullanıcı)*. Onaydan sonra sonuç hemen açılmaz:
  - Herkesin ekranında 3 saniyelik bir an olur *(süre benim kararım)*: tahmin eden, oynayanlar ve izleyenler.
  - Ekranda tahmin edenin adı ve seçtiği kişi büyük görünür: "Mert tahmin ediyor: Zeynep…"
  - Sonuç gelene kadar bu kart ekranda titrer. Telefonlar da kısa aralıklarla titreşir.
  - Hareket azaltmayı seçenlerde titreme yerine sakin bir nabız atışı olur.
  - **Ses efekti yalnızca tahmin edende çalar** *(kullanıcı)*: sonuca doğru yükselen bir gerilim sesi, ardından doğruysa kısa bir zafer, yanlışsa düşen bir ses. Sesler tarayıcıda üretilir, ses dosyası ve lisans gerekmez. Tahmin eden onaya dokunduğu için tarayıcı sesi çalmaya izin verir.
  - Sunucu sonucu bu 3 saniye bitene kadar kimseye göndermez. Ağ trafiğinden önceden öğrenilemez.
  - Bu sırada sıra ilerlemez. Kart indirmek ve sohbet sürer.
- **Doğru:** Oyuncu "buldu" olur ve puan alır. Herkeste kısa bir kutlama görünür: "Doğru! Mert, Zeynep'miş. +9". Sonra sıra geçer.
- **Yanlış:** Oyuncu bu elden elenir ve bu elden 0 puan alır *(kullanıcı)*. Herkeste "Yanlış! Mert elendi" görünür. Sonra sıra geçer.
- Her iki durumda da oyuncu kendi kişisini sonuçla birlikte görür. Bu bir şey sızdırmaz: diğerleri onu zaten görüyor.

**Kart indirme:**
- Kendi tahtanda bir kişiye dokununca indirilir. Tekrar dokununca kalkar. *(benim kararım, kullanıcı onayladı)*
- Sıranda da, sıran değilken de yapılabilir. *(kullanıcı)*
- Dokunuş anında görünür, sunucunun cevabını beklemez.
- İndirilenler sunucuda saklanır. Sayfa yenilense ya da telefon değişse tahta kaybolmaz.
- İndirilen kişi soluk ve devrik görünür; yine de görünür kalır ki geri kaldırılabilsin.
- Kalan aday sayısı tahtanın üstünde yazar.
- Diğer oyunculara indirilenler gösterilmez.

**Sıra süresi: 150 saniye.** *(kullanıcı)*
- Dolunca sıra kendiliğinden geçer. Soru sorulmuş sayılır *(kullanıcı)*: oyuncu hakkını kaybetmiştir.
- Sıra yalnızca hâlâ oynayan oyuncular arasında döner. Bulan, elenen ve ayrılan atlanır.

**Elin sonu:** Her oyuncu ya bulmuş ya elenmiş ya da ayrılmışsa el biter.

**Bulan ve elenen oyuncular** ekranda kafaları görmeye devam eder. Sorulara sesli cevap vermeleri gerekiyor.

## 6. Puanlama *(kullanıcı onayladı)*

Her elde:
- **Doğru tahmin:** 10 − soru sayısı (sıranın sana kaç kez geldiği, tahmin ettiğin sıra dahil). En az 4.
- Örnek: ilk sıranda soru sorup tahmin edersen 1 soru sayılır: 10 − 1 = 9. İlk bulansan +2 ile 11.
- **Elde ilk bulan:** +2.
- **Yanlış tahmin:** 0. Bu elde oyun biter.

Oyunun sonunda toplam puanı en yüksek olan kazanır. Eşitler aynı sırayı paylaşır.

## 7. Sohbet

- Oda sahibi kurulumda kapattıysa sohbet hiç görünmez.
- Odadaki herkes yazabilir: oyuncular, bulanlar, elenenler ve izleyiciler. *(benim kararım)*
- Bir mesaj en fazla 120 karakter olur. Saniyede en fazla bir mesaj gönderilebilir.
- Son 50 mesaj saklanır. Sohbet bütün oyun boyunca sürer.
- Ekranda bir düğmeyle açılan bir panel olarak durur. Okunmamış mesaj sayısı düğmede görünür.
- Sohbet yalnızca bu oyunda vardır; ortak bir sohbet özelliği eklenmez.

## 8. El sonu ve bitiş

**El sonu ekranı**
- Herkesin kafasındaki kişi herkese açılır.
- Her oyuncunun satırında şunlar görünür: kişi, adı, sonuç (buldu, elendi, ayrıldı), sorduğu soru sayısı ve bu elin puanı.
- Altında toplam puan sıralaması.
- Oda sahibi "Sonraki el" der; son elde düğme "Sonuçları gör" olur.
- Diğerleri "Oda sahibi sonraki ele geçecek." yazısını görür.

**Bitiş ekranı**
- Toplam puan sıralaması ve kazanan.
- Diğer oyunlardaki gibi lobiye dönülür.

## 9. Sunucu ve veri

- Görünüm her oyuncuya ayrı hazırlanır.
- **Oyuncunun kendi kafasındaki kişi, oyun sırasında ona gönderilen veride hiç bulunmaz.** Bulunca ya da elenince eklenir.
- Tahta avatar kimlikleriyle gönderilir. Resimler web uygulamasının içindedir, ağdan ayrıca gelmez.
- Sunucu avatarların kimliğini, adını ve özelliklerini bilir; dengeli çekim için gerekir. Bu katalog, resimleri üreten programdan çıkar ve iki tarafın aynı katalogu kullandığını bir test denetler.
- İndirmeler oyuncu ve el başına tutulur. Yalnızca o oyuncunun görünümüne girer.

## 10. Bağlantı ve ayrılma

- **Bağlantısı kopan:** Oyuncu olarak kalır. Sırası gelirse 150 saniye beklenir, sonra sıra geçer. Geri gelince kaldığı yerden devam eder; indirdiği kartlar durur.
- **Odadan çıkan** (ya da odanın yer tutma süresi dolan): O eldeki sonucu "ayrıldı" olur ve 0 puan alır. Kafasındaki kişi diğerlerinde görünmeye devam eder ki tahtalar bozulmasın.
- **Geri dönen** *(benim kararım)*: Kullanıcı kimliğiyle tanınır ve sonraki elden itibaren yeniden oynar. Puanı korunur.
- **Odada kalan oyuncu 2'nin altına düşerse:** Oyun biter ve bitiş ekranı gösterilir.

## 11. Avatarlar

**Üretim yolu:** Kendi çizdiğimiz parçalardan programla. *(kullanıcı: A yolu)*

**Görünüm**
- Baş ve omuzlar, karşıdan, hepsi aynı çerçevede.
- Sitenin dilinde: kalın mürekkep çizgisi, düz renkler, sıcak kâğıt tonları.
- Her avatarın altında adı yazar.
- Arka plan sade olur ki özellikler öne çıksın.

**Özellikler.** Yalnızca küçük boyutta uzaktan seçilebilen büyük özellikler kullanılır; göz rengi ya da burun şekli kullanılmaz.
- Kadın/erkek: 32/32.
- Yaş: genç ya da yaşlı.
- Ten: 5 ton, dengeli dağılmış.
- Saç modeli: kel, kısa, uzun, kıvırcık, topuz ya da at kuyruğu.
- Saç rengi: siyah, kahverengi, sarı, kızıl, gri ya da beyaz. Renk körlüğünde de ayırt edilebilmeleri için açıklıkları belirgin farklı olur.
- Gözlük, şapka ya da bere, sakal, bıyık, küpe.
- Kıyafet rengi: sitenin renklerinden.

**Kurallar**
- Her avatarın özellik birleşimi tektir.
- Her evet/hayır özelliği havuzun yaklaşık %30–50'sinde bulunur.
- Her avatarın benzersiz bir Türkçe adı vardır: 32 kadın, 32 erkek adı.

**Onay adımı** *(kullanıcı onayladı)*
- 64 avatarın hepsi önce tek bir sayfada kullanıcıya gösterilir.
- Kullanıcı onaylamadan oyuna konmaz.
- Karışan, kötü duran ya da birbirine benzeyenler orada değiştirilir.

**Teslim biçimi**
- Program, parçaları birleştirip her avatar için ayrı bir SVG dosyası yazar.
- Tek tek avatarlarda elle düzeltme yapılabilir.

## 12. Ekranlar

Telefon dikey, yukarıdan aşağı.

**Oyun**
- **Sıra çubuğu** *(kullanıcı: sıra kimdeyse belirgin olmalı, ama tahtayı ve ekranı kapatmamalı)*:
  - Ekranın en üstünde kendi yeri olan sabit bir çubuktur, hiçbir şeyin üstüne binmez.
  - Sıradaki oyuncunun avatarı ve adı büyük yazılır: "Sıra: Mert". Yanında 150 saniyelik süre halkası ve "El 2/5" durur.
  - Son 20 saniyede süre kırmızıya döner.
- **Sıra sana gelince:**
  - Çubuk yeşile döner, "Sıra sende!" yazar ve bir kez kısa bir nabız atar.
  - Telefon titrer.
  - Alt çubukta Atla ve Tahmin et belirir.
  - Sekme arka plandaysa sekme başlığı "Sıra sende!" olur.
- **Kafalar şeridi:**
  - Diğer oyuncuların kafasındaki kişiler, oyuncunun adıyla.
  - Senin yerinde "?" durur.
  - Sırası olanın çevresi vurgulanır.
  - Durumlar küçük işaretle gösterilir: buldu ✓, elendi ✗, ayrıldı.
- **Tahta:**
  - 4 sütunlu ızgara.
  - Üstünde "Kalan 17".
- **Alt çubuk:**
  - Sıra sendeyse Atla ve Tahmin et.
  - Değilse "Sıra Mert'te. Sorusunu cevaplayın."
  - Bulduysan ya da elendiysen bunun yazısı.
- Sohbet açıksa sohbet düğmesi, okunmamış sayısıyla.
- **Tahmin gerilimi:** 5. bölümdeki gibi. Herkesin ekranında ortada açılan bir katmandır ve 3 saniye sonra kendiliğinden kapanır.

**El sonu** ve **Bitiş:** 8. bölümdeki gibi.

**Diğer**
- Sıra sana gelince telefon titrer.
- Ekran kapanmaz (`useWakeLock`).
- Erişilebilirlik:
  - Süre `role="timer"`.
  - Tahtadaki her kişi adıyla etiketli bir düğmedir; indirilmişse `aria-pressed`.
  - Onay penceresi klavyeyle kapatılabilir.

## 13. Bağımsızlık

- Oyun kendi klasöründe yaşar: `api/.../Games/BenKimim`, `web/src/games/ben-kimim`.
- Diğer oyunlardan yalnızca ortak kancaları kullanır: `useCountdown`, `useGameAction`, `useWakeLock`.
- Ortak değişiklikler yalnızca kayıt satırlarıdır: `Program.cs`, `Room.tsx`.

## 14. Yaklaşımlar

**Avatarlar**
1. **Kendi parçalarımızdan programla üretilen SVG dosyaları (seçilen).**
   - Özellikler kesin veridir; dengeli çekim mümkündür.
   - Görünüm sitenin dilindedir. Her boyutta nettir ve toplam yaklaşık 200 KB tutar.
   - Tek tek avatarlarda elle düzeltme yapılabilir.
   - Bedeli: parçaları kendimiz çizeriz.
2. **Hazır CC0 avatar kütüphanesi (DiceBear).** Hızlı ama genel bir görünüş verir. Bazı stillerde saç rengi yoktur ya da özellikler küçük boyutta seçilmez.
3. **Yapay zekâyla resim.** 64 resmi aynı tarzda tutmak zordur. Özellikler belirsiz kalır ve elle işaretlenmesi gerekir.

Kullanıcı 1. yolu seçti.

**Avatarları ekrana koymak**
1. **Hazır dosyalar (seçilen).** Basittir, tarayıcıda önbelleğe girer, tek tek düzeltilebilir.
2. **Uygulama içinde parçalardan anlık birleştirme.** Dosya gerekmez, ama elle düzeltme zorlaşır ve her ekranda iş yapılır.

## 15. Kurucuya bırakılanlar

- Parçaların çizimi ve renklerin tam değerleri. Onay adımından geçer.
- Avatar adları.
- Dengeli çekimde deneme sayısı.
- İndirme ve tahmin hareketlerinin ayrıntıları.
- Sohbet panelinin tam yerleşimi.
- Kafalar şeridi 7 kişiye taşarsa yatay kaydırma ya da iki satır.
