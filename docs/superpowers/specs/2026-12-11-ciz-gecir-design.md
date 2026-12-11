# Çiz Geçir — Tasarım

Fun Box'a eklenecek sekizinci oyun: yazı ve çizimle oynanan "kulaktan kulağa". Biri cümle yazar, sonraki onu çizer, sonraki yalnızca çizime bakıp ne gördüğünü yazar. Zincir böyle sürer, sonunda her zincir baştan sona gösterilir.

## 1. Amaç ve neden

- Kullanıcı Gartic Phone'un klasik modundaki oyunu istiyor. Kurallar aynı olacak; adı, görünümü ve telif taşıyan her şey bize ait olacak. *(kullanıcı)*
- Kapsam klasik mod ve ayarları. Diğer modlar sonra, ayrı ayrı eklenebilir. *(kullanıcı, 1. yol)*
- Kullanıcı hata ya da sorun istemiyor; UI ve UX açısından en iyi sonucu bekliyor. *(kullanıcı)*
- Geri kalan her şey bana bırakıldı. *(kullanıcı)* Aşağıda başka türlü yazmayan her karar benim kararım.

Bu oyun eski bir kâğıt-kalem oyunu olan "Telephone Pictionary"nin dijital hâli. Kuralları kullanmak serbest. Gartic'in adı, logosu, mod adları ve arayüzü kullanılmaz.

**Hedefler**
- Telefonda parmakla rahat çizilir. Çizerken sayfa kaymaz, yakınlaşmaz.
- Herkes aynı anda oynar. Bekleyen kimse ne olduğunu bilir: kaç kişinin bitirdiği, ne kadar süre kaldığı.
- Albüm gösterimi oyunun doruk noktasıdır. Oda sahibi adım adım açar, herkes aynı anı birlikte görür. Çizimler çiziliş sırasıyla canlanarak gelir.
- Kimse kendi elindekinden fazlasını göremez: çizerken yalnız sana gelen cümleyi, tanımlarken yalnız sana gelen çizimi görürsün. Ağ trafiği dahil.

**Hedef dışı**
- Klasik dışındaki modlar: hafıza, animasyon, hikâye, puanlı vb.
- Albümü GIF olarak indirmek. Tek bir çizimi resim olarak kaydetmek ise var.
- Çizimde şekil araçları (çizgi, dikdörtgen, elips), katmanlar, basınç hassasiyeti.
- Sohbet ve albümde tepki (beğeni) düğmeleri.
- Bilgisayar oyuncusu.

**Anti-hedefler**
- Bir oyuncunun, başkasının zincirinde kendi adımından öncesini ya da sonrasını oyun sırasında görmesi.
- Bağlantısı kopan ya da telefonu bırakan birinin oyunu kilitlemesi.
- Süre dolarken çizilen çizimin kaybolması.
- Çizerken sayfanın kayması, yakınlaşması ya da yenilenmesi.

## 2. Ad ve kayıt

- Ad: **Çiz Geçir**. Anahtar `ciz-gecir`.
- Lobideki tanım: "Yaz, çiz, tahmin et; zincirin sonunda ne çıktığına gül."
- Oyuncu sayısı rozeti: **3–20**.
- En az 3 kişi gerekir. Daha azında zincir anlamsız kalır: iki kişide oyuncu kendi cümlesinin çizimini tanımlar.
- Üst sınır oda kapasitesi olan 20'dir.

## 3. Kurulum (oda sahibi)

**Süre**, dört seçenek:

| Seçenek | Yazma | Çizim | Tanımlama |
|---|---|---|---|
| Hızlı | 20 sn | 45 sn | 20 sn |
| Normal (varsayılan) | 40 sn | 90 sn | 40 sn |
| Yavaş | 80 sn | 180 sn | 80 sn |
| Süresiz | — | — | — |

- Süresiz modda tur, herkes "Bitti" deyince geçer. Oda sahibinde ayrıca "Turu bitir" düğmesi bulunur; kimseyi sonsuza kadar beklemesin diye.
- "Turu bitir" süreyi o ana çeker *(benim kararım)*. Sonrası, süresi dolan bir adımla aynıdır: tarayıcılar eldekini kendiliğinden gönderir, sunucu 3 saniye bekler. Yarım çizim kaybolmaz.

**Tur sayısı**, iki seçenek:
- **Tam (varsayılan):** oyuncu sayısı kadar adım. Herkes her zincirde bir kez çalışır.
- **Kısa:** yarısı, yukarı yuvarlanır. En az 3 adımdır, oyuncu sayısını geçmez.

**Diğer kurallar**
- Ayarlar son seçilenle hatırlanır (oda belleği, diğer oyunlardaki gibi).
- Kural satırı: "Bir cümle yaz, sana gelen cümleyi çiz, sana gelen çizimi tahmin et. Sonunda tüm zincirleri birlikte izleyin."
- Başlatınca o an bağlı olan herkes oyuncudur. Sonradan gelen izleyicidir.
- Oyuncu listesi başlangıçta karıştırılır, bu sıra zincir sırasını belirler.

## 4. Zincir

- N oyuncu, N albüm. Albüm a'yı oyuncu a başlatır.
- K adım vardır (Tam: K = N).
- Adım k'da (0'dan) oyuncu i, (i − k) mod N numaralı albümde çalışır. Böylece:
  - Kimse aynı albümde iki kez çalışmaz.
  - Kimse kendi albümüne geri dönmez.
  - Her oyuncuya hep aynı komşusunun işi gelir.
- Adım türleri sırayla: **yaz**, **çiz**, **tanımla**, **çiz**, **tanımla**…
  - Adım 0 her zaman yazmadır.
  - Tek numaralı adımlar çizim, 2 ve sonraki çift numaralı adımlar tanımlamadır.
  - Zincir çizimle bitebilir; bu sorun değildir.
- **Boş adım:** Süre dolduğunda hiçbir şey yazılmamışsa ya da çizilmemişse adım boş kaydedilir. Sonraki oyuncu, o albümün **en son boş olmayan** adımını görür ve üstünde "Önceki adım boş kaldı" notu bulunur.
- **Adım türü sabittir** *(benim kararım)*. Boş adım yüzünden bir çizere çizim gelirse "Bu çizimi kendi elinle yeniden çiz" notu çıkar. Bir tanımlayıcıya cümle gelirse "Bu cümleyi kendi sözlerinle yeniden yaz" notu çıkar. Sana gösterilen çizim, kaç adım geriden gelirse gelsin, "o anki adımda sana gelen çizim" sayılır ve alınabilir.
- **İlk cümle boşsa:** Adım 0'da yazmayan oyuncunun yerine öneri havuzundan rastgele bir cümle konur. Böylece hiçbir albüm boş başlamaz. Albümde bu adım "(öneri)" etiketiyle gösterilir.

## 5. Bir adımın akışı

- Herkes aynı anda çalışır.
- Yazarken ya da tanımlarken en çok 80 karakter girilir. Baştaki ve sondaki boşluklar silinir, art arda boşluklar teke iner.
- **Bitti:** İşi gönderir. Süre bitene kadar **Düzenle** ile geri açılabilir.
- **Düzenle** sunucuya bildirilir *(benim kararım)*. Oyuncu "hazır" sayılmaz; böylece adım, o düzenlerken erken bitmez. Son gönderdiği iş yedek olarak kalır.
- **Erken bitiş:** Herkes bitirmişse adım hemen biter. "Herkes" şu oyunculardır: odada olan ve bağlı olan oyuncular. Bağlantısı kopmuş olan sayılmaz, ama geri gelirse işini yetiştirebilir.
- **Süre dolarken:**
  - Tarayıcı, süre sıfıra inince eldekini kendiliğinden gönderir.
  - Sunucu bu gönderimi süre bittikten sonra 3 saniye daha kabul eder. Bu, çizimin kaybolmasını önler.
  - Sonra adımı kapatır. Gönderim gelmeyenler için son gönderdikleri (Düzenle'ye basmış olsalar bile) ya da yoksa boş kaydedilir.
- **Taslak:** Tarayıcı, yazılanı ve çizileni o adıma bağlı olarak `sessionStorage`'da tutar. Sayfa yenilenirse ya da bağlantı kopup gelirse iş kaybolmaz.
- **Bekleme ekranı:** Bitirenler, kimin bitirdiğini avatarlarla ve "5/8 hazır" sayısıyla görür.
- Yeni adım başlayınca telefon kısa titrer.

**Fikir ver:** Yazma adımında bir düğme, öneri havuzundan rastgele bir cümleyi kutuya koyar.
- Havuz: en az 200 Türkçe, çizilebilir, aileye uygun, biraz absürt cümle. Örnek: "Penguen sörf yaparken dondurma yiyor."
- Havuz sunucuda sabit bir listedir. Veritabanı gerekmez.

## 6. Çizim

**Tuval**
- Kare. Mantıksal boyutu 800×800.
- Arka plan beyaz.
- Ekranda sığan en büyük kare olarak gösterilir.

**Araçlar**
- **Kalem**, **silgi** ve **kova (doldur)**.
- **Renk:** 18 renkli sabit palet, siyah ve beyaz dahil.
- **Kalınlık:** 4 kademe, mantıksal 4 / 10 / 22 / 44 px.
- **Geri al**, **yinele** ve **temizle**. Temizle onay ister.
- Silgi, beyazla çizen kalemdir.

**Veri biçimi**
- Çizim, adımlardan oluşan bir listedir:
  - Çizgi: renk, kalınlık, noktalar. Noktalar 0–800 arası tam sayılardır ve sıkıştırılmış dizi olarak tutulur.
  - Doldurma: renk ve nokta.
- Temizle de bir adımdır; geri alınabilir.
- Tarayıcı noktaları seyreltir (2 px'ten yakın noktalar atılır).

**Çizimin ekrana basılması**
- Her yerde aynı kod kullanılır: çizim ekranı, tanımlama ekranı, albüm.
- Adımlar 800×800 bir tuvalde baştan oynatılır. Çizgiler yuvarlak uçlu ve yumuşatılmıştır.
- Doldurma, o anki görüntü üstünde toleranslı taşma doldurmadır. Kenar yumuşatmasındaki ince boşluk kalmasın diye 1 px genişletilir.
- Aynı tarayıcı motorunda sonuç birebir aynıdır.

**Sınırlar**
- Sunucu, çizim başına en çok 3000 adım, toplam 60.000 nokta ve 256 KB kabul eder.
- Biçimi, aralıkları ve renk ve kalınlık sıralarını denetler. Geçersiz gönderim açık bir mesajla reddedilir.

**Dokunma**
- Tuvalde `touch-action: none` kullanılır, pointer olayları dinlenir. Çizerken sayfa kaymaz ve yakınlaşmaz.
- İkinci parmak çizgiyi iptal eder.

**Albüm**
- Çizim, çiziliş sırasıyla en çok 3 saniyede canlanarak açılır.
- Hareket azaltma açıksa çizim doğrudan tamamı ile gelir.

## 7. Sunucu ve veri

- Çizimler ve yazılar oyun süresince sunucu belleğinde tutulur. Oyun bitince silinir; veritabanına yazılmaz.
- Oda durumu herkese sık gönderildiği için içinde çizim verisi bulunmaz, yalnızca çizimin kimliği bulunur.
- Telefon çizimi ayrı bir çağrıyla bir kez ister ve önbelleğe alır.
- **Ortak değişiklik (genel, oyundan bağımsız):**
  - Hub'a `GameAsset(id)` çağrısı eklenir.
  - Oyun oturumuna isteğe bağlı bir `AssetFor(userId, id)` gelir. Varsayılanı "yok"tur.
  - Oturum, kimin hangi çizimi görebileceğine kendisi karar verir. Diğer oyunlar etkilenmez.
- **İzin kuralı:** Bir oyuncu şu çizimleri alabilir:
  - Kendi çizdikleri.
  - O anki adımda kendisine gelen çizim.
  - Albüm gösteriminde açılmış adımlar.
  - Oyun bittikten sonra hepsi.
  - İzleyici yalnızca albümde açılmış olanları alabilir.
- SignalR'ın oyuncudan gelen mesaj sınırı (varsayılan 32 KB) 512 KB'a çıkarılır. Oyun kendi 256 KB sınırını ayrıca denetler.

## 8. Albüm gösterimi (oda sahibi yönetir)

- Albümler oyuncu sırasıyla gösterilir. Ekranın üstünde "Ayşe'nin albümü (2/6)" yazar.
- Oda sahibi **Sonraki** düğmesine basınca albümün bir sonraki adımı açılır.
  - Her adımda yazan ya da çizen kişinin avatarı ve adı bulunur.
  - Yazılar konuşma balonu gibi görünür. Çizimler canlanarak gelir.
- Albümün tüm adımları açılınca düğme **Sonraki albüm** olur. Son albümde **Gösterimi bitir** olur.
- Herkes aynı adımı görür. Yeni açılan adıma sayfa kendiliğinden kayar.
- Oda sahibi olmayanlar: "Oda sahibi albümü açıyor."
- Oda sahibi çıkarsa yeni oda sahibi devam eder (odanın mevcut kuralı).

## 9. Bitiş

- Herkes tüm albümlere kendi başına göz atabilir: albüm seçici ile, her albüm baştan sona.
- Her çizimin yanında **Resmi kaydet** bulunur. Telefonda paylaşma menüsü açılır; açılmazsa PNG indirilir.
- Oda sahibinde **Lobiye dön** bulunur.

## 10. Bağlantı ve ayrılma

- **Bağlantısı kopan:** Oyuncu olarak kalır. Adımı süre dolunca son gönderdiğiyle ya da boş kapanır. Geri gelince kaldığı yerden devam eder.
- **Odadan çıkan:** Adımları beklenmez; o odada yokken gelen adımları boş sayılır. Albümü yine gösterilir. Bu, odanın 2 dakikalık yer tutma süresi dolan kopuk oyuncu için de geçerlidir. Yer tutma süresi değişmez; ortak koda dokunulmaz.
- **Geri dönen** *(benim kararım)*: Oyuncu kullanıcı kimliğiyle tanınır. Oyun sürerken odaya geri gelirse yine oyuncudur ve o anki adımdan devam eder. Kaçırdığı boş adımlar boş kalır.
- **Odada kalan oyuncu 2'nin altına düşerse** *(benim kararım)*: Kalan adımlar boş geçilir ve oyun hemen albüm gösterimine geçer. "Odada kalan" şu demektir: odadan çıkmamış, yer tutma süresi dolmamış. Kısa bağlantı kopmaları bunu tetiklemez.
- **Süresiz modda bağlantısı kopan:** Oda sahibi "Turu bitir" ile ilerletir.

## 11. Ekranlar

Telefon dikey, yukarıdan aşağı. Sayfa kaymaz: sütun ekran boyundadır (Karışık Kelimeler'deki gibi).

**Yaz / Tanımla**
- Üstte süre çubuğu ve "Adım 3/8".
- Tanımlamada büyük çizim.
- Metin kutusu, Fikir ver (yalnız yazmada) ve Bitti.

**Çiz**
- Üstte süre ve çizilecek cümle, büyük ve kalın.
- Ortada kare tuval.
- Altta araç çubuğu: kalem/silgi/kova, renk (dokununca palet açılır), kalınlık, geri al, yinele, temizle.
- En altta Bitti.

**Bekle**
- "Bitti! Diğerleri bekleniyor", hazır olanların avatarları ve Düzenle.

**Albüm** ve **Bitiş**: 8. ve 9. bölümlerdeki gibi.

**Görünüm**
- Sitenin kâğıt, mürekkep ve "taş" gölgeli dili sürer.
- Çizim tuvali beyaz kâğıt gibi, kalın mürekkep çerçeveli bir kart içinde durur.

**Diğer**
- Ekran kapanmaz (`useWakeLock`).
- Yeni adımda telefon titrer.
- Erişilebilirlik: süre `role="timer"`, araçlar etiketli düğmeler, seçili araç `aria-pressed`.

## 12. Bağımsızlık

- Oyun kendi klasöründe yaşar: `api/.../Games/CizGecir`, `web/src/games/ciz-gecir`.
- Diğer oyunlardan yalnızca ortak kancaları kullanır: `useCountdown`, `useGameAction`, `useWakeLock`.
- Ortak değişiklikler yalnızca şunlardır:
  - Hub'a genel `GameAsset` çağrısı ve oturum arayüzüne varsayılanı boş `AssetFor`.
  - Mesaj sınırının yükseltilmesi.
  - Kayıt satırları: `Program.cs`, `Room.tsx`.

## 13. Yaklaşımlar

1. **Çizgi verisi ve ayrı çağrıyla getirme (seçilen).** Yayınlar küçük kalır, çizimler her boyutta nettir, albümde canlanma mümkündür. Bedeli: çizimi çizen kodu kendimiz yazarız ve doldurma tarayıcılar arasında piksel farkı gösterebilir.
2. **Oda durumunda PNG.** En basiti, ama her yayında tüm resimler herkese yeniden gider; kalabalık odada çok ağır.
3. **PNG yükleme ve ayrı çağrıyla getirme.** Sağlam, ama canlanma olmaz ve büyütünce bulanıklaşır.

Kullanıcı nasıl yapılacağını bana bıraktı. 1. yolu seçtim.

## 14. Kurucuya bırakılanlar

- Paletin tam renkleri. Sitenin renklerini içermeli ve renk körlüğünde ayırt edilebilir olmalı.
- Doldurma toleransının tam değeri.
- Albüm geçiş hareketinin ayrıntıları.
- Öneri havuzundaki cümlelerin kendisi.
- Araç çubuğunun tam yerleşimi.
- Bekleme ekranının süslemesi.
