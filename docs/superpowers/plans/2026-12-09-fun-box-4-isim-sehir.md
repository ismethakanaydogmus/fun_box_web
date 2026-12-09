# Fun Box — Plan 4: İsim Şehir Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Lobiden seçilen, kurulumda kategori/tur/süre ayarlanan, her turda harf çekilip herkesin telefondan yazdığı, "Bitti!" ile 10 sn son geri sayımın başladığı, cevapların kilitlenince açıldığı ve herkesin kendi cevaplarını 10/5/0 ile (herkese açık) puanladığı, turlar sonunda kazananı ilan eden İsim Şehir oyunu — telefonda rahat oynanacak şekilde.

**Architecture:** Tabu/Tombala ile aynı kalıp: oyuna özel her şey `IsimSehirSession`'da, saf C#, `FakeTimeProvider` ile birim testli. Aşamalar `setup → writing → scoring → result → … → finished`. Süreler sunucuda; `Tick()` yazma ve puanlama sürelerini kapatır (Plan 3'ün oyun saati). Ayarlar `Room.GameMemory`'de bir sonraki oyuna taşınır. Web'de `games/isim-sehir/` altında aşama başına bir ekran; yazma ekranı mobil klavye için özel tasarlanır.

**Tech Stack:** Plan 1–3 ile aynı. Yeni bağımlılık yok.

**Spec:** `docs/superpowers/specs/2026-12-09-isim-sehir-design.md` (+ ana belge `2026-12-08-fun-box-design.md` §8 Odalar, §12 Görsel tasarım).

## Global Constraints

- Plan 1–3'ün Global Constraints'i aynen geçerli (Türkçe arayüz, mobil öncelik, `RandomNumberGenerator`, `TimeProvider`, lobi oyunlardan bağımsız, commit'lerde Claude imzası yok).
- Oyun anahtarı `isim-sehir`. En az **2** oyuncu, üst sınır yok (oda en fazla 20).
- Kategori anahtarları ve etiketleri (sıra sabit): `isim` İsim, `sehir` Şehir, `ulke` Ülke, `hayvan` Hayvan, `bitki` Bitki, `esya` Eşya, `meslek` Meslek, `unlu` Ünlü, `yemek` Yemek, `marka` Marka. En az 3 seçili. Varsayılan: ilk altı.
- Tur sayısı **5 / 10** (vars. 5); yazma süresi **60 / 90 / 120 sn** (vars. 90); zor harfler **J, V** ayrı ayrı açılır (vars. kapalı).
- Harf havuzu: `ABCÇDEFGHIİJKLMNOÖPRSŞTUÜVYZ` (Ğ yok), kapalı zor harfler çıkarılır; harf `RandomNumberGenerator` ile, aynı oyunda tekrarsız.
- "Bitti!": yalnızca tüm kategorileri harfe uygun dolu oyuncu basabilir; bitiş = `min(mevcut bitiş, şimdi + 10 sn)`; ikinci basış süreyi uzatmaz/sıfırlamaz.
- Cevap: kırp, iç boşlukları teke indir, NFC; en fazla **30** karakter. Harf kontrolü `tr-TR` büyük harfle ilk karakter == harf. Aynı kelime: aynı kategoride `tr-TR` küçük harfli normal biçim eşitliği.
- Puan: oyuncu yalnızca kendi geçerli cevaplarına **10 / 5 / 0** verir; boş ya da harfe uymayan otomatik 0 (puanlanamaz). Verilen puanlar herkese görünür. "Puanlamayı bitir" sonrası değişmez. Puanlama süresi **60 sn**; bağlı tüm oyuncular bitirince erken kapanır; puanlanmamış = 0.
- Yazma aşamasında başka oyuncuların cevap metni **hiçbir mesajda** gitmez (yalnızca dolu kategori sayısı).
- Tur sonucunda sonraki tura **oda sahibi** geçer (o anki sahip). Bitişte en yüksek toplam kazanır; eşitlikte birden çok kazanan.
- Oyuncular `begin` anında odada olanlardır; sonra gelen izler, cevap yazamaz.

### Mobil gereksinimler (kullanıcının özel isteği: "telefondan alınabilecek en verimli şekilde")

- Tüm metin alanları **en az 16px** (iOS yakınlaştırmasın); dokunma hedefleri **en az 48px**; 10/5/0 butonları başparmakla rahat basılacak büyüklükte (segmentli grup, her biri ≥ 56px genişlik).
- Yazma alanları: `autoCapitalize="words"`, `autoComplete="off"`, `autoCorrect="off"`, `spellCheck={false}`, `enterKeyHint="next"` (sonuncusu `"done"`); **Enter sonraki alana geçer**, sonuncuda klavyeyi kapatır.
- Odaklanan alan klavyenin ve yapışkan üst çubuğun altında kalmaz (`scroll-margin-top` + odakta `scrollIntoView({ block: 'center' })`).
- Harf, kalan süre ve "Bitti!" **yapışkan üst çubukta**: klavye açıkken de görünür (iOS'ta alt çubuk klavyenin arkasında kalır, bu yüzden üstte). `index.html` viewport'a `interactive-widget=resizes-content` eklenir (Android Chrome).
- Yazılanlar 300 ms gecikmeyle sunucuya gider; alandan çıkınca, "Bitti!"e basınca ve sayfa arka plana geçince (`visibilitychange`) bekleyen hemen gönderilir. Yeniden bağlanınca alanlar sunucudaki taslakla dolar; odaktaki alanın üzerine yazılmaz.
- Yazma ve puanlama sırasında ekran kararmaz (`navigator.wakeLock`, desteklenmiyorsa sessizce yok sayılır; sayfa geri gelince yeniden istenir).
- Son geri sayım başlayınca titreşim (`navigator.vibrate?.(200)`) ve üst çubuk kırmızıya döner. Harfe uymayan cevap yazarken alanın altında "X ile başlamalı" uyarısı.
- 20 oyuncuda da puanlama ekranı kaydırılabilir kalır: önce **"Senin cevapların"** (aksiyon alınan kısım), altında kategori kategori herkesin cevabı; "Puanlamayı bitir" yapışkan alt çubukta (klavye yok, güvenli), `env(safe-area-inset-bottom)` dolgusuyla.

## Review Focus

1. **Cevap sızıntısı ağ trafiğinde:** yazma aşamasında diğer oyuncunun ve izleyicinin aldığı her `RoomState` ham JSON'unda başkasının cevap metni geçmemeli. → Task 4 `Writing_OtherAnswersNeverSentOverTheWire`.
2. **Kilit yarışı:** süre bittikten sonra gelen `answer` (tick henüz çalışmamış olsa bile) kabul edilmemeli; iki kişinin "Bitti!"si geri sayımı uzatmamalı. → Task 2 `Answer_AfterTimeIsUp_RejectedEvenBeforeTick`, `Done_Twice_DoesNotExtendCountdown`.
3. **Bağlantı kopması:** yazarken kopan oyuncunun taslağı kalmalı ve dönünce görmeli; puanlamada kopan beklenmemeli (diğerleri bitirince kapanmalı). → Task 2 `Draft_SurvivesDisconnect`, Task 3 `Scoring_ClosesWhenAllConnectedFinished`.
4. **Oyun ortasında oda sahibi değişir:** "Sonraki tur" yeni sahibe geçmeli, eskisi yapamamalı. → Task 3 `NextRound_FollowsCurrentHost`.
5. **Mobil klavye:** Enter sonraki alana geçmeli, taslak "Bitti!"den önce gönderilmeli (300 ms beklemeden). → Task 6 `Enter_MovesToNextField`, `Done_FlushesPendingAnswerFirst`.

---

## Dosya Yapısı

```
api/FunBox.Api/Games/IsimSehir/
  IsimSehirRules.cs        kategoriler, harf havuzu, Normalize/StartsWith/SameKey (saf statik)
  IsimSehirViews.cs        ayar ve görünüm kayıtları
  IsimSehirSession.cs      setup + aşama makinesi + Tick
  IsimSehirModule.cs       IGameModule, GameMemory
api/FunBox.Api.Tests/
  IsimSehirRulesTests.cs, IsimSehirTable.cs, IsimSehirSessionTests.cs, IsimSehirHubTests.cs
web/src/games/
  useWakeLock.ts           ortak
  isim-sehir/types.ts, fixtures.ts, IsimSehir.tsx (aşama seçici)
  isim-sehir/IsimSehirSetup.tsx, IsimSehirWriting.tsx, IsimSehirScoring.tsx, IsimSehirResult.tsx
web/src/pages/Room.tsx     GAMES + GAME_SCREENS kaydı
web/index.html             viewport interactive-widget
```

---

### Task 1: Kurallar ve kurulum aşaması (sunucu)

**Files:** Create `IsimSehirRules.cs`, `IsimSehirViews.cs`, `IsimSehirSession.cs`, `IsimSehirModule.cs`, tests `IsimSehirRulesTests.cs`, `IsimSehirTable.cs`, `IsimSehirSessionTests.cs`; Modify `Program.cs` (`AddSingleton<IGameModule, IsimSehirModule>()`).

**Interfaces — Produces:**
- `IsimSehirRules`: `string[] Categories` (anahtarlar, sabit sıra), `string Letters = "ABCÇDEFGHIİJKLMNOÖPRSŞTUÜVYZ"`, `string? Clean(string? text)` (kırp, boşluk teke, NFC; boşsa null; >30 ise null döndürmez — çağıran reddeder), `bool StartsWith(string text, char letter)`, `string SameKey(string text)`.
- `record IsimSehirSettings(List<string> Categories, int Rounds, int Seconds, List<string> HardLetters)`; varsayılan `(["isim","sehir","ulke","hayvan","bitki","esya"], 5, 90, [])`.
- `record IsimSehirPlayer(UserDto User, bool Connected)`.
- `IsimSehirSession(Func<Guid> hostId, Func<IReadOnlyList<IsimSehirPlayer>> players, TimeProvider time, IsimSehirSettings? remembered, Action<IsimSehirSettings> remember)`; `string Stage`; `const int MinPlayers = 2, MaxAnswerLength = 30, FinalSeconds = 10, ScoringSeconds = 60`.
- Eylemler (kurulum, yalnızca sahip): `settings` `{ categories, rounds, seconds, hardLetters }`, `begin`.
- `IsimSehirView(string Stage, bool IsHost, bool IsPlayer, IsimSehirSettings Settings, List<PlayerView> Players, int Round, char? Letter, int RemainingMs, bool Final, Dictionary<string,string> Mine, Dictionary<Guid,int> Filled, List<CategoryBoard>? Board, List<Guid> Finished, List<Guid> Winners)`; `PlayerView(UserDto User, int Total, int RoundPoints, bool Connected)`; `CategoryBoard(string Category, List<AnswerRow> Rows)`; `AnswerRow(Guid User, string? Text, bool Valid, int Same, int? Points)`.

- [ ] **Step 1: Failing tests** — `IsimSehirRulesTests`: `Clean("  ali   veli ")=="ali veli"`, `Clean("   ")==null`; `StartsWith("istanbul",'İ')` true, `StartsWith("Izmir",'İ')` false, `StartsWith("çorum",'C')` false, `StartsWith("ılgaz",'I')` true; `SameKey("İstanbul")==SameKey("istanbul  ")`. `IsimSehirSessionTests` (`IsimSehirTable` = `TabuTable` kalıbı: `Host`, `Add`, `Act`, `View`, `Time`, `SetConnected`): `Settings_HostOnly_AndValidated` (2 kategori → "En az 3 kategori seç.", rounds 7 → "Tur sayısı 5 ya da 10 olmalı.", seconds 75 → "Süre 60, 90 ya da 120 sn olmalı.", hardLetters ["X"] → "Bu harf seçilemez."), `Begin_NeedsTwoConnectedPlayers` ("En az 2 oyuncu gerekli."), `Begin_DrawsALetterFromThePool_StartsWriting` (Ğ/J/V hiç yok; `Stage=="writing"`, `Round==1`, `RemainingMs==90_000`), `Letters_NeverRepeatInAGame` (10 tur, J+V açık, 10 farklı harf), `Settings_RememberedForNextGame`.
- [ ] **Step 2: Run** `dotnet test --filter "IsimSehir"` → FAIL (types missing).
- [ ] **Step 3: Implement** kurallar, kurulum, `begin` (oyuncuları sabitle, ilk turu başlat), modül + DI kaydı.
- [ ] **Step 4: Run** → PASS. **Step 5: Commit** `feat(api): isim sehir rules and setup`.

### Task 2: Yazma aşaması (sunucu)

**Files:** Modify `IsimSehirSession.cs`; Test `IsimSehirSessionTests.cs`.

**Interfaces — Produces:** eylemler `answer` `{ round, category, text }` ve `done` `{ round }`; `Tick()` yazma süresini kapatır.

- [ ] **Step 1: Failing tests:**
  - `Answer_SavedAndOnlyVisibleToItsAuthor` — A yazar; `View(A).Mine["isim"]=="Ali"`, `View(B).Mine` boş, `View(B).Filled[A.Id]==1`, `View(B).Board==null`.
  - `Answer_Validation` — bilinmeyen kategori "Kategori bulunamadı.", 31 karakter "Cevap en fazla 30 karakter olabilir.", yanlış `round` sessizce yok sayılır (null, değişmez), izleyici "Bu turda oynamıyorsun.", boş metin taslağı siler.
  - `Done_RequiresAllCategoriesWithTheLetter` — eksik/harfe uymayan → "Önce tüm kategorileri harfe uygun doldur."
  - `Done_StartsTenSecondCountdown` — 30 sn sonra done → `Final==true`, `RemainingMs==10_000`; 85. sn'de done → kalan 5 sn korunur.
  - `Done_Twice_DoesNotExtendCountdown` — 5 sn sonra ikinci done, `RemainingMs==5_000`.
  - `TimeUp_TickLocksAndOpensScoring` — 90 sn → `Tick()` true, `Stage=="scoring"`, `Board` dolu, sonraki `answer` "Süre doldu.".
  - `Answer_AfterTimeIsUp_RejectedEvenBeforeTick` — 90 sn ilerlet, `Tick` çağırmadan `answer` → "Süre doldu." ve `Stage=="scoring"`.
  - `Draft_SurvivesDisconnect` — yaz, `SetConnected(false)`, `SetConnected(true)`, `Mine` aynı.
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement** (her `HandleAsync` ve `Tick` başında süre dolduysa önce kilitle). **Step 4: Run** → PASS. **Step 5: Commit** `feat(api): isim sehir writing stage`.

### Task 3: Puanlama, tur sonucu, bitiş (sunucu)

**Files:** Modify `IsimSehirSession.cs`; Test `IsimSehirSessionTests.cs`.

**Interfaces — Produces:** eylemler `score` `{ round, category, points }`, `finishScoring` `{ round }`, `next` (sahip).

- [ ] **Step 1: Failing tests:**
  - `Board_ShowsEveryAnswer_SameWordsCounted` — harf K, A "Kerem", B "kerem " → iki satırda `Same==2`; boş/harfe uymayan `Valid==false, Points==0`.
  - `Score_OnlyOwnValidAnswers_Visible` — A kendi geçerlisine 10 → `View(B)` satırında `Points==10`; geçersize "Bu cevap puanlanamaz."; 7 → "Puan 10, 5 ya da 0 olmalı."; başkasının cevabı diye bir yol yok (yalnızca kendi kategorisi).
  - `FinishScoring_NeedsAllOwnScored_ThenLocks` — eksikken "Önce tüm cevaplarını puanla."; bitirince `Finished` içerir, sonraki `score` "Puanlamanı bitirdin.".
  - `Scoring_ClosesWhenAllConnectedFinished` — B kopuk, A bitirir → `Stage=="result"`; B'nin puanlanmamışları 0.
  - `Scoring_TimesOutAfter60s` — 60 sn → `Tick()` → `result`, puanlanmamış 0.
  - `Result_TotalsAndRoundPoints` — `PlayerView.RoundPoints` ve `Total` doğru.
  - `NextRound_FollowsCurrentHost` — oda sahibi değişince eski sahip "Bunu yalnızca oda sahibi yapabilir.", yeni sahip `next` → `writing`, `Round==2`, yeni harf, taslaklar temiz.
  - `LastRound_FinishesWithWinners_TieAllowed` — 5 tur sonra `next` → `finished`, `IsFinished`, eşit puanda `Winners` iki kişi.
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement.** **Step 4: Run** → PASS. **Step 5: Commit** `feat(api): isim sehir scoring and results`.

### Task 4: Hub üzerinden uçtan uca

**Files:** Create `IsimSehirHubTests.cs` (`TabuHubTests` kalıbı: iki kullanıcı, oda, `SelectGame("isim-sehir")`, `StartGame`, `GameAction`).

- [ ] **Step 1: Tests:** `Writing_OtherAnswersNeverSentOverTheWire` — A "Zürafa" benzeri benzersiz metin yazar; yazma süresince B'nin aldığı tüm ham `RoomState` JSON'larında metin yok; süre dolup tick'ten sonra B'nin görünümünde var. `FullRound_OverTheHub` — begin → answer → done → 10 sn → scoring → score → finishScoring → result.
- [ ] **Step 2: Run** → bu noktada PASS beklenir; geçmezse hata sunucudadır (systematic-debugging). **Step 3: Commit** `test(api): isim sehir over the hub`.

### Task 5: Web — kayıt, türler, kurulum ekranı

**Files:** Create `isim-sehir/types.ts` (sunucu kayıtlarının camelCase karşılığı), `fixtures.ts`, `IsimSehir.tsx`, `IsimSehirSetup.tsx` (+ test); Modify `pages/Room.tsx` (`GAMES`: `{ key: 'isim-sehir', name: 'İsim Şehir', blurb: 'Harf çekilir, kategorileri herkesten önce doldur.', ready: true }`, `GAME_SCREENS`), `index.html` (viewport `interactive-widget=resizes-content`).

- [ ] **Step 1: Failing tests** `IsimSehirSetup.test.tsx`: sahip kategori çipine dokununca `settings` tam ayar nesnesiyle gider; 3 seçiliyken çip kapatılamaz (disabled); tur 5/10, süre 60/90/120 segmentli; J/V anahtarları; "Başlat" → `begin`; sahip olmayan aynı ekranı salt okunur görür ("Oda sahibi ayarlıyor"). `Room.test.tsx`: lobide "İsim Şehir" seçilebilir (`SelectGame`, `'isim-sehir'`).
- [ ] **Step 2: Run** `npx vitest run src/games/isim-sehir src/pages/Room.test.tsx` → FAIL. **Step 3: Implement** (çipler ≥48px, tek sütun, Tabu kurulum ekranının görsel dili). **Step 4:** PASS. **Step 5: Commit** `feat(web): isim sehir setup`.

### Task 6: Web — yazma ekranı (mobil öncelikli)

**Files:** Create `games/useWakeLock.ts` (+ test), `IsimSehirWriting.tsx` (+ test).

**Interfaces — Produces:** `useWakeLock(active: boolean): void`.

- [ ] **Step 1: Failing tests** (`vi.useFakeTimers` ile):
  - `shows the letter, timer and one field per category with mobile keyboard hints` — alan sayısı = kategori; `enterkeyhint` "next"/son "done", `autocapitalize="words"`, `autocomplete="off"`, `maxlength=30`.
  - `debounces answers by 300ms` — "Ali" yaz → 299 ms'de çağrı yok, 300 ms'de tek `answer { round, category:'isim', text:'Ali' }`.
  - `Enter_MovesToNextField` — Enter sonrası odak ikinci alanda; sonuncuda Enter odağı bırakır.
  - `warns when the answer does not start with the letter` — harf K, "Ali" → "K ile başlamalı".
  - `Done_FlushesPendingAnswerFirst` — son alana yazıp hemen "Bitti!" → `answer` çağrısı `done`'dan önce.
  - `Bitti is disabled until every field starts with the letter`.
  - `final countdown vibrates once and turns the bar red` — `final:false→true` render'ında `navigator.vibrate` bir kez.
  - `fills fields from the server draft but never overwrites the focused field`.
  - `spectator sees counts, no fields` (`isPlayer:false`) ve her oyuncu için "4/6" dolu sayısı.
  - `useWakeLock` — `active` iken `navigator.wakeLock.request('screen')`, false olunca `release`; API yoksa hata yok.
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement** Global Constraints'teki "Mobil gereksinimler"e göre (yapışkan üst çubuk: harf + süre + Bitti!; `useCountdown`; `visibilitychange`'te flush). **Step 4:** PASS. **Step 5: Commit** `feat(web): isim sehir writing screen`.

### Task 7: Web — puanlama, tur sonucu, bitiş

**Files:** Create `IsimSehirScoring.tsx`, `IsimSehirResult.tsx` (+ testler); Modify `IsimSehir.tsx`.

- [ ] **Step 1: Failing tests:**
  - Scoring: "Senin cevapların" bölümünde her geçerli cevap için 10/5/0 segmentli grup (`role="radiogroup"`, seçilen `aria-checked`); dokununca `score { round, category, points }`; geçersiz cevap "0 — puanlanamaz" etiketiyle, butonsuz; `Same>1` olan satırda "2 kişi yazdı" rozeti; diğer oyuncuların verdiği puan satırında görünür, puanlamadıysa "…"; yapışkan "Puanlamayı bitir (35)" tümü puanlanana kadar disabled, basınca `finishScoring`; bitirince butonlar kilitli ve "Diğerleri bekleniyor"; kalan süre görünür.
  - Result: tur puanlarına göre sıralı liste (bu tur +x, toplam); sahipte "Sonraki tur" → `next`, diğerlerinde "Oda sahibi sonraki turu başlatacak"; bitişte kazanan(lar) başlıkta, eşitlikte "Berabere: A ve B", sahipte "Lobiye dön" (`EndGame`, Tabu sonuç ekranı gibi).
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement** (`useWakeLock(true)` puanlamada da). **Step 4:** PASS + tüm web paketi + `npm run build` + `npm run lint`. **Step 5: Commit** `feat(web): isim sehir scoring and results`.

### Task 8: Telefonda uçtan uca deneme ve yayın

- [ ] **Step 1:** Yerel API + web; Playwright (`channel:'chrome'`, iPhone ölçüsü 390×844, `hasTouch`, `isMobile`) ile iki kullanıcı: kayıt → oda → İsim Şehir → kurulum → yazma (Enter ile alanlar arası) → Bitti! → puanlama → sonuç → 2. tur → lobiye dön. Her aşamanın ekran görüntüsünü al ve **bak**: alanlar klavye/üst çubuk altında kalmıyor, butonlar başparmak boyunda, yatay taşma yok.
- [ ] **Step 2:** API ve web paketlerinin tamamı çıkış koduyla yeşil; kullanıcı onayıyla main'e birleştir ve gönder; Render/Vercel'de yayın sonrası sağlık kontrolü.
