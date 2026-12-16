# Ben Kimim Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fun Box'a "Ben Kimim" oyununu eklemek. Her oyuncunun kafasında herkesin gördüğü ama kendisinin göremediği bir avatar vardır. Oyuncu sesli sorular sorar, tahtasından kişi indirir ve kim olduğunu tahmin eder.

**Architecture:**
- **Avatarlar:** Depodaki bir Node programı, kendi çizdiğimiz parçalardan 64 SVG üretir. Aynı program iki katalog da yazar:
  - web için `catalog.json`
  - sunucu için C# kaynak dosyası `BenKimimCatalog.g.cs`
- **Sunucu:** `Games/BenKimim` altında bellekte tutulan bir oturum. Görevleri:
  - dengeli çekim, sıra, 150 sn süre
  - 3 sn tahmin gerilimi
  - puan, kart indirme, sohbet
  - Oyuncunun kendi kafasındaki kişi ona gönderilen görünümde hiç bulunmaz.
- **Web:** `games/ben-kimim` altında ekranlar. Ek olarak:
  - tarayıcıda üretilen gerilim sesleri (Web Audio)
  - WAAPI ile titreme

**Tech Stack:** ASP.NET Core 10 + SignalR, xUnit + FakeTimeProvider + Testcontainers; React 19 + Vite + TS + Tailwind v4, vitest + Testing Library; Node (avatar üretici); Playwright (yerel deneme).

**Spec:** `docs/superpowers/specs/2026-12-16-ben-kimim-design.md`

## Global Constraints

- **Kimlik:**
  - Anahtar `ben-kimim`, ad "Ben Kimim".
  - Tanım: "Herkes kafandakini görüyor, bir tek sen bilmiyorsun. Sor, ele, bul."
  - Rozet `[2, 8]`. En az 2, en çok 8 oyuncu.
- **Kurulum:**
  - El sayısı ∈ {3, 5, 7, 9, 11, 13}, varsayılan 5.
  - Sohbet açık/kapalı, varsayılan açık.
  - Ayarlar oda belleğinde hatırlanır.
- **Tahta:**
  - 2–3 oyuncu → 24, 4–6 → 28, 7–8 → 32. Havuz 64.
  - Herkeste aynı sıra, her el yeniden karıştırılır.
  - Kafalar tahtadan, birbirinden farklı seçilir.
- **Dengeli çekim:**
  - Evet/hayır özellikleri her biri tahtanın %30–70'inde olmalı: kadın/erkek, yaşlı, gözlük, şapka, sakal-ya-da-bıyık, küpe.
  - Her saç rengi (siyah, kahverengi, sarı, kızıl, beyaz) tahtada en az 2 kez geçmeli.
  - En çok 200 deneme, sonra en az kuralı bozan çekim alınır.
- **Süreler:**
  - Sıra 150 sn. Son 20 sn'de süre kırmızı olur.
  - Tahmin gerilimi 3 sn. Bu sırada sıra süresi işlemez.
  - Sonuç anı ekranda 1,8 sn görünür.
- **Soru sayısı:** Sıranın oyuncuya kaç kez geldiğidir. Her sıra başlarken +1 olur: Atla, süre dolması ve o sırada tahmin dahil.
- **Puan:**
  - Doğru: `max(4, 10 − soru) + (elde ilk doğru ? 2 : 0)`.
  - Yanlış: 0 ve o elden elenir.
  - Ayrılan: o elden 0.
- **Sohbet:**
  - En çok 120 karakter, kişi başı saniyede en çok 1 mesaj.
  - Son 50 mesaj saklanır.
  - Odadaki herkes yazabilir. Kapalıysa hiç görünmez.
- **Gizlilik:**
  - Oyuncunun kendi kafası, `playing` aşamasında o oyuncu "playing" durumundayken görünümünde yer almaz.
  - Tahmin sonucu 3 sn dolmadan kimseye gitmez.
  - İndirilenler yalnızca sahibine gider.
- **Ses:** Yalnızca tahmin edende çalar. Titreme, titreşim ve sonuç gösterimi herkese.
- **Ortak kodda değişmesine izin verilenler, yalnızca bunlar:**
  - `Program.cs` kayıt satırı
  - `Room.tsx` / `Room.test.tsx` kayıt satırları
- **Dil ve araçlar:**
  - Kullanıcıya görünen metinler Türkçedir.
  - Commit mesajları İngilizcedir ve Claude imzası taşımaz.
  - prettier çalıştırılmaz. vitest PowerShell üzerinden çalıştırılır.
  - API testleri için Docker Desktop açık olmalıdır.
- **Görünüm:**
  - Sitenin renkleri kullanılır: mürekkep `#2a2118`, kâğıt `#f4ecdc`, kart `#fffaf0`, brick `#b8432f`, felt `#1f5c45`, mustard `#d9a441`, plum `#6d3b5e`, sea `#2d5f7a`, olive `#5f6b2d`.
  - `index.css` değiştirilmez. Animasyonlar `element.animate` ile yapılır.

## Review Focus

1. **Kendi kafasının sızması:** Oyun sırasında bir oyuncunun RoomState JSON'unda kendi avatar kimliği hiçbir yerde geçmemeli.
   - Tahta listesi hariç; orada herkesinki zaten var.
   - Test: Task 5 `OwnHead_NeverInOwnState`.
2. **Sonucun gerilimden önce sızması:** Tahmin sonrası 3 sn içinde hiçbir görünümde sonuç, puan ya da durum değişikliği olmamalı. → Task 5 `GuessResult_HiddenDuringSuspense`.
3. **Sıradaki oyuncu odadan çıkar:** Sıra 150 sn beklemeden bir sonraki oyuncuya geçmeli, el kilitlenmemeli. → Task 4 `TurnPlayerLeaves_TurnMovesOn`.
4. **Süre dolduğu anda gelen Atla ya da Tahmin:** Eski sıra numarasıyla gelen eylem "Sıra geçti." almalı ve ikinci kez sayılmamalı. → Task 3 `StaleTurn_Refused`.
5. **Onaya ya da Atla'ya çift dokunma:** Tek eylem gönderilmeli. → Task 8 `confirm and skip send once`.

---

### Task 1: Avatarlar: üretici, katalog, onay sayfası

Bu görev kullanıcı onayıyla biter (Adım 6). Onay gelmeden sonraki görevlere geçilmez.

**Files:**
- Create:
  - `web/scripts/ben-kimim-avatars/parts.mjs`: SVG parça çizen saf fonksiyonlar.
  - `web/scripts/ben-kimim-avatars/catalog.mjs`: 64 kişinin elle yazılmış listesi.
  - `web/scripts/ben-kimim-avatars/build.mjs`
- Generated (commit edilir):
  - `web/src/games/ben-kimim/avatars/b01.svg … b64.svg`
  - `web/src/games/ben-kimim/avatars/catalog.json`
  - `api/FunBox.Api/Games/BenKimim/BenKimimCatalog.g.cs`
- Test: `web/src/games/ben-kimim/avatars/catalog.test.ts`

**Interfaces — Produces:**
- **Katalog kaydı (JSON ve TS):**
  ```ts
  type BkAvatar = {
    id: string; name: string; gender: 'k' | 'e'; age: 'genc' | 'yasli'
    hair: 'kel' | 'kisa' | 'uzun' | 'kivircik' | 'topuz'
    hairColor: 'siyah' | 'kahve' | 'sari' | 'kizil' | 'beyaz' | null   // null yalnız kel
    glasses: boolean; hat: boolean; beard: boolean; mustache: boolean; earrings: boolean
    skin: 0 | 1 | 2 | 3 | 4; shirt: 'brick' | 'felt' | 'mustard' | 'plum' | 'sea' | 'olive'
  }
  ```
  - Kimlikler `b01..b64`.
- **C#:**
  ```
  public sealed record BkAvatar(string Id, string Name, string Gender, string Age, string Hair, string? HairColor,
      bool Glasses, bool Hat, bool Beard, bool Mustache, bool Earrings, int Skin, string Shirt)
  { public bool FacialHair => Beard || Mustache; }
  public static partial class BenKimimAvatars { public static readonly BkAvatar[] All; }
  ```
  - `BenKimimAvatars.All` üretilen dosyadadır. Elle yazılan kısım Task 2'de.
- **Komut:** `node web/scripts/ben-kimim-avatars/build.mjs [sheetPath]`. Dosyaları yazar; `sheetPath` verilirse 64 avatarlık onay sayfasını (tek HTML, SVG'ler içine gömülü) oraya yazar.

**Çizim yönü:**
- **Çerçeve:** viewBox `0 0 120 140`. Baş ve omuzlar, karşıdan. Baş merkezi aynı yerde, omuzlar alttan taşar.
- **Arka plan:** Kâğıt rengi düz zemin.
- **Çizgi:** Mürekkep, 3 birim kalınlık, yuvarlak uçlar. Dolgular düz, gölgesiz.
- **Yüz:**
  - Nokta gözler, kaş, küçük gülümseme. Yaşlılarda alın ve göz kenarı çizgileri.
  - Ten 5 ton, açıktan koyuya, birbirinden belirgin.
  - Yüz biçimi çeşitlendirilir (oval, yuvarlak, köşeli), ama soru olarak sorulmaz.
- **Saç rengi:** Açıklık farkları belirgin olur ki renk körlüğünde de ayrılsın. Yaklaşık değerler:
  - siyah `#2b2622`, kahve `#6b3f22`, sarı `#f0c64a`, kızıl `#d4562a`, beyaz `#ece8df`
  - Kahve ile kızıl, açıklıkta en az 20 birim (L\*) ayrı olmalı.
- **Büyük özellikler**, küçük boyutta seçilsinler diye:
  - **Gözlük:** Kalın siyah çerçeve.
  - **Şapka:** Kasket, bere ya da fötr, renkli. Saç kenardan görünür ki rengi sorulabilsin.
  - **Küpe:** Büyük halka.
  - **Bıyık:** Belirgin.
  - **Sakal:** Çeneyi kaplar.
- **Kıyafet:** Sitenin 6 renginden, yakası belli.

- [ ] **Step 1: Failing tests** (`catalog.test.ts`, `catalog.json`'u import eder; C# dosyasını `fs` ile okur, cwd `web`)
  - `has 64 avatars with unique ids b01..b64 and unique names`
  - `half are women`: 32 `k`, 32 `e`.
  - `every avatar has its svg`: `import.meta.glob('./*.svg')` 64 anahtar verir.
  - `traits are consistent`:
    - `hairColor===null` ancak `hair==='kel'` ise.
    - `hat` ise `hair!=='kel'`.
    - `beard` ve `mustache` yalnız `e`'de.
    - `beyaz` saç yalnız `yasli`'da.
  - `each yes/no trait is on 30–50% of the pool`: yasli, glasses, hat, facialHair (beard‖mustache), earrings: her biri 19..32 arası.
  - `each hair color on at least 8 avatars, each skin tone on at least 10`
  - `trait combinations are unique`: `[gender, age, hair, hairColor, glasses, hat, beard, mustache, earrings]` 64 farklı dizi.
  - `server catalog matches`: `../api/FunBox.Api/Games/BenKimim/BenKimimCatalog.g.cs` içindeki `new("bNN", "Ad", …)` satırları JSON'daki id ve adlarla sıra dahil aynı.
- [ ] **Step 2:** `npx vitest run src/games/ben-kimim/avatars` → FAIL (catalog.json yok).
- [ ] **Step 3:** Parçaları, katalogu ve üreticiyi yaz. Çalıştır: `node web/scripts/ben-kimim-avatars/build.mjs <scratchpad>/bk-sheet.html`.
  - Adlar Türkçe ve benzersizdir: 32 kadın, 32 erkek.
  - Sözel ipucu vermemeli; örneğin "Sarı" adlı bir kişi olmaz.
- [ ] **Step 4:** Testler PASS.
- [ ] **Step 5: Görsel kontrol.**
  - Onay sayfasını Playwright ile iki boyutta ekran görüntüsü al ve bak: 75 px (telefon tahtası) ve 150 px.
  - Kontrol listesi:
    1. 75 px'te gözlük, şapka, küpe, bıyık ve sakal seçiliyor.
    2. Beş saç rengi birbirinden ayrılıyor.
    3. Yaşlı/genç ayrılıyor.
    4. Hiçbir iki avatar ilk bakışta karışmıyor.
    5. Yüzler sevimli ve tutarlı.
  - Sorunları parçalarda ya da katalogda düzelt, tekrar üret.
- [ ] **Step 6: Kullanıcı onayı (DUR).**
  - Onay sayfasını özel (private) bir artifact olarak yayınla. Önce `guide` çağrılır.
  - Bağlantıyı kullanıcıya ver ve sor: hangileri değişsin?
  - İstenen değişikliklerle 3–5. adımları tekrarla. Açık onay gelince devam et.
- [ ] **Step 7: Commit** `feat: ben kimim avatars and catalog`

### Task 2: Sunucu: katalog yardımcıları ve dengeli çekim

**Files:**
- Create: `api/FunBox.Api/Games/BenKimim/BenKimimAvatars.cs`
- Test: `api/FunBox.Api.Tests/BenKimimAvatarsTests.cs`

**Interfaces:**
- **Consumes:** Task 1 `BkAvatar`, `BenKimimAvatars.All`.
- **Produces** (`BenKimimAvatars` partial sınıfının elle yazılan kısmı):
  - `static int BoardSize(int players)`: 2–3 → 24, 4–6 → 28, 7–8 → 32.
  - `static BkAvatar? Find(string id)`
  - `static (List<string> Board, List<string> Heads) Draw(int players, Func<int,int> random)`
    - `random(n)` 0..n−1 verir.
    - `Board` karışık sıradadır. `Heads[i]`, i. oyuncunun kafasıdır; hepsi farklıdır ve hepsi `Board` içindedir.
  - `static int Violations(IReadOnlyList<BkAvatar> board)`: kaç kural bozuluyor. 0 = dengeli.

- [ ] **Step 1: Failing tests**
  - `BoardSize_ByPlayers`: 2→24, 3→24, 4→28, 6→28, 7→32, 8→32.
  - `Draw_BoardFromCatalog_HeadsDistinctOnBoard`: 8 oyuncu, 50 farklı tohum (`new Random(seed).Next`):
    - Board 32 tekil kimlik, hepsi katalogda.
    - Heads 8 tekil, hepsi Board'da.
  - `Draw_IsBalanced`: 2, 5 ve 8 oyuncu × 200 tohumda `Violations(board)==0`.
  - `Draw_NeverStuck`: `random = _ => 0` ile de geçerli bir sonuç döner ve istisna atmaz.
  - `Violations_CountsBrokenRules`: katalogdan yalnız gözlüklü 24 avatar seçilirse `Violations > 0`.
- [ ] **Step 2:** `dotnet test api/FunBox.Api.Tests --filter BenKimimAvatarsTests` → FAIL (derlenmez).
- [ ] **Step 3:** Uygula.
  - Fisher–Yates ile katalogu karıştır, ilk `BoardSize` tanesini al.
  - 200 deneme yap; ilk `Violations==0`'da dur, yoksa en az bozan çekimi seç.
  - Kafalar: tahtayı tekrar karıştırıp ilk `players` tanesi.
- [ ] **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(api): ben kimim balanced draw`

### Task 3: Oturum: kurulum, el, sıra, süre

**Files:**
- Create:
  - `api/FunBox.Api/Games/BenKimim/BenKimimViews.cs`
  - `BenKimimSession.cs`
- Test:
  - `api/FunBox.Api.Tests/BenKimimTable.cs`
  - `BenKimimSessionTests.cs`

**Interfaces:**
- **Consumes:** Task 2 `Draw`, `BoardSize`.
- **Produces:**
  - `record BkPlayer(UserDto User, bool Connected)`
  - `record BkSettings(int Hands, bool Chat)`: `Default = new(5, true)`, `HandOptions = [3,5,7,9,11,13]`.
  - **Kurucu:**
    ```
    BenKimimSession(Func<Guid> hostId, Func<IReadOnlyList<BkPlayer>> players, TimeProvider time,
        BkSettings? remembered, Action<BkSettings> remember,
        Func<IReadOnlyList<Guid>, List<Guid>>? order = null, Func<int,int>? random = null)
    ```
  - **Sabitler:** `TurnTime = 150 sn`, `SuspenseTime = 3 sn`, `MinPlayers = 2`, `MaxSeats = 8`.
  - **Aşamalar:** `setup → playing → handOver → … → finished`.
  - **Eylemler:**

    | Eylem | Yük | Kim / ne zaman |
    |---|---|---|
    | `settings` | `{hands, chat}` | oda sahibi, setup |
    | `seat` | `{user, seated}` | oda sahibi, setup (Son Kart'taki oturtma mantığı, kod ayrı) |
    | `begin` | `{}` | oda sahibi, setup |
    | `skip` | `{hand, turn}` | sıradaki oyuncu, playing |
    | `guess` | `{hand, turn, avatar}` | sıradaki oyuncu (Task 4) |
    | `flip` | `{hand, avatar, down}` | oyuncu (Task 4) |
    | `chat` | `{text}` | odadaki herkes (Task 4) |
    | `next` | `{hand}` | oda sahibi, handOver |

  - **Görünüm (`BenKimimViews.cs`):**
    ```
    BkView(string Stage, bool IsHost, bool IsPlayer, BkSettings Settings,
           List<UserDto> Candidates, List<Guid> Seated,             // yalnız setup
           int Hand, List<string> Board, List<BkSeat> Seats,
           Guid? TurnUser, int Turn, int? RemainingMs,
           List<string> Down, BkGuessView? Guess, BkResultView? LastResult,
           List<BkChatView>? Chat)                                   // Chat null = kapalı
    BkSeat(UserDto User, string? Avatar, string Status, int Questions, int HandPoints, int Total, bool Connected)
           // Status ∈ playing|found|out|left
    BkGuessView(Guid User, string Avatar, int RemainingMs)
    BkResultView(int Seq, Guid User, string Avatar, bool Correct, int Points)
    BkChatView(int Id, Guid User, string Text)
    ```
    - `Seats` oyun sırasındadır.
    - **`BkSeat.Avatar` kuralı:** İzleyen ve diğer oyuncular için herkesinki doludur. Sahibi için yalnızca kendi durumu `found`/`out` iken ya da `handOver`/`finished` aşamasında doludur.
    - `Turn` her yeni sırada artan sayaçtır.
    - `RemainingMs` yalnız `playing` aşamasında ve gerilim yokken doludur.
  - **El başlangıcı:**
    - El oyuncuları = oturtulanlardan odada olanlar.
    - `Draw(n)` çekilir. Durumlar `playing`, `Questions` ve `HandPoints` 0 olur.
    - Başlayan: el `h` için el oyuncularından `(h−1) mod n` sıradaki.
  - **Sıra başlangıcı:** `Questions[turnUser]++`, `_turnEnds = now + 150 sn`, `Turn++`. Sıra yalnız `playing` durumundaki oyuncular arasında döner.
  - **El sonu:** `playing` durumunda kimse kalmayınca aşama `handOver`. Son elden sonra `next` → `finished`.
  - **Hata metinleri (birebir):**
    - "Bunu yalnızca oda sahibi yapabilir."
    - "Geçersiz ayar."
    - "En az 2 kişi gerekli."
    - "Oyun başladı."
    - "Oyun başlamadı."
    - "Bu oyunda oynamıyorsun."
    - "El bitti."
    - "Sıra sende değil."
    - "Sıra geçti."
    - "Tahmin sürüyor."
    - "Oyun bitti."
    - "Odada değilsin."
    - "Bilinmeyen işlem."
- **Test masası (`BenKimimTable`):**
  - Ev sahibi ve `p1..pN` oyuncularını kurar.
  - `order` kimliği değiştirmez; `random` tohumlu `Random(1)`.
  - Yardımcılar:
    - `Begin(settings?)`, `Skip(u)`, `Guess(u, avatarId)`, `Flip(u, id, down)`, `Chat(u, text)`, `Next()`
    - `TimeUp()`: 150 sn ilerletip `Tick`.
    - `Reveal()`: 3 sn ilerletip `Tick`.
    - `HeadOf(u)`: oyun başladıktan sonra odaya giren bir izleyicinin (`watcher`) görünümünden okunur. İzleyici herkesin kafasını görür. Oturuma test için iç üye eklenmez, csproj'a dokunulmaz.
    - `V`, `View(u)`

- [ ] **Step 1: Failing tests**

  **Kurulum**
  - `Settings_HostOnly_Remembered`:
    - `{hands:9, chat:false}` saklanır.
    - `hands:4` → "Geçersiz ayar."
    - Oyuncu ayar değiştirirse → oda sahibi metni.
  - `Begin_NeedsTwo`: 1 bağlı → "En az 2 kişi gerekli."
  - `Seats_AtMostEight`: 10 bağlı kişide 8'i `Seated` olur. Oda sahibinin kaldırdığı yerine sıradaki girer.
  - `LateJoiner_Spectates`: `IsPlayer=false`. Herkesin `Avatar`'ı dolu, `Down` boş.

  **El**
  - `Board_SizeByPlayers`: 3 kişi → 24, 5 → 28, 8 → 32. Herkesin `Board`'u aynı dizi.
  - `Heads_Distinct`: her koltuğun kafası farklı ve tahtada.
  - `Starter_RotatesEachHand`: el 1 host ile, el 2 p1 ile başlar.

  **Sıra**
  - `Skip_PassesTurn_CountsQuestion`:
    - Başta host `Questions=1`.
    - Skip → `TurnUser=p1`; p1 `Questions=1`.
    - İki tam tur sonra host 2.
  - `Skip_NotYourTurn` → "Sıra sende değil."
  - `StaleTurn_Refused`: `TimeUp()` sonrası eski `turn` ile skip → "Sıra geçti." Soru sayısı değişmez.
  - `TimeUp_PassesTurn_CountsQuestion`: `RemainingMs` 150000. Süre dolunca sıra geçer; sonraki sıra sahibinin `Questions` değeri 1 artar.
  - `Turns_SkipFinishedPlayers`: found/out olan oyuncuya sıra gelmez (Task 4 tahminiyle kurulur).

  **El sonu ve bitiş**
  - `HandOver_WhenNobodyPlaying`: herkes found/out → `handOver`. Herkese tüm `Avatar`'lar açılır.
  - `Next_StartsNewHand_NewBoard`: `Hand` 2 olur, durumlar `playing`, `Total`'lar korunur.
  - `LastHand_Next_Finishes`: 3 elli oyunda 3. elden sonra `next` → `finished`.
- [ ] **Step 2:** `dotnet test --filter BenKimimSessionTests` → FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(api): ben kimim session turns and hands`

### Task 4: Oturum: tahmin ve gerilim, puan, indirme, sohbet, ayrılanlar; modül kaydı

**Files:**
- Modify:
  - `api/FunBox.Api/Games/BenKimim/BenKimimSession.cs`
  - `api/FunBox.Api/Program.cs` (kayıt satırı)
- Create: `api/FunBox.Api/Games/BenKimim/BenKimimModule.cs` (`SonKartModule` biçiminde, anahtar `ben-kimim`)
- Test: `api/FunBox.Api.Tests/BenKimimSessionTests.cs`

**Kurallar:**
- **`guess`:**
  - Ancak sıradaki oyuncu yapabilir, geçerli `turn` ile.
  - Avatar tahtada olmalı; değilse "Bu kişi tahtada yok."
  - Gerilim başlar: `Guess = {user, avatar, remainingMs}`. Sıra süresi durur.
  - Gerilim sürerken gelen `skip`/`guess` → "Tahmin sürüyor."
- **Tick, `now ≥ revealAt`:**
  - Sonuç hesaplanır. `LastResult.Seq++`. Durum `found` ya da `out` olur, puan yazılır. `Guess = null`, sonraki sıra başlar.
  - Tahmin eden bu arada odadan çıkmış olsa da sonuç hesaplanır.
- **Puan:**
  - Doğru: `max(4, 10 − Questions) + (bu elde ilk doğru ? 2 : 0)`. `HandPoints` ve `Total`'a eklenir.
  - Yanlış: 0.
- **`flip`:**
  - El oyuncusu, `playing` aşaması, avatar tahtada olmalı.
  - `down:true` ekler, `false` kaldırır, tekrarlanabilir.
  - Sıra şartı yoktur. Gerilimde de çalışır.
  - Durumu `found`/`out` olan da yapabilir; zararsızdır.
- **`chat`:**
  - Ayar kapalıysa "Sohbet kapalı."
  - Metin kırpılır, boşsa "Bir şey yaz."; 120'den uzunsa "En fazla 120 karakter."
  - Aynı kişiden 1 sn dolmadan → "Biraz bekle."
  - Son 50 saklanır. Her aşamada çalışır.
- **Ayrılan:**
  - Odada olmayan el oyuncusunun durumu `left` olur, `HandPoints = 0`. Sırası ondaysa sıra hemen geçer.
  - Odadaki oturtulmuş oyuncu sayısı 2'nin altına düşerse aşama `finished` olur.
  - Geri dönen sonraki elde yeniden oynar; `Total`'ı korunur.
- **Bağlantısı kopan:** Oyuncu olarak kalır, sırası 150 sn bekler.

- [ ] **Step 1: Failing tests**

  **Tahmin**
  - `Guess_Correct_AfterSuspense`:
    - Host kendi kafasını tahmin eder.
    - Gerilim sırasında `Guess.User==host`, `LastResult==null`, host durumu `playing`.
    - `Reveal()` sonrası `found`. `HandPoints = 9 + 2 = 11` (ilk sıra, 1 soru, ilk bulan).
  - `Guess_Wrong_Out_Zero`: `out`, 0 puan, sonraki sırada atlanır.
  - `Score_FloorsAtFour_FirstBonusOnce`:
    - Bir oyuncu 8. sırasında doğru bilir → 4 (+2 ilk ise).
    - İkinci bulan +2 almaz.
  - `Guess_OnlyOnTurn_AndOnBoard`: sıra dışında → "Sıra sende değil."; tahtada olmayan → "Bu kişi tahtada yok."
  - `DuringSuspense_TurnFrozen`:
    - `skip` → "Tahmin sürüyor."
    - 150 sn geçse de sıra geçmez, ama gerilim 3 sn'de çözülür.
  - `GuesserLeavesDuringSuspense_StillResolves`
  - `OwnAvatar_ShownAfterResult`: found/out olunca sahibinin `Avatar`'ı dolar.

  **İndirme**
  - `Flip_DownAndUp_Private`:
    - Host 2 avatar indirir, birini kaldırır → host `Down` = 1 kimlik.
    - p1'in `Down`'u boş.
    - Tahtada olmayan kimlik → "Bu kişi tahtada yok."
  - `Flip_AnyTime_KeptOnReconnect`:
    - Sıra başkasındayken çalışır.
    - Bağlantı kopup gelince `Down` aynı.
    - Yeni elde boşalır.

  **Sohbet**
  - `Chat_LimitsAndRate`:
    - 121 karakter → "En fazla 120 karakter."
    - Hemen ikinci mesaj → "Biraz bekle."
    - 1 sn sonra kabul.
    - 51. mesajda ilk düşer.
  - `Chat_Off_HiddenAndRefused`: `Chat==null`; gönderim → "Sohbet kapalı."
  - `Chat_SpectatorCanWrite`

  **Ayrılma**
  - `TurnPlayerLeaves_TurnMovesOn`: sıradaki oyuncu odadan çıkar; bir sonraki eylem ya da Tick'te `TurnUser` sonraki olur, durumu `left`.
  - `BelowTwo_Finishes`: 2 kişilik oyunda biri çıkar → `finished`.
  - `Returner_PlaysNextHand_KeepsTotal`
- [ ] **Step 2:** FAIL.
- [ ] **Step 3:** Uygula. `Program.cs`'e `AddSingleton<IGameModule, BenKimimModule>()` ekle.
- [ ] **Step 4:** `dotnet test api/FunBox.Api.Tests` → tüm test projesi PASS.
- [ ] **Step 5: Commit** `feat(api): ben kimim guesses, scoring, flips, chat`

### Task 5: Hub testi

**Files:** Test: `api/FunBox.Api.Tests/BenKimimHubTests.cs` (`SonKartHubTests` biçiminde)

- [ ] **Step 1: Tests**
  - `OwnHead_NeverInOwnState`:
    - 3 kişi başlar.
    - Her oyuncunun aldığı ham RoomState JSON'unda, kendi kafa kimliği yalnızca `board` dizisinde geçer.
    - Bunu sunucudaki görünümden okunan diğer iki oyuncunun gördüğü kimlikle karşılaştır.
  - `GuessResult_HiddenDuringSuspense`:
    - Tahminden hemen sonra gelen yayında herkes için `lastResult` null ve tahmin edenin durumu `playing` olmalı.
    - Ham JSON'da `"found"` ve `"out"` geçmemeli.
  - `Flip_RoundTrip`: `flip` sonrası yalnız sahibinin yayınında `down` dolu.
- [ ] **Step 2:** PASS (oturum hazır). Değilse oturumda düzelt.
- [ ] **Step 3: Commit** `test(api): ben kimim hub privacy`

### Task 6: Web: türler, avatar bileşeni, kurulum

**Files:**
- Create (`web/src/games/ben-kimim/`):
  - `types.ts`
  - `fixtures.ts`
  - `avatars/index.ts`
  - `Portrait.tsx`
  - `BkSetup.tsx`
- Test:
  - `Portrait.test.tsx`
  - `BkSetup.test.tsx`

**Interfaces — Produces:**
- `types.ts`: Task 3 görünümünün TS karşılıkları (`BkView`, `BkSeat`, `BkGuess`, `BkResult`, `BkChat`, `BkSettings`) ve şu sabitler:
  - `TURN_MS = 150_000`, `HURRY_MS = 20_000`, `SUSPENSE_MS = 3_000`, `RESULT_MS = 1_800`
  - `HAND_OPTIONS = [3,5,7,9,11,13]`, `MAX_CHAT = 120`
- `avatars/index.ts`:
  - `AVATARS: BkAvatar[]`
  - `avatarSrc(id): string` (glob `?url`, mevcut `assets/avatars/index.ts` gibi)
  - `avatarName(id): string`
- `Portrait({ id, size, down?, hidden?, label? })`:
  - Resim ve altında ad.
  - `hidden` → "?" kartı, aria-label "Sen".
  - `down` → soluk, gri ve devrik (`rotateX`), ama adı okunur.
- `fixtures.ts`: `setupView()`, `playingView(over?)`, `myTurnView()`, `suspenseView()`, `handOverView()`, `finishedView()`; `me` host, `ayse`, `ali`.

- [ ] **Step 1: Failing tests**
  - `Portrait`:
    - Adı gösterir.
    - `hidden` → "?" ve "Sen" etiketi.
    - `down` → `data-down="true"`.
  - `BkSetup`:
    - Host 6 el seçeneğini görür; 9'a dokununca `settings {hands:9, chat:true}`.
    - Sohbet anahtarı `chat:false` gönderir.
    - 1 kişide "Oyunu başlat" pasif ve "En az 2 kişi gerekli." yazar.
    - 10 aday varken oturtma listesi görünür ve `seat` gönderir.
    - Oyuncu ise "Oyunu oda sahibi başlatacak." yazar.
    - Kural satırı birebir spec §3'teki metindir.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): ben kimim types, portraits, setup`

### Task 7: Web: oyun ekranı: sıra çubuğu, kafalar, tahta

**Files:**
- Create (`web/src/games/ben-kimim/`):
  - `TurnBar.tsx`
  - `Heads.tsx`
  - `Board.tsx`
  - `useFlips.ts`
  - `BkTable.tsx`
  - `useTurnTitle.ts`
- Test:
  - `TurnBar.test.tsx`
  - `Board.test.tsx`
  - `BkTable.test.tsx`

**Interfaces — Produces:**
- `TurnBar({ view, meId })`:
  - Akışta kendi yeri olan, `sticky top-0` bir şerittir.
  - Sıradakinin portresi ve "Sıra: Mert" yazar. Yanında `role="timer"` süre halkası ve "El 2/5" durur.
  - Sıra bendeyse felt yeşili zemin ve "Sıra sende!" olur; ilk görünüşte `animate` ile tek nabız atar.
  - Son 20 sn'de süre brick rengine döner.
- `Heads({ seats, turnUser, meId })`:
  - Yatay kaydırılabilir şerit. Benim yerimde `hidden` portre durur.
  - Sıradakinin çevresi vurgulanır.
  - Durum işaretleri: ✓ buldu, ✗ elendi, "ayrıldı".
- `useFlips(view)`: `{ down: Set<string>, toggle(id) }`.
  - İyimserdir: yerel değişiklik hemen görünür, `flip` gönderilir.
  - Sunucunun `Down` listesi gelince yerel bekleyenle uzlaşır.
  - Yeni elde sıfırlanır.
- `Board({ board, down, onToggle, picking, onPick })`:
  - 4 sütun, her kişi adıyla etiketli bir düğmedir. İndirilmişse `aria-pressed=true`.
  - Üstünde "Kalan N" yazar.
  - `picking` modunda dokunuş `onPick` çağırır; bu modda indirilmiş olanlar da seçilebilir.
- `useTurnTitle(myTurn)`: Sekme gizliyken ve sıra bendeyse `document.title = 'Sıra sende!'`; geri gelince eski başlığa döner.

- [ ] **Step 1: Failing tests**
  - `TurnBar`:
    - Başkasının sırasında "Sıra: ayse".
    - Benim sıramda "Sıra sende!".
    - 15 sn kala süre brick sınıfında.
  - `Board`:
    - Kişiye dokunmak `flip {hand, avatar, down:true}` gönderir ve hemen `aria-pressed=true` olur.
    - Tekrar dokunmak `down:false` gönderir.
    - "Kalan" sayısı düşer.
  - `BkTable`:
    - Kafalar şeridinde benim yerim "Sen" ve resmim yok.
    - DOM'da kendi avatar kimliğimin resmi yok; fixture'da bilerek verilmez.
    - Başkasının sırasında alt çubukta "Sıra ayse'de. Sorusunu cevaplayın." yazar; Turkish genitive için Çiz Geçir'deki `genitive` mantığının kopyası `turkish.ts`.
    - Sıra bana gelince `navigator.vibrate` bir kez çağrılır.
    - found durumunda "Buldun! +11", out durumunda "Elendin. Diğerlerinin sorularını cevaplamaya devam et." yazar.
    - Gizli sekmede sıra bendeyse `document.title` "Sıra sende!" olur.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): ben kimim table, turn bar, board`

### Task 8: Web: Atla/Tahmin, gerilim, ses, sonuç anı, sohbet

**Files:**
- Create (`web/src/games/ben-kimim/`):
  - `ActionBar.tsx`
  - `GuessConfirm.tsx`
  - `Suspense.tsx`
  - `ResultFlash.tsx`
  - `sound.ts`
  - `Chat.tsx`
- Modify: `BkTable.tsx`
- Test:
  - `ActionBar.test.tsx`
  - `Suspense.test.tsx`
  - `sound.test.ts`
  - `Chat.test.tsx`

**Interfaces — Produces:**
- `ActionBar({ view })`:
  - Sıra bendeyse Atla ve Tahmin et düğmeleri.
  - Tahmin et tahtayı seçim moduna alır. Üstte "Kim olduğunu düşünüyorsan ona dokun" ve Vazgeç çıkar.
  - Çift dokunma koruması, `SonKartTable`'daki `sent` anahtarı gibi, durum anahtarı `hand-turn`.
- `GuessConfirm({ avatar, onConfirm, onCancel })`:
  - `ui/Sheet` kullanır, başlık "Tahminin".
  - İçerik: büyük portre ve "Zeynep olduğunu tahmin ediyorsun. Yanlışsa bu elden elenirsin."
  - Düğmeler: Tahmin et, Vazgeç.
- `sound.ts`:
  - `prime(): void`: dokunuşta `AudioContext`'i oluşturur ya da sürdürür.
  - `tension(ms: number): void`: yükselen nabızlı sinüs/üçgen, hızlanan tıkırtı.
  - `win(): void`: kısa majör arpej.
  - `lose(): void`: düşen glissando.
  - `AudioContext` yoksa hepsi sessizce hiçbir şey yapmaz.
- `Suspense({ view, meId })`:
  - `view.guess` doluyken ortada bir katman açılır: "Mert tahmin ediyor: Zeynep…" ve büyük portre.
  - Portre `animate` ile titrer (küçük rastgele translate/rotate, 3 sn).
  - `prefers-reduced-motion` ise titreme yerine ölçek nabzı olur.
  - Açılışta herkes için `navigator.vibrate([80,120,80,120,80,120,80])`.
  - `guess.user === me` ise `tension(SUSPENSE_MS)` çalar.
- `ResultFlash({ view, meId })`:
  - `lastResult.seq` değişince 1,8 sn gösterir.
  - Doğruysa "Doğru! Mert, Zeynep'miş. +11", yanlışsa "Yanlış! Mert elendi".
  - Sahibi bensem `win()`/`lose()` çalar.
  - Sayfa açılışında var olan sonuç gösterilmez (Son Kart `Shout` gibi).
- `Chat({ chat, players, meId })`:
  - Düğme ve okunmamış sayısı. Okunmamış sayısı son görülen id'ye göre `sessionStorage`'da tutulur.
  - Düğmeye basınca alttan panel açılır. Panelde mesaj listesi (`role="log"`) ve en fazla 120 karakterlik kutu bulunur.
  - Gönderince `chat {text}`. `view.chat === null` ise hiç görünmez.

- [ ] **Step 1: Failing tests**
  - `ActionBar`:
    - `confirm and skip send once`: Atla'ya iki hızlı dokunuş → tek `skip {hand, turn}`.
    - Tahmin et → kişiye dokun → onay penceresi metni birebir → Tahmin et → tek `guess {hand, turn, avatar}`.
    - Vazgeç → gönderim yok, seçim modu kapanır.
  - `Suspense`:
    - Başkası tahmin ederken katman metni ve `vibrate` çağrısı var, `sound.tension` çağrılmaz.
    - Ben tahmin edersem `tension(3000)` çağrılır.
    - Reduced motion'da `animate` titreme keyframe'leri yerine ölçek kullanır.
  - `ResultFlash`:
    - Yeni `seq` ile doğru metni gösterir.
    - Açılışta var olan sonuç gösterilmez.
    - Benim sonucumda `win` çağrılır.
  - `sound`: sahte `AudioContext` ile `prime` sonrası `tension` en az bir osilatör başlatır. `AudioContext` yokken istisna atmaz.
  - `Chat`:
    - Kapalıyken düğme yok.
    - Yeni mesajda okunmamış rozeti "1".
    - Paneli açınca sıfırlanır.
    - 120'yi aşan yazılamaz (`maxLength`).
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): ben kimim guess suspense, sounds, chat`

### Task 9: Web: el sonu, bitiş, oyun kökü, lobi kaydı

**Files:**
- Create (`web/src/games/ben-kimim/`):
  - `BkHandOver.tsx`
  - `BkFinished.tsx`
  - `BenKimim.tsx`
- Modify:
  - `web/src/pages/Room.tsx`
  - `web/src/pages/Room.test.tsx`
- Test:
  - `BkHandOver.test.tsx`
  - `BkFinished.test.tsx`
  - `BenKimim.test.tsx`

**Interfaces — Produces:**
- `BenKimim({ room })`:
  - Aşamaya göre ekranı seçer: setup → `BkSetup`, playing → `BkTable`, handOver → `BkHandOver`, finished → `BkFinished`.
  - `Suspense`, `ResultFlash` ve (sohbet açıksa) `Chat` her aşamada üstte durur.
  - `useWakeLock(true)`.
- `Room.tsx` GAMES satırı: `{ key: 'ben-kimim', name: 'Ben Kimim', players: [2, 8], blurb: 'Herkes kafandakini görüyor, bir tek sen bilmiyorsun. Sor, ele, bul.', ready: true }`. GAME_SCREENS'e eklenir.
- `Room.test.tsx`: `'Ben Kimim': '2–8 kişi'`.

- [ ] **Step 1: Failing tests**
  - `BkHandOver`:
    - Her satırda portre, ad, sonuç, "N soru" ve "+P" bulunur.
    - Toplam sıralamasında eşitler aynı sırayı alır.
    - Host "Sonraki el" ile `next {hand}` gönderir; son elde düğme "Sonuçları gör" olur.
    - Diğerleri "Oda sahibi sonraki ele geçecek." görür.
  - `BkFinished`: kazanan ve sıralama.
  - `BenKimim`: aşamalara göre doğru ekran; sohbet kapalıyken sohbet düğmesi yok.
  - `Room.test`: rozet satırı.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** Tüm web: `npx tsc -b`, `npm run lint` (yeni uyarı yok), `npx vitest run`, `npm run build` temiz.
- [ ] **Step 5: Commit** `feat(web): ben kimim hand over, finish, lobby entry`

### Task 10: Uçtan uca deneme (commit yok)

- [ ] **Yerel ortamı kur:** API ve vite yerelde çalıştırılır. Playwright betiği `<scratchpad>/pw/bk.mjs`, 360×800 dokunmatik telefon görünümünde 3 kişilik bir oyun oynar:
  1. Kayıt, oda, davet; Ben Kimim, 3 el.
  2. Her oyuncunun DOM'unda kendi avatar resmi yok.
  3. Sıra çubuğu doğru kişiyi gösterir.
  4. İndirme sayfa yenilenince durur.
  5. Atla iki kez, sonra doğru tahmin. Gerilim katmanı herkeste 3 sn görünür, sonuç sonra gelir.
  6. Yanlış tahmin → elendi.
  7. El sonu → sonraki el → bitiş.
  8. Sohbette mesaj.
  9. Yatay taşma yok.
  10. Konsol hatası yok.
- [ ] **Ekran görüntülerini incele:** tahta, gerilim, el sonu. Görülen sorunlar ilgili görevin testleriyle düzeltilir.
- [ ] **Temizlik:** Sunucuları durdur.
