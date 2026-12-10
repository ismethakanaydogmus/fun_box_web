# Son Kart Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fun Box'a, kendi 104 kartlık renkli destesiyle oynanan "Son Kart" kart oyununu eklemek.

**Architecture:**
- Sunucuda `Games/SonKart` altında saf kurallar (`SonKartCards`) ve tüm oyun durumunu bellekte tutan `SonKartSession` bulunur. `IGameModule` ile kaydedilir.
- Veritabanı yoktur.
- Her oyuncuya yalnızca kendi eli gider.
- Web'de `games/son-kart` altında kurulum, masa, el sonu ve bitiş ekranları bulunur. Kartlar SVG ile çizilir, uçuşlar Web Animations API ile yapılır.

**Tech Stack:** ASP.NET Core 10 + SignalR, xUnit + FakeTimeProvider + Testcontainers (hub testi); React 19 + Vite + TS + Tailwind v4, vitest + Testing Library; Playwright (yerel telefon denemesi).

**Spec:** `docs/superpowers/specs/2026-12-11-son-kart-design.md`

## Global Constraints

- Oyun anahtarı `son-kart`. Lobide ad "Son Kart", tanıtım: "Renk ya da sayı eşle, elini ilk sen bitir."
- UNO adı, logosu ve kart görünümü hiçbir yerde geçmez.
- Renkler, sırasıyla ve bu adlarla kullanılır: `kiremit` (Kiremit, `brick`), `hardal` (Hardal, `mustard`), `cuha` (Çuha, `felt`), `murdum` (Mürdüm, `plum`).
- Deste 104 kart: renk başına 1–9 ikişer, `atla`, `don` ve `arti2` ikişer; ayrıca `renk` ×4 ve `arti4` ×4.
- Puanlar: sayı kartı kendi değeri, `atla`/`don`/`arti2` 10, `renk`/`arti4` 25.
- Oyuncu sayısı en az 2, en fazla 10. Elde 7 kart. Sıra süresi 45 sn; kart çekmek süreyi yeniden başlatmaz. Son 10 sn uyarı rengidir. "Son kart" cezası 2 kart.
- Ayarlar: oyun sonu `0` (tek el) / `200` / `300` / `500`, varsayılan `300`; üst üste koyma `true`/`false`, varsayılan `true`.
- Oyunlar birbirinden bağımsızdır. Ortak dosyalara yalnızca kayıt satırları eklenir: `Program.cs`, `Room.tsx`, `Room.test.tsx`.
- Kullanıcıya görünen bütün metinler Türkçedir. Commit mesajları İngilizcedir ve Claude imzası taşımaz.
- prettier çalıştırılmaz. vitest PowerShell üzerinden çalıştırılır. API testleri için Docker Desktop açık olmalıdır.

## Review Focus

1. **Gizli el sızıntısı:** Ham `RoomState` JSON'unda başkasının kartı ya da çekme destesinin içeriği bulunmamalı. → Task 3 `Hands_NeverSentToOthers`.
2. **Birikmiş cezada süre dolması:** Toplam ceza çekilmeli ve sıra geçmeli. → Task 2 `Timeout_WithPendingStack_DrawsTheTotal`.
3. **Deste tükenmesi:** Önce atma destesinin altı karıştırılarak yeni deste olmalı. Hiç kart kalmazsa çekme yapılmadan sıra geçmeli. → Task 2 `EmptyDrawPile_ReshufflesDiscards` ve `NothingToDraw_PassesTurn`.
4. **Sırası gelmişken odadan çıkan oyuncu:** Sıra sıradakine geçmeli, kartları destenin altına gitmeli. 2'den az oyuncu kalırsa oyun bitmeli. → Task 2 `LeaverOnTurn_PassesTurn_CardsToBottom` ve `LastTwoBecomeOne_Finishes`.
5. **Çift "Yakala!" ve eski sıraya ait eylem:** Ceza tek kez verilmeli. Eski `turn` numarasıyla gelen eylem "Sıra geçti." ile reddedilmeli ve yayın tetiklememeli. → Task 2 `DoubleCatch_PenaltyOnce` ve `StaleTurnAction_IsRefused`.

---

### Task 1: Kartlar ve saf kurallar

**Files:**
- Create: `api/FunBox.Api/Games/SonKart/SonKartCards.cs`
- Test: `api/FunBox.Api.Tests/SonKartCardsTests.cs`

**Interfaces — Produces:**
- `public sealed record Card(int Id, string? Color, string Kind, int Number)`
  - `Kind` şunlardan biridir: `"sayi" | "atla" | "don" | "arti2" | "renk" | "arti4"`.
  - `Number` yalnız `sayi` için 1–9'dur, diğerlerinde 0.
  - `Color` yalnız `renk` ve `arti4` için null'dır.
- `static class SonKartCards`:
  - `string[] Colors = ["kiremit","hardal","cuha","murdum"]`.
  - `List<Card> NewDeck()`: 104 kart; Id'ler 0..103.
    - Sıra: her renk için önce 1..9 ikişer (1,1,2,2,…), sonra atla, atla, don, don, arti2, arti2.
    - En sonda renk ×4, ardından arti4 ×4.
  - `bool IsWild(Card c)`: `renk` ya da `arti4` ise true.
  - `bool CanPlay(Card c, Card top, string color)`: joker her zaman oynanır. Değilse `c.Color == color` ya da (her ikisi `sayi` ve aynı `Number`) ya da (ikisi de `sayi` değil ve aynı `Kind`) olmalı.
  - `int Points(Card c)`: sayı için değeri, atla/don/arti2 için 10, joker için 25.
  - `int Penalty(Card c)`: arti2 için 2, arti4 için 4, diğerleri 0.
  - `List<Card> Sorted(IEnumerable<Card>)`: önce `Colors` sırası (jokerler en sonda), sonra sayılar artan, sonra atla, don, arti2; en sonda renk, arti4.

- [ ] **Step 1: Failing tests:**
  - `NewDeck_Has104_WithTheRightCounts`: 104 kart; renk başına 24; `renk`=4, `arti4`=4; `sayi` ve `Number==0` olan kart yok; Id'ler 0..103 ve tekil.
  - `CanPlay_MatchesColorNumberOrSymbol`:
    - k5 üstüne k9 oynanır (renk eşleşir).
    - h5 üstüne c5 oynanır (sayı eşleşir).
    - k-atla üstüne m-atla oynanır (sembol eşleşir).
    - k5 üstüne h7 oynanmaz.
    - `renk` kartından sonra seçilen renk `murdum` ise m3 oynanır, k3 oynanmaz.
    - `renk` ve `arti4` her zaman oynanır.
  - `Points_PerKind`: k7→7, atla→10, arti2→10, renk→25, arti4→25.
  - `Sorted_ByColorThenNumberThenSymbol`.
- [ ] **Step 2:** `dotnet test --filter SonKartCardsTests` → FAIL (derlenmez). **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(api): son kart cards and rules`

### Task 2: Oyun oturumu

**Files:**
- Create:
  - `api/FunBox.Api/Games/SonKart/SonKartViews.cs`
  - `api/FunBox.Api/Games/SonKart/SonKartSession.cs`
  - `api/FunBox.Api/Games/SonKart/SonKartModule.cs`
- Modify: `api/FunBox.Api/Program.cs` (`AddSingleton<IGameModule, SonKartModule>()` ve `using`).
- Test:
  - `api/FunBox.Api.Tests/SonKartTable.cs`
  - `api/FunBox.Api.Tests/SonKartSessionTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces:
  - `record SonKartPlayer(UserDto User, bool Connected)`.
  - `record SonKartSettings(int Target, bool Stacking)`, varsayılanı `Default = new(300, true)`.
  - `SonKartSession(Func<Guid> hostId, Func<IReadOnlyList<SonKartPlayer>> players, TimeProvider time, SonKartSettings? remembered, Action<SonKartSettings> remember, Func<List<Card>, List<Card>>? shuffle = null, Func<int,int>? random = null)`.
    - `shuffle` varsayılanı `RandomNumberGenerator` ile Fisher–Yates.
    - `random(n)` 0..n−1 verir ve ilk elde başlayan koltuğu seçmek için kullanılır.
  - Aşamalar: `setup → playing → handOver → (playing …) → finished`.
  - Eylemler. `hand` el numarasıdır (1'den başlar); `turn` her sıra değişiminde artar.

    | Eylem | Yük | Kim |
    |---|---|---|
    | `settings` | `{target, stacking}` | oda sahibi, setup |
    | `seat` | `{user, seated}` | oda sahibi, setup; en fazla 10 oturan |
    | `begin` | `{}` | oda sahibi |
    | `play` | `{hand, turn, card, color?, call?}` | sırası gelen |
    | `draw` | `{hand, turn}` | sırası gelen |
    | `pass` | `{hand, turn}` | sırası gelen, yalnız çektikten sonra |
    | `call` | `{hand}` | "Son kart!" bildiren |
    | `catch` | `{hand, target}` | unutanı yakalayan |
    | `next` | `{hand}` | oda sahibi, handOver |

  - Görünümler (`SonKartViews.cs`):
    - `SonKartView(string Stage, bool IsHost, bool IsPlayer, SonKartSettings Settings, List<SeatView> Seats, List<Card> Hand, List<int> Playable, Card? Top, List<Card> Under, string? Color, int Direction, Guid? TurnUser, int HandNo, int Turn, int RemainingMs, int Penalty, int? Drawn, Guid? Catchable, int DrawPile, Move? LastMove, HandResult? Result, List<Guid> Winners, List<Guid> Candidates)`.
    - `SeatView(UserDto User, int Cards, int Total, bool Connected, bool LastCard)`.
    - `Move(int Seq, Guid User, string Kind, Card? Card, int Count)`.
      - `Kind` şunlardan biridir: `"play" | "draw" | "penalty" | "catch" | "call"`.
      - `Card` yalnızca herkesin görebildiği `play` hamlesinde doludur.
    - `HandResult(Guid Winner, int Points, List<RevealedHand> Hands)`.
    - `RevealedHand(Guid User, List<Card> Cards, int Points)`.

  **Görünüm kuralları:**
  - `Hand` ve `Playable` yalnızca o oyuncunun kendi görünümünde doludur; izleyicide boştur.
  - `Under`, `Top`'un altındaki en fazla 2 karttır.
  - `RemainingMs` yalnızca `playing` aşamasında doludur.
  - `Catchable`, yakalanabilir durumdaki oyuncunun id'sidir.
  - `Candidates` yalnızca setup aşamasında doludur: bağlı herkes, oturanlar önce.

  **Hata metinleri (birebir):**
  - "En az 2 oyuncu gerekli."
  - "En fazla 10 oyuncu oturabilir."
  - "Oyun sonu tek el, 200, 300 ya da 500 olmalı."
  - "Bunu yalnızca oda sahibi yapabilir."
  - "Oyun başladı."
  - "Oyun başlamadı."
  - "Bu oyunda oynamıyorsun."
  - "Sıra sende değil."
  - "Sıra geçti."
  - "Bu kart elinde yok."
  - "Bu kart oynanamaz."
  - "Renk seç."
  - "Önce cezayı çek ya da aktar."
  - "Zaten kart çektin."
  - "Önce kart çek."
  - "Çektiğin kartı oynayabilirsin ya da pas geçebilirsin."
  - "Yakalanacak kimse yok."
  - "El bitti."
  - "Şu an sonraki el yok."
  - "Oyun bitti."
  - "Odada değilsin."

  **Sıra ve özel kartlar:**
  - Sıra, oturma sırasında `Direction` ile ilerler.
  - Atla bir koltuk atlatır.
  - Don yönü çevirir. İki kişide Atla gibi çalışır.
  - Ceza (`Penalty`) sıradakine yüklenir. Üst üste koyma kapalıysa ya da sıradaki aktaramıyorsa ceza `draw` ile çekilir ve sıra geçer.
    - arti2 cezasına arti2 ya da arti4 ile cevap verilebilir.
    - arti4 cezasına yalnızca arti4 ile cevap verilebilir.
  - **Çekme:** Çekilen kart oynanabiliyorsa `Drawn` olur. Sıra yalnızca o kartla `play` ya da `pass` ile sürer; oynanamıyorsa sıra kendiliğinden geçer.
  - **Son kart:**
    - `play` ile `call:true` gelirse ya da aynı sırada önceden `call` yapılmışsa, oyuncu tek karta düşünce unutmuş sayılmaz.
    - Aksi halde oyuncu `Catchable` olur. Bu durum, sıradaki oyuncu `play` ya da `draw` yapana, ya da unutan `call` diyene kadar sürer.
    - `catch`, unutana 2 kart çektirir ve `Catchable`'ı temizler.
  - **El sonu:** Son kart oynanınca, varsa ceza sıradakine çektirilir, sonra puan hesaplanır.
    - Hedef 0 ise ya da toplam hedefe ulaştıysa aşama `finished` olur, değilse `handOver`.
    - Sonraki eli, önceki eli başlatanın bir sonraki koltuğu başlatır (saat yönünde).
  - **Tick:** Süre dolunca:
    - Bekleyen ceza varsa çekilir.
    - Yoksa ve oyuncu henüz çekmediyse 1 kart çekilir.
    - Sıra geçer ve `true` döner.
  - **Ayrılan oyuncu:** `HandleAsync` ve `Tick` başında, odadaki oyuncu listesiyle karşılaştırılarak oturanlardan çıkarılır. Kartları çekme destesinin altına gider. Sıra ondaysa sıra geçer. 2'den az oyuncu kalırsa aşama `finished` olur ve kalan oyuncu kazanır.

- **Test masası (`SonKartTable`):**
  - Ev sahibi ve `p1..pN` oyuncuları kurar. `random = n => 0` olduğu için ilk elde ev sahibi başlar.
  - `Stack(params string[] cards)` desteyi dizer. Kart yazımı: `"k5"`, `"h-atla"`, `"c-don"`, `"m+2"`, `"renk"`, `"+4"` (renk harfleri k/h/c/m).
  - Dizilen sırayla önce her koltuğa 7'şer kart verilir (koltuk sırasıyla, blok halinde), sonra açılış kartı gelir, sonra çekme destesinin üstü.
  - Dizilmeyen kalan kartlar asıl deste sırasıyla arkadan eklenir.
  - Yardımcılar: `Play(u, "k5", color?, call?)`, `Draw(u)`, `Pass(u)`, `Call(u)`, `Catch(u, target)`, `Next()`, `TimeUp()` (45 sn ilerletir ve `Tick`), `Hand(u)`.

- [ ] **Step 1: Failing tests** (`SonKartSessionTests`), her birinin adı ve iddiası:

  **Kurulum ve dağıtım**
  - `Settings_HostOnly_ValidValues`: 250 → oyun sonu hata metni; oyuncu → oda sahibi metni; `{200,false}` saklanır.
  - `Seat_LimitsToTen`: 12 bağlı kişide başlangıçta ilk 10 kişi oturur. 11. kişiyi oturtmak "En fazla 10 oyuncu oturabilir." döner. Birini kaldırıp 11.'yi oturtmak çalışır.
  - `Begin_Deals7_OpensANumber_HostStarts`: herkesin 7 kartı var; `Top` dizilen açılış kartı; `Color` onun rengi; `TurnUser` ev sahibi; `DrawPile == 104-7*2-1`.
  - `Opening_Wild_IsReturnedAndRedrawn`: açılış `renk` dizilirse sonraki kart açılır.
  - `Opening_Atla_SkipsFirst` / `Opening_Don_ReversesButFirstStarts` / `Opening_Plus2_FirstOwes2`.

  **Oynama**
  - `Play_MatchingCard_MovesTurn`: kart elden çıkar, `Top` olur, `Turn` artar, sıra p1'e geçer.
  - `Play_Refusals`: sırası değilken "Sıra sende değil."; elinde olmayan kart "Bu kart elinde yok."; uymayan kart "Bu kart oynanamaz."; renk seçmeden joker "Renk seç.".
  - `StaleTurnAction_IsRefused`: eski `turn` → "Sıra geçti."
  - `Wild_SetsChosenColor`: `renk` + `murdum` → `Color=="murdum"`.

  **Özel kartlar**
  - `Atla_SkipsNext` (3 kişi).
  - `Don_ReversesDirection` (3 kişi): sıra geriye döner.
  - `Don_WithTwo_PlaysAgain`.
  - `Plus2_NextDrawsTwo_AndLosesTurn`.
  - `Stacking_Plus2OnPlus2_PassesSum` (cezayı alan 4 çeker).
  - `Stacking_Plus4OnlyOnPlus4`: arti4 cezasına arti2 oynamak "Önce cezayı çek ya da aktar." döner.
  - `StackingOff_MustDraw`.

  **Çekme**
  - `Draw_Playable_KeepsTurnForThatCardOnly`: başka kart oynamak "Çektiğin kartı oynayabilirsin ya da pas geçebilirsin." döner; `pass` sırayı geçirir.
  - `Draw_Unplayable_PassesTurn`.
  - `Draw_Twice_Refused`: "Zaten kart çektin."
  - `Pass_BeforeDraw_Refused`: "Önce kart çek."
  - `EmptyDrawPile_ReshufflesDiscards`: üst kart yerinde kalır.
  - `NothingToDraw_PassesTurn`.

  **Son kart**
  - `ForgotCall_CanBeCaught_PenaltyTwo`.
  - `CallWithPlay_NotCatchable`.
  - `CallBeforePlay_NotCatchable`.
  - `DoubleCatch_PenaltyOnce`: ikinci `catch` → "Yakalanacak kimse yok."
  - `CatchWindow_ClosesOnNextMove`.
  - `LateCall_ClosesWindow`.
  - `ForgetAgain_CaughtAgain`.

  **Süre**
  - `Timeout_DrawsOne_AndPasses`.
  - `Timeout_AfterDraw_JustPasses`.
  - `Timeout_WithPendingStack_DrawsTheTotal`.
  - `Tick_FalseBeforeTime`.

  **El sonu ve oyun sonu**
  - `LastCard_EndsHand_ScoresOthers`: kalan kartlar k7 + atla + renk ise puan 7+10+25=42.
  - `LastCardPlus2_NextDrawsFirst_ThenScores`.
  - `SingleHand_Finishes`: hedef 0.
  - `TargetReached_Finishes_ElseHandOver`.
  - `NextHand_HostOnly_RotatesStarter`.

  **Ayrılma ve bağlantı**
  - `LeaverOnTurn_PassesTurn_CardsToBottom`.
  - `LastTwoBecomeOne_Finishes`.
  - `Disconnected_StillSeated_TimerRuns`.

  **Görünüm**
  - `View_HidesOthersHands_SpectatorSeesNoHand`.
  - `View_PlayableListsMyPlayableCards`.

- [ ] **Step 2:** `dotnet test --filter SonKartSessionTests` → FAIL. **Step 3:** Uygula. Modül anahtarı `son-kart`; ayarları `room.GameMemory[Key]` içinde saklar. **Step 4:** PASS, ardından tüm API paketini çalıştır.
- [ ] **Step 5: Commit** `feat(api): son kart session`

### Task 3: Hub üzerinden

**Files:** Test: `api/FunBox.Api.Tests/SonKartHubTests.cs` (mevcut `KarisikHubTests` kalıbını izler).

- [ ] **Step 1:**
  - `Hands_NeverSentToOthers`: oyun başlayınca her istemcinin aldığı ham JSON'da yalnızca kendi kartlarının id'leri bulunur. Başkasının elindeki hiçbir kart id'si `"hand"` dizisinde geçmez. Çekme destesinin kartları hiçbir istemcinin JSON'unda geçmez; `top` ve `under` hariç.
  - `Play_OverTheHub_Broadcasts`: oynanabilir bir kart oynanınca diğer istemci yeni `top` değerini alır.
- [ ] **Step 2:** Çalıştır. Testin sahiden sızıntıyı yakaladığını görmek için bir kez mutasyon dene: başkasının elini görünüme koy → test kırmızı olmalı. Sonra geri al. **Step 3:** PASS.
- [ ] **Step 4: Commit** `test(api): son kart over the hub`

### Task 4: Web — türler, kurulum, kayıt

**Files:**
- Create:
  - `web/src/games/son-kart/types.ts`
  - `web/src/games/son-kart/fixtures.ts`
  - `web/src/games/son-kart/SonKart.tsx`
  - `web/src/games/son-kart/SonKartSetup.tsx` (+ test)
  - `web/src/games/son-kart/parts.tsx` (`Pick`)
- Modify: `web/src/pages/Room.tsx`, `web/src/pages/Room.test.tsx`

**Interfaces — Produces:**
- `types.ts`:
  - Task 2'deki görünümlerin camelCase karşılıkları: `SonKartView`, `Card`, `SeatView`, `Move`, `HandResult`.
  - Sabitler:
    - `COLORS = ['kiremit','hardal','cuha','murdum'] as const`
    - `COLOR_NAMES = { kiremit:'Kiremit', hardal:'Hardal', cuha:'Çuha', murdum:'Mürdüm' }`
    - `TARGET_OPTIONS = [0,200,300,500]`
    - `MIN_PLAYERS = 2`, `MAX_SEATS = 10`, `TURN_MS = 45_000`, `HURRY_MS = 10_000`
- `fixtures.ts`: `setupView`, `tableView` (sıra bende), `waitingView` (sıra başkasında), `handOverView`, `finishedView`.

- [ ] **Step 1: Failing tests** (`SonKartSetup.test.tsx`):
  - Oda sahibi "Tek el", "200 puan", "300 puan", "500 puan" seçeneklerini görür ve `settings {target, stacking}` gönderir. Varsayılan "300 puan" seçilidir.
  - "Üst üste koyma" anahtarı `stacking` değerini değiştirir.
  - 2'den az bağlı oyuncu varken "Oyunu başlat" kapalıdır ve "En az 2 oyuncu gerekli" yazar.
  - `candidates` 10'dan fazlaysa oyuncu seçme listesi görünür ve dokununca `seat` gönderilir.
  - Oda sahibi olmayanlar "Oda sahibi ayarlıyor, başlatınca oyun başlar." görür.
  - Kural satırı: "Ortadaki kartla rengi ya da sayıyı eşle, elini ilk sen bitir. Tek kartın kalınca Son kart! demeyi unutma."

  `Room.test.tsx`: "offers Son Kart as a playable game" → `SelectGame('son-kart')`.
- [ ] **Step 2** FAIL → **Step 3** uygula. `SonKart.tsx` aşamaya göre ekran seçer; masa, el sonu ve bitiş ekranları gelene kadar `null` döner. → **Step 4** PASS → **Step 5** commit `feat(web): son kart setup`

### Task 5: Web — kart çizimi, masa ve elim

**Files:**
- Create:
  - `web/src/games/son-kart/CardFace.tsx` (+ test)
  - `web/src/games/son-kart/SonKartTable.tsx` (+ test)
  - `web/src/games/son-kart/Seats.tsx`
  - `web/src/games/son-kart/HandFan.tsx`
- Modify: `SonKart.tsx`

**Interfaces — Produces:**
- `CardFace({ card, size?: 'sm'|'md'|'lg', faceDown?: boolean, dim?: boolean })`:
  - SVG çizim; `aria-label` örnekleri "Kiremit 5", "Hardal Atla", "Çuha Dön", "Mürdüm +2", "Renk", "+4 Renk".
  - Kapalı kartın etiketi "Kapalı kart"tır.
  - Her rengin köşe deseni: kiremit çizgi, hardal nokta, çuha dalga, mürdüm kare.
- `Seats({ seats, turnUser, direction, remainingMs, meId })`:
  - Yana kayan şerit, sıradakini görünür tutar.
  - Her koltuk `aria-label="ayse, 5 kart"` taşır; tek kartı kalan için "ayse, son kart".
  - Sıradaki koltukta süre halkası bulunur.
- `HandFan({ cards, playable, onPlay(card) })`:
  - İlk dokunuş kartı seçer (`aria-pressed`), ikinci dokunuş oynatır.
  - Oynanamayan kartlar soluktur ve dokunulamaz.

- [ ] **Step 1: Failing tests:**
  - **CardFace:** etiketler doğru; `faceDown` olunca etiket "Kapalı kart".
  - **SonKartTable:**
    - Koltuk etiketleri doğru.
    - `top` kartı "Ortadaki kart" etiketli bölgede görünür.
    - Renk satırı "Renk: Mürdüm".
    - "Sıra sende" yazısı ve geri sayım `role="timer"` görünür.
    - Elim kartları sıralı gelir.
    - Oynanabilir karta iki kez dokunmak `play {hand, turn, card}` gönderir.
    - Jokere ikinci dokunuş renk panelini açar; "Mürdüm" seçilince `color:'murdum'` gönderilir.
    - "Kart çek" `draw` gönderir; çektikten sonra "Pas" görünür ve `pass` gönderir.
    - Sıra başkasındayken "Sıra ayse'de" yazar ve kartlar oynanamaz.
    - İzleyici el görmez, "İzliyorsun" görür.
- [ ] **Step 2** FAIL → **Step 3** uygula.
  - Masa, Karışık Kelimeler'deki gibi ekranı dolduran bir sütundur: koltuklar, masa, durum satırı, elim ve eylem çubuğu.
  - Sayfa kaymaz; yalnızca el yelpazesi yana kayar.
  - `useWakeLock(true)`.
  - Sıra bana geçince `navigator.vibrate?.(40)`.
  
  → **Step 4** PASS → **Step 5** commit `feat(web): son kart table and hand`

### Task 6: Web — ceza, "Son kart!", yakalama, uçuşlar ve bildirim

**Files:**
- Create: `web/src/games/son-kart/Shout.tsx` (+ test), `web/src/games/son-kart/useFlights.ts`
- Modify: `SonKartTable.tsx` (+ test)

- [ ] **Step 1: Failing tests:**
  - `penalty > 0` ve sıra bende olunca durum satırında "+4 çekiyorsun ya da aktar" yazar ve "+4 çek" düğmesi `draw` gönderir.
  - Ortada `+4` rozeti görünür.
  - Elimde 2 kart varken ve sıra bendeyken "Son kart!" düğmesi görünür; basınca `call` gider.
  - `catchable` başka biriyse "Yakala!" düğmesi görünür ve `catch {hand, target}` gönderir. `catchable` bensem "Son kart!" düğmesi görünür.
  - `Shout`, `lastMove` değişince `role="status"` ile kısa yazı gösterir:
    - `call` → "ayse: Son kart!"
    - `catch` → "ali yakalandı! +2"
    - El biten oyuncu için → "ayse elini bitirdi!"
  - Ekran zaten o hamleyle açılırsa bildirim gösterilmez.
- [ ] **Step 2** FAIL → **Step 3** uygula.
  - `useFlights(lastMove)`: `play` hamlesinde kartı oynayanın koltuğundan (ya da elimden) ortadaki desteye, `draw`/`penalty` hamlesinde desteden ilgili koltuğa (ya da elime) uçan bir kopya çizer.
    - `element.animate` kullanılır; transform ve opaklık 300–400 ms.
    - `prefers-reduced-motion` açıksa uçuş yoktur.
  
  → **Step 4** PASS → **Step 5** commit `feat(web): son kart penalties, last card call and flights`

### Task 7: Web — el sonu ve bitiş

**Files:** Create: `web/src/games/son-kart/SonKartHandOver.tsx`, `web/src/games/son-kart/SonKartFinished.tsx` (+ testleri). Modify: `SonKart.tsx`.

- [ ] **Step 1: Failing tests:**
  - **El sonu:**
    - "ayse eli bitirdi, +42" başlığı.
    - Herkesin kalan kartları küçük kartlarla açılır; her satır "ali: 3 kart, 42 puan" etiketi taşır.
    - Toplam puan sıralaması aynı puanda aynı sırayı paylaşır.
    - Oda sahibi "Sonraki el" ile `next {hand}` gönderir; çift dokunuş tek gönderir.
    - Diğerleri "Oda sahibi sonraki eli başlatacak." görür.
  - **Bitiş:**
    - Tek kazanan "ayse kazandı!"; eşitlikte "Berabere: ayse ve can".
    - Sıralama görünür.
    - Oda sahibi "Lobiye dön" ile `EndGame` gönderir.
    - Diğerleri "Oda sahibi lobiye dönünce yeni oyun seçilir." görür.
- [ ] **Step 2** FAIL → **Step 3** uygula → **Step 4** PASS → **Step 5** commit `feat(web): son kart hand over and finish`

### Task 8: Telefonda uçtan uca deneme

- [ ] **Step 1:** Yerel API ve web ile Playwright denemesi yapılır (`channel:'chrome'`, 390×844, `hasTouch`, `isMobile`, üç kullanıcı).
  - Akış: kayıt → oda → Son Kart → kurulum (hedef: tek el) → el oynanır.
  - Betik kendi elini görünümden okur. Oynanabilir kartı oynar; yoksa çeker. Joker gelirse renk seçer.
  - En az bir kez "Son kart!" unutturulup yakalanır. Bir kez süre doldurulur.
  - El sonu ve bitiş ekranlarına gelinir, ardından lobiye dönülür.
  - Her aşamada ekran görüntüsü alınır ve incelenir:
    - Kartlar okunaklı mı?
    - 20 kartlık el yelpazesi taşıyor mu?
    - Sıra halkası, renk satırı ve ceza rozeti görünüyor mu?
    - Yatay taşma var mı?
  - Ayrıca 10 kişilik koltuk şeridi kontrol edilir.
- [ ] **Step 2:** API ve web paketlerinin tamamı yeşil olmalı; `npx tsc -b`, `npm run lint` ve `npm run build` temiz olmalı. `git diff main --stat` ile diğer oyunlara dokunulmadığı doğrulanır.
- [ ] **Step 3:** Kullanıcı onayıyla `main`'e birleştirilir ve gönderilir.
