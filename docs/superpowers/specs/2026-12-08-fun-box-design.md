# Fun Box — Tasarım Belgesi

Tarih: 2026-12-08 · Durum: onay bekliyor

## 1. Amaç ve neden

Fun Box, arkadaş grubunun **herkes kendi telefonundan** girerek birlikte oyun oynadığı bir web sitesi. Oyuncular çoğunlukla aynı ortamda ya da sesli aramada olur; anlatım ve tahminler **sesli** yapılır, site oyunun "masası" görevini görür: kartları gösterir, süreyi tutar, puanı sayar, kuralları denetler.

İlk oyunlar **Tabu** ve **Tombala**. Mimari, sonradan yeni oyun eklemeyi kolaylaştıracak şekilde kurulur.

Başarı: bir arkadaş grubu saatlerce oynadığında kelime tekrarı görmez, kimse hile yapamaz, telefonda her şey akıcı ve okunaklıdır, sistem tamamen ücretsiz katmanlarda çalışır.

## 2. Hedefler / Hedef dışı / Anti-hedefler

**Hedefler**
- Kullanıcı adı + şifre ile kayıt/giriş, benzersiz kullanıcı adı, 4 haneli kullanıcı ID'si.
- 8 haneli kodlu odalar; odada oyunlar arası geçiş.
- Tabu ve Tombala, aşağıdaki kurallarla.
- Arkadaşlık (istek/kabul), çevrimiçi durumu, odaya davet.
- Profil fotoğrafı: yükle / hazır avatar seç / kaldır.

**Hedef dışı (şimdilik yok)**
- Şifre sıfırlama (e-posta toplanmıyor; bilerek kabul edildi).
- Site kapalıyken telefon bildirimi (push). Davetler yalnızca sitedeyken gelir.
- Sunucu yeniden başlayınca yarıdaki oyunun kaldığı yerden devamı.
- Uygulama içi yazılı sohbet, izleyici modu, çoklu dil, yönetici paneli.

**Anti-hedefler (çalışsa bile başarısızlık sayılır)**
- Gizli Tabu kelimesinin anlatıcının takım arkadaşlarının cihazına **herhangi bir yoldan** (ağ trafiği dahil) ulaşması.
- Aynı grubun, sunucu yeniden başlasa bile, daha önce gördüğü Tabu kartını tekrar görmesi (havuz tükenene kadar).
- İstemci tarafından hile: işaretlenmemiş/çekilmemiş sayıyla çinko, birden çok kez sayılan Tabu cezası vb.
- Anlamsız, uydurma ya da bozuk Türkçe kelimeler.

## 3. Kısıtlar

- **Teknoloji (kullanıcının seçimi):** Frontend React + Vite + TypeScript + Tailwind. Backend ASP.NET Core Web API + EF Core. Veritabanı PostgreSQL (Supabase).
- **Barındırma (kullanıcının seçimi):** Frontend **Vercel** (ücretsiz). Backend **Render ücretsiz web servisi** (Vercel .NET çalıştıramaz). Render'da yerel .NET yok → **Docker** ile dağıtım.
- **Ücretsiz katman sınırları:**
  - Render free: 512 MB RAM, tek örnek, 15 dk hareketsizlikte uyur (~1 dk soğuk açılış), aylık 750 saat. → UptimeRobot (ücretsiz) 10 dk'da bir `/health`'e istek atar; böylece sunucu uyumaz.
  - Supabase free: 500 MB DB, 1 GB Storage, 7 gün etkinlik olmazsa proje duraklar. → `/health` uç noktası basit bir DB sorgusu da çalıştırır; UptimeRobot pingi Supabase'i de canlı tutar.
  - Supabase doğrudan bağlantısı IPv6'dır; Render çıkışı IPv4 → bağlantı **Supavisor pooler** (session mode) adresi üzerinden yapılır.
- **Tek sunucu örneği:** Oda durumu bellekte tutulur (bkz. §5). Yatay ölçekleme hedef değil.
- **Arayüz dili:** Yalnızca Türkçe. Mobil öncelikli (telefon dikey ekran birincil hedef), masaüstünde de düzgün görünür.

## 4. Yaklaşımlar (seçim yapıldı)

| | Yaklaşım | Artı | Eksi |
|---|---|---|---|
| **1 ✅ seçildi** | ASP.NET Core her şeyi yönetir; anlık iletişim **SignalR**; odalar sunucu belleğinde; kalıcı veri Supabase'de | Tek otorite → hile yok, gizli kart garantisi; .NET'in kendi aracı, ek servis yok | Sunucu yeniden başlarsa açık odalar kapanır |
| 2 | Anlık kısım Supabase Realtime, .NET yalnızca auth/arkadaşlık | Render uyusa da akış sürer | Kurallar ikiye bölünür, kart gizliliğini korumak çok zor |
| 3 | İstemci birkaç saniyede bir sorar (polling) | Basit | Tabu butonu ve geri sayım için fazla yavaş — elendi |

Kullanıcı 1'i seçti.

## 5. Sistem yapısı

```
Telefon (React, Vercel) ──HTTPS REST──► ASP.NET Core API (Render, Docker)
        └──────────── SignalR (WebSocket) ───►  ├─ RoomManager (bellek)
                                                ├─ EF Core ──► Supabase Postgres
                                                └─ Supabase Storage (profil foto)
```

- **REST:** kayıt, giriş, profil, avatar yükleme, arkadaşlık işlemleri, oda oluşturma.
- **SignalR hub:** odaya katılma/ayrılma, lobi, oyun olayları, çevrimiçi durumu, davetler. Sunucu her oyuncuya **kişiye özel görünüm** gönderir (örn. Tabu kartı yalnızca görme yetkisi olanlara).
- **Bellek:** aktif odalar ve oyun durumları. **Kalıcı (DB):** kullanıcılar, arkadaşlıklar, Tabu kartları, görülen kartlar.
- **Sağlık uç noktası:** `GET /health` → DB'ye `SELECT 1`.
- **Depo yapısı:** tek repo; `web/` (frontend), `api/` (backend), `docs/`.
- **CORS:** yalnızca Vercel alan adı (ve yerel geliştirme).

## 6. Hesaplar ve kimlik

- **Kayıt:** kullanıcı adı + şifre (+ şifre tekrarı).
  - Kullanıcı adı: 3–20 karakter; harf (Türkçe karakterler dahil), rakam, `_`. **Büyük/küçük harf duyarsız benzersiz** ("Ali" = "ali"); görünürde kullanıcının yazdığı hâli saklanır. Karşılaştırma Türkçe kültürüyle normalize edilir (İ/i, I/ı).
  - Alınmış adda kayıt reddedilir; form yazarken uygunluk kontrolü gösterir.
  - Şifre: en az 6 karakter; ASP.NET Core Identity `PasswordHasher` ile hash'lenir.
- **Kullanıcı ID'si:** kayıtta 1000–9999 arası **rastgele, benzersiz** 4 haneli sayı (DB'de unique index; çakışırsa yeniden dene). Gösterim: `ali#4821`. 9000 kullanıcıya yeter; dolarsa 5 haneye geçilir (gelecek iş).
- **Oturum:** giriş başarılıysa uzun ömürlü (30 gün) JWT; istemci saklar, telefonda tekrar giriş istenmez. SignalR bağlantısı aynı token'ı kullanır. Çıkış yap butonu token'ı siler.
- **Kaba kuvvet koruması:** giriş ve kayıt uç noktalarında IP başına hız sınırı (ASP.NET Core rate limiter).

## 7. Profil

- Profil fotoğrafı üç durumdan biri: **yüklenmiş foto**, **hazır avatar**, **yok** (baş harf + kullanıcıya özel renkli daire).
- **Yükleme:** istemcide kare kırpma + 256×256 WebP'ye küçültme; sunucu boyut (≤ 300 KB) ve tür kontrolü yapar, Supabase Storage'a (herkese açık bucket) yükler, URL'i kaydeder. Eski foto silinir.
- **Hazır avatarlar:** 24 özgün çizim (SVG), frontend varlığı olarak gelir; kullanıcıda avatar anahtarı saklanır. Oyun Masası temasına uygun stil.
- **Kaldır/sıfırla:** foto/avatar silinir, baş harfe döner.

## 8. Odalar

- **Oluşturma:** "Oda oluştur" → 10000000–99999999 arası, **o an aktif hiçbir odayla çakışmayan** rastgele 8 haneli kod. Oluşturan **oda sahibi** olur.
- **Katılma:** kod girerek ya da davetten "Katıl" ile. Oyun sürerken katılan kişi **o oyuna katılamaz**: "Oyun devam ediyor" bekleme ekranında skor/çekilen sayılar gibi genel bilgiyi görür, **Tabu kartını (gerçek ya da maskeli) hiç görmez**, Tabu'da `SeenCards`'a yazılmaz. Oyun bitip lobiye dönülünce bir sonraki oyunun kurulumuna katılır. (Tombala'da kart seçimi sürerken gelen kişi kart alıp oynayabilir.) Oyun sırasında takım listeleri değişmez. *(benim kararım)*
- **Tek oturum:** bir hesap aynı anda yalnızca bir odada ve bir bağlantıda olur. Yeni cihaz/sekmeden bağlanılırsa eski bağlantı "Başka bir cihazdan bağlandın" mesajıyla kapatılır, oyuncu yerini yeni bağlantıyla sürdürür. Başka bir odaya girmek önceki odadan çıkarır. *(benim kararım)*
- **Kapasite:** oda başına en fazla 20 kişi. *(benim kararım)*
- **Oyun seçimi ve geçiş:** oda bir gruptur. Oda sahibi lobide oyunu seçer (Tabu/Tombala) ve başlatır. **Lobi oyunlardan bağımsızdır:** oyuna özel her şey (Tombala kart seçimi, Tabu takımları ve ayarları) oyun başlatıldıktan sonra oyunun kendi ilk aşamasında yapılır; oyunlar birbirini ve ileride eklenecek oyunları engellemez. *(kullanıcının kararı)* Oyun bitince herkes lobiye döner; oda sahibi aynı ya da başka oyunu başlatabilir. Tabu takımları lobiye dönüşte korunur.
- **Bağlantı kopması:** oyuncunun yeri 2 dk tutulur; geri gelirse kaldığı yerden devam eder (kartları, takımı vs.).
- **Sahiplik devri:** oda sahibi çıkarsa (ya da 2 dk dönmezse) sahiplik odaya en erken katılmış kişiye geçer.
- **Kapanma:** odada bağlı kimse kalmazsa 5 dk sonra oda bellekten silinir.
- **Oyuncu kartı:** odadaki herkesin fotoğrafı/adı görünür. Başkasının fotoğrafına dokununca: profil özeti + "Arkadaş ekle" (zaten arkadaşsa/istek bekliyorsa durumu gösterir).

## 9. Arkadaşlar ve davetler

- **Ekleme:** (a) "Arkadaş ekle" ekranında `ad#ID` girerek (ad ve ID birlikte eşleşmeli), (b) odada oyuncunun fotoğrafından.
- **İstek/kabul:** istek gider; karşı taraf kabul ya da reddeder. Kabul edilince iki taraf da arkadaş. Arkadaşlıktan çıkarma var. Bekleyen gelen istekler rozetle gösterilir.
- **Çevrimiçi durumu:** SignalR bağlantısına göre; arkadaş listesinde çevrimiçi / odada / çevrimdışı.
- **Davet:** odadaki **herkes** "Davet et" ile çevrimiçi arkadaşlarından birini davet edebilir. Davet, sitedeki kişiye anlık bildirim olarak düşer; "Katıl" doğrudan odaya sokar. Davet 2 dk sonra geçersizleşir.

## 10. Tabu

### Kurulum (oyun başlayınca ilk aşama)
- En az **4 kişi**, en az **2 takım**, her takımda en az 2 kişi. En fazla 4 takım. *(üst sınır benim kararım)*
- Oda sahibi takım **adlarını** ve **renklerini** (tema paletinden ~8 renk) belirler.
- Takım oluşturma (kullanıcının seçimi): her oyuncu kendi hesabından istediği takıma geçebilir; oda sahibi **"Rastgele oluştur"** butonuyla herkesi takımlara dengeli ve rastgele dağıtabilir. Ek olarak oda sahibi tek tek oyuncu taşıyabilir. *(taşıma benim kararım)*
- Oda sahibi ayarları: tur süresi (varsayılan 60 sn), pas hakkı (varsayılan 3), bitiş koşulu: **hedef puan** (varsayılan 30) **veya** tur sayısı (varsayılan 5).

### Akış
- Bir **anlatım** = bir anlatıcının süresi. Takımlar sırayla anlatır; her takımın içinde anlatıcılık sırayla döner. Tüm takımlar birer anlatım yapınca bir **tur** biter.
- Kartı **görenler:** anlatıcı ve **rakip takımların tümü** (3–4 takımlıda hepsi). Kart: ana kelime + 5 yasaklı kelime.
- **Anlatıcının takım arkadaşları:** her zaman aynı sabit kalıbı görür (`✱✱✱✱✱` başlık + 5 satır `✱✱✱✱✱`); yıldız sayısı kelimeyle ilişkisizdir. Gerçek kelime bu kişilerin cihazına **hiç gönderilmez**.
- **Anlatıcı butonları:** "Doğru" (+1) ve "Pas" (puan değişmez, anlatım başına sınırlı). Her ikisi yeni karta geçer.
- **Tabu butonu:** rakip takımlardaki herkeste büyük kırmızı buton. Basılınca −1 ve yeni kart. Aynı kart için birden fazla basış **tek ceza** sayılır (sunucu kart başına tekilleştirir). Anlatıcının telefonu titrer.
- Sesli tahmin; sitede tahmin yazma alanı yok.
- **Süre:** sunucu tutar; istemciler sunucu zamanına göre geri sayım gösterir.
- **Anlatım sonu özeti:** bilinen, pas geçilen ve tabu olan kartlar; o anlatımın puanı. Ardından sıradaki anlatıcı "Hazırım" der ve süre başlar.
- **Anlatıcı bağlantısı koparsa:** süre en fazla 30 sn durur; dönmezse anlatım biter, sıra sonrakine geçer. *(benim kararım)*
- **Bitiş:** hedef puana ulaşan takım, o turun sonunda kazanır (tur eşitliği için tur tamamlanır; eşitlikte en yüksek puan, yine eşitse berabere). Tur sayısı modunda son turdan sonra en yüksek puan kazanır.

### Kelime tekrarı olmaması (kritik)
- Kart ekrana geldiği **anda**, odadaki o anki **tüm oyuncular** için `SeenCards(UserId, CardId, SeenAt)` tablosuna yazılır (tur sonu beklenmez). Sunucu yeniden başlasa da kayıt kalır.
- Yeni kart: odadaki oyunculardan **hiçbirinin görmediği** kartlar arasından kriptografik rastgele (`RandomNumberGenerator`) seçilir.
- Bu kümede kart kalmazsa: odadaki oyuncuların görme kayıtlarının en eski olduğu kartlar yeniden havuza girer (en az görülen/en eski görülen öncelikli).
- Oyun içi ek koruma: aynı oyunda verilmiş kart, havuz sıfırlansa bile o oyun bitene kadar tekrar verilmez.

### Kelime havuzu
- İlk sürüm: **~2000 kart**, Türkçe, her kartta 1 ana kelime + 5 yasaklı kelime.
- Kaynak: TDK sözlüğünde yer alan, günlük hayatta bilinen kelimeler ve kavramlar. Kategoriler dengeli: ev/eşya, yemek/içecek, meslekler, yerler, doğa/hayvanlar, spor, ulaşım, duygular/kavramlar, okul/iş, eğlence/kültür, deyimler/ikilemeler. Özel isim (kişi/marka) yok.
- Kalite kuralları: ana kelime tek başına anlamlı ve anlatılabilir; yasaklı kelimeler ana kelimeyi anlatmanın **en bariz** yolları; ana kelimenin kökü/türevi yasaklılarda tekrar edilmez (zaten yasak); yinelenen ana kelime yok; yazım TDK'ya uygun.
- Kartlar elle seçilir ve gözden geçirilir; otomatik üretip geçilmez. **Kartları yapıcı (Claude) yazar**, kategori kategori partiler hâlinde; her parti bir kalite kontrolünden (tekrar, yazım, yasaklı kelime uygunluğu) geçer. Önce ~50 kartlık bir örnek kullanıcıya gösterilir ve üslup ona göre ayarlanır; dosyanın tamamı da kullanıcının incelemesine açıktır ama her kart için onay beklenmez. Kart yazımı oyun mantığından bağımsız ilerler; oyun önce daha küçük bir havuzla test edilebilir, yayına ~2000 kartla çıkılır. *(benim kararım)*
- Depoda JSON tohum dosyası (`api/.../Data/taboo-cards.tr.json`); uygulama başlarken DB'ye eksik olanları ekler (idempotent). Sonradan kart eklemek = dosyaya eklemek.

## 11. Tombala

### Kart
- Gerçek Türk tombala kartı düzeni: **3 sıra × 9 sütun**, her sırada **5 sayı**, toplam 15 sayı (1–90). Sütunlar onluk aralıklara göre (1–9, 10–19, …, 80–90), sütun içinde sayılar yukarıdan aşağı artan.
- Kartlar sunucuda kriptografik rastgeleyle üretilir; aynı oyunda iki özdeş kart olmaz.
- Oyun başlatılınca önce **kart seçimi** aşaması gelir: oyuncular **kişi başı en fazla 6 kart** alır (al/çıkar/yenile). Oda sahibi de kart alıp oynayabilir. Oda sahibi "Çekilişi başlat" deyince kartlar kilitlenir; kart almamış olan o eli izler. *(kullanıcının kararı: kart lobide değil oyunda alınır)*
- Arayüz gerçek bir tombala kartına benzer (Oyun Masası teması).

### Çekiliş
- Oyun başında 1–90 kriptografik rastgele karıştırılır; sırayla çekilir. Oyun içinde **tekrar imkânsız**.
- Sayıyı **yalnızca oda sahibi** çeker. Çekilen son sayı büyük gösterilir, tüm çekilenler listesi açılabilir; her çekimde kısa titreşim.
- Her çekimden sonra çek butonu **3 sn** kilitli kalır (herkesin görüp işaretleyebilmesi için). *(benim kararım)*

### İşaretleme
- Oyuncu sayıya **kendisi dokunarak** işaretler (geri alabilir). Yalnızca **çekilmiş** sayılar işaretlenebilir; sunucu doğrular.
- **Geç işaretleme serbest (kullanıcının seçimi, "A"):** çekilmiş her sayı oyunun herhangi bir anında işaretlenebilir. Geç fark eden yalnızca yarışı kaybetme riskini alır; aşama hâlâ kazanılmamışsa butonu çıkar ve talep geçerlidir.

### Aşamalar: 1. Çinko → 2. Çinko → Tombala
- **1. Çinko:** kartlarından birinde herhangi bir sırayı tamamen işaretlemiş olmak.
- **2. Çinko:** aynı kartta herhangi **iki** sırayı tamamlamak.
- **Tombala:** bir kartın 15 sayısının tamamı işaretli.
- Buton: oyuncunun işaretleri, **henüz kazanılmamış** bir aşamayı karşılıyorsa ilgili buton ("1. Çinko!" / "2. Çinko!" / "Tombala!") çıkar. Sunucu her talepte işaretlerin çekilmiş sayılarla tutarlı olduğunu ve aşamayı gerçekten karşıladığını doğrular.
- **Bir kez kazanılır:** bir aşama ilan edildikten sonra, **sonraki çekimlerde** o aşamayı tamamlayan kişiye buton çıkmaz.
- **Eşzamanlılık:** aynı çekim aralığında (iki çekim arasında) aynı aşamaya hak kazanan herkes ilan edebilir ve **hepsi kazanır**. Aralık, yeni sayı çekilince kapanır.
- **Çekiliş kilidi:** bir oyuncuya bir aşama için buton **ilk kez** çıktığında 15 sn'lik geri sayım başlar; bu süre boyunca oda sahibi yeni sayı çekemez. Süre dolarsa buton **kaybolmaz** ama artık çekilişi kilitlemez; aşama hâlâ kazanılmamışsa oyuncu sonradan basıp kazanabilir. Aynı oyuncu aynı aşama için çekilişi ikinci kez kilitleyemez (işaret kaldırıp yeniden koymak kilidi yenilemez). Böylece kimse oyunu süresiz durduramaz.
- **Aşama atlama:** tek bir çekimle birden fazla aşama karşılanırsa (örn. 1. ve 2. çinko aynı anda), oyuncu her biri için hak sahibidir; buton(lar) ilgili tüm aşamaları talep eder.
- **Bitiş:** Tombala ilan edilen çekim aralığı kapandığında oyun biter.
- **Kazanan ekranı:** her aşamada kim, hangi kartla kazandı; kazanan kart vurgulu gösterilir.

## 12. Görsel tasarım

- **Seçilen yön: "B · Oyun Masası"** — krem kâğıt zemin (hafif nokta dokusu), koyu kahve mürekkep rengi metin ve çizgiler, tuğla kırmızısı ve masa yeşili vurgular, sert ofset gölgeli kart/buton (kutu oyunu hissi). Başlıklar serif (Fraunces), gövde sans (Inter). Referans maket: `.superpowers/brainstorm/672-1796742097/content/visual-style.html` (B kartı).
- İnşaya başlarken depo köküne bu yönü token'larıyla tanımlayan bir `DESIGN.md` yazılır; tüm ekranlar ona uyar.
- Mobil öncelikli; büyük dokunma alanları (Tabu ve çinko butonları özellikle büyük); titreşim API'si destekleyen cihazlarda kullanılır.
- Bekleme durumları tema dilinde: sunucu soğuk açılışında "Masa hazırlanıyor…".
- Hareket: amaca hizmet eden, kısa (kart çevirme, sayı çekme). `prefers-reduced-motion` desteklenir.

## 13. Ekranlar (özet)

Giriş · Kayıt · Ana sayfa (Oda oluştur / Koda katıl / arkadaşlar) · Profil ve ayarlar (foto, avatar seçici, çıkış) · Arkadaşlar (liste, istekler, ad#ID ile ekle) · Oda lobisi (oyuncular, oyun seçimi, davet) · Tabu oyun ekranı (takım kurulumu, anlatıcı / rakip / takım arkadaşı görünümleri, anlatım özeti, bitiş) · Tombala oyun ekranı (kart seçimi, kartlar, son sayı, çekilenler, aşama butonları, oda sahibi çek butonu, kazanan ekranı) · Davet bildirimi.

## 14. Yapıcıya bırakılanlar

- Klasör/proje iç yapısı, state yönetimi kütüphanesi, router seçimi, test araçları.
- SignalR mesaj şeması ve DTO'lar (kişiye özel görünüm ilkesine uyarak).
- EF Core şeması ayrıntıları ve migration'lar.
- 24 avatarın çizimi (özgün, temaya uygun).
- Render/Vercel/Supabase/UptimeRobot kurulum adımları ve ortam değişkenleri (kurulum kullanıcıyla birlikte yapılır).
- Güvenlik denetimi (cloudflare-security-audit skill'i) ilk sürüm tamamlanınca.
