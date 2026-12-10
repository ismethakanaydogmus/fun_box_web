# Fun Box — Plan 6: Karışık Kelimeler Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Karışık Kelimeler oyunu. Lobiden seçilir. Herkes aynı karışık harfleri görür ve 45 saniye içinde yazarak tahmin eder. Tahminler sohbet gibi bir akışta herkese görünür. İlk doğru tahmin turu bitirir ve boş kutucuk sayısı kadar puan alır. 20 saniye kala ilk harf açılır. Sonraki kelimeye oda sahibi geçer. Havuzda yaklaşık 2500 yaygın Türkçe kelime vardır ve kelimeler oyunlar arasında da tekrar etmez.

**Architecture:** Kalıp Kim Daha Muhtemel ile aynıdır, ama kod ondan bağımsızdır.
- Oyuna özel mantığın tamamı `KarisikSession`'da, saf C# olarak yazılır ve `FakeTimeProvider` ile birim testlenir.
- Aşamalar: `setup → playing → roundOver → … → finished`.
- Tur süresi ve ipucu zamanı sunucuda tutulur. `Tick()` ipucunu açar ve süreyi kapatır; doğru tahmin turu hemen kapatır.
- Kelimeler bu oyunun kendi tablolarında (`KarisikWords`, `SeenWords`) durur ve kendi kaynağından (`IKarisikWordSource`) çekilir.
- Web'de ekranlar `games/karisik-kelimeler/` altındadır. Tur ve tur sonu aynı ekrandır; değişen yalnızca alt çubuk ve cevap kutucuklarıdır.

**Tech Stack:** Plan 1–5 ile aynı. Yeni bağımlılık yok.

**Spec:** `docs/superpowers/specs/2026-12-10-karisik-kelimeler-design.md` (+ ana belge `2026-12-08-fun-box-design.md` §8 Odalar, §12 Görsel tasarım).

## Global Constraints

- Plan 1–5'in Global Constraints'i aynen geçerli: Türkçe arayüz, mobil öncelik, rastgelelik için `RandomNumberGenerator`, zaman için `TimeProvider`, commit'lerde Claude imzası yok.
- **Bağımsızlık (spec §10):**
  - Yeni kod yalnızca `api/FunBox.Api/Games/KarisikKelimeler/`, `api/FunBox.Api/Data/KarisikWord.cs` + `SeenWord.cs`, `web/src/games/karisik-kelimeler/` ve `Karisik*` test dosyalarında durur.
  - Tabu, Tombala, İsim Şehir ve Kim Daha Muhtemel klasörlerinden hiçbir şey `using`/`import` edilmez; o klasörlerdeki dosyalar değişmez.
  - Değişebilecek ortak dosyalar: `Program.cs` (DI ve seed), `FunBox.Api.csproj` (JSON kopyalama), `AppDbContext.cs`, `Migrations/`, `pages/Room.tsx`, `pages/Room.test.tsx`.
  - Kullanılabilecek ortak web parçaları: `games/useCountdown.ts`, `games/useGameAction.ts`, `games/useWakeLock.ts`, `ui/*`, `lib/*`.
- **Oyun kuralları:**
  - Oyun anahtarı `karisik-kelimeler`. Lobide ad "Karışık Kelimeler", açıklama "Karışık harflerden kelimeyi ilk sen bul.".
  - En az **2** oyuncu. `begin`, bağlı oyuncu 2'den azsa "En az 2 oyuncu gerekli." döner.
  - Kelime sayısı **10 / 15 / 20 / 30 / 40 / 50** (varsayılan 10). Ayar `Room.GameMemory["karisik-kelimeler"]`'de sonraki oyuna taşınır.
  - Tur **45 sn**. İpucu **20 sn kala** (turun 25. saniyesinde) açılır: kelimenin ilk harfi. En fazla bir harf açılır.
  - Puan = doğru tahmin anındaki boş kutucuk sayısı: ipucundan önce `uzunluk`, sonra `uzunluk − 1`. Yalnızca ilk doğru tahmin eden alır. Kimse bilemezse kimse almaz.
  - Oyuncular `begin` anında bağlı olanlardır. Sonradan gelen ya da o an bağlı olmayan kişi izler: akışı görür, tahmin gönderemez.
  - Kazananlar en yüksek toplamı paylaşan herkestir. Sıralamada eşit puanlılar aynı sırayı paylaşır (1, 2, 2, 4).
- **Tahmin:**
  - Karşılaştırma `tr-TR` küçük harfe çevrilmiş ve baştan/sondan kırpılmış metinle yapılır ("İ"↔"i", "I"↔"ı").
  - Kırpılmış tahmin boşsa "Tahmin boş olamaz.", 20 karakterden uzunsa "Tahmin en fazla 20 karakter olabilir.".
  - Aynı oyuncunun iki tahmini arasında **1 sn** beklenir; erken gelen "Biraz bekle." ile reddedilir ve akışa düşmez.
  - Akışta görünen metin, kırpılmış ama harf büyüklüğü korunmuş tahmindir. Bir turda en fazla **200** satır tutulur; fazlası en eskiden düşer.
- **Gizlilik:** Tur sürerken hiçbir mesajda kelime gitmez. İlk harf yalnızca ipucu zamanı gelince gider. Kelime `roundOver` ve `finished` aşamalarında gider.
- **Karıştırma:** Sunucu yapar, `RandomNumberGenerator` ile. Karışık sıra kelimenin kendisiyle aynı olamaz.
- **Kelime havuzu (spec §6):**
  - JSON: `api/FunBox.Api/Data/karisik-kelimeler.tr.json`, biçim `["kalem", "deniz", ...]` (yalnız küçük harfli kelimeler).
  - 4–9 harf, yalnız `abcçdefgğhıijklmnoöprsştuüvyz` harfleri.
  - Bantlar: kısa 4–5, orta 6–7, uzun 8–9.
  - Hedef yaklaşık 2500 kelime. Testlerin alt sınırları: toplam ≥ **2200**, her bantta ≥ **500**.
  - Öncelik: yaygınlık > harfleri başka kelime oluşturmaz > toplam ~2500 > bant eşitliği.
  - Seeder dosyada olmayan kelimeleri siler; "görüldü" kayıtları onlarla birlikte silinir (cascade).
  - Kelime, turu açılırken yalnızca o oyunun oyuncuları için "görüldü" kaydedilir.
  - Her oyunda üç bandın sırası `begin`'de karıştırılır; `r`. tur bu sıranın `(r−1) mod 3`. bandından gelir.

### Mobil gereksinimler

- Tur ekranı ekranın görünür yüksekliğini dolduran bir sütundur: üstte kelime kartı, ortada akış (tek kayan alan), altta giriş. Klavye açılınca da kart ve giriş görünür kalır. Yükseklik `window.visualViewport.height`'tan okunur (oyun klasöründe `useViewportHeight`).
- Harf kutucukları en az 40px, 9 harfte de tek satıra sığar (390px ekran). Cevap kutucukları biraz daha küçüktür.
- Giriş: `autoCapitalize="none"`, `autoCorrect="off"`, `spellCheck={false}`, `enterKeyHint="send"`, `maxLength={20}`. Gönderince alan temizlenir ve odak alanda kalır (klavye kapanmaz).
- Dokunma hedefleri en az 48px. Sabit alt çubuklar `env(safe-area-inset-bottom)` dolgusu alır.
- Son 10 saniyede geri sayım `text-brick` olur. Tur ve tur sonunda `useWakeLock(true)` açıktır.
- "Doğru bildi" bildirimi ekranın ortasında, büyüyerek gelir ve ~2 sn sonra söner; `motion-reduce` altında yalnız belirip kaybolur. Bildirimle birlikte `navigator.vibrate?.(60)`.
- 20 oyuncuda ve 200 satırlık akışta da yatay taşma olmaz.

## Review Focus

1. **Kelime sızıntısı ağ trafiğinde:** Tur sürerken herkesin aldığı ham `RoomState` JSON'unda kelime geçmemeli; ipucundan önce ilk harf de gitmemeli. → Task 5 `Playing_WordNeverSentOverTheWire`.
2. **İpucu anının yayınlanması:** Kimse bir şey yapmasa da 25. saniyede `Tick()` bir kez true dönmeli ki herkes ipucunu görsün. → Task 3 `Hint_OpensAt20sLeft_AndTickBroadcastsItOnce`.
3. **Aynı anda iki doğru tahmin:** İkincisi "Tur bitti." almalı, puanı yalnız ilki almalı, akışta yalnız ilki yeşil olmalı. → Task 3 `SecondCorrectGuess_IsRejected`.
4. **Süre dolduktan sonra, tick'ten önce gelen tahmin:** Reddedilmeli, tur kapanmalı, sonraki `Tick()` true dönmeli. → Task 3 `LateGuess_ClosesRound_AndTheNextTickBroadcastsIt`.
5. **Türkçe büyük/küçük harf:** "KALEM", " Kalem ", "kalem" doğru; "IŞIK" kelimesine "ışık" doğru, "isik" yanlış. → Task 3 `Guess_MatchesTurkishCaseAndSpaces`.

---

## Dosya Yapısı

```
api/FunBox.Api/Data/
  karisik-kelimeler.tr.json  ~2500 kelime: ["kalem", ...]
  KarisikWord.cs             varlık (Id, Text)
  SeenWord.cs                varlık (UserId, WordId, SeenAt)
  AppDbContext.cs            + iki DbSet ve yapılandırma (değişir)
  Migrations/<ts>_KarisikWords.cs
api/FunBox.Api/Games/KarisikKelimeler/
  KarisikRules.cs            Normalize, Scramble, Points, Band
  KarisikWordSeeder.cs       JSON → tablo (ekle, dosyada olmayanı sil)
  KarisikWordSource.cs       IKarisikWordSource + EF uygulaması
  KarisikViews.cs            ayar ve görünüm kayıtları
  KarisikSession.cs          kurulum + tur makinesi + puan + Tick
  KarisikModule.cs           IGameModule, GameMemory
api/FunBox.Api.Tests/
  KarisikWordPoolTests.cs, KarisikRulesTests.cs, KarisikWordSourceTests.cs, FakeKarisikWords.cs,
  KarisikTable.cs, KarisikSessionTests.cs, KarisikHubTests.cs
web/src/games/karisik-kelimeler/
  types.ts, fixtures.ts, Karisik.tsx (aşama seçici), useViewportHeight.ts,
  parts.tsx (LetterTiles, AnswerSlots, Feed), KarisikSetup.tsx,
  KarisikRound.tsx (tur + tur sonu), SolvedBanner.tsx, KarisikFinished.tsx (+ testleri)
web/src/pages/Room.tsx       GAMES + GAME_SCREENS kaydı (değişir)
```

---

### Task 1: Kelime havuzu ve kalite testleri

**Files:** Create `api/FunBox.Api/Data/karisik-kelimeler.tr.json`, `api/FunBox.Api.Tests/KarisikWordPoolTests.cs`. Modify `FunBox.Api.csproj` (`<Content Update="Data/karisik-kelimeler.tr.json" CopyToOutputDirectory="PreserveNewest" />`, Kim Daha Muhtemel satırının yanına).

**Interfaces — Produces:** JSON biçimi `["kalem", ...]`.

- [ ] **Step 1: Failing tests** (`KarisikWordPoolTests`, JSON'u `AppContext.BaseDirectory/Data/` altından okur):
  - `Pool_HasAtLeast2200Words`.
  - `EveryWord_Is4To9AllowedLetters`: regex `^[abcçdefgğhıijklmnoöprsştuüvyz]{4,9}$`.
  - `Words_AreUnique`.
  - `EachBand_HasAtLeast500`: kısa 4–5, orta 6–7, uzun 8–9.
  - `NoTwoWords_AreAnagrams`: harfleri sıralanmış hali aynı olan iki kelime yok.
  - `NoBannedWords`: yasaklı kök listesi (kaba söz, argo, din, etnik köken, hastalık, cinsellik, alkol ve uyuşturucu adları); kök kelimenin başında eşleşir, sahte eşleşmeler için istisna listesi tutulur.
- [ ] **Step 2: Run** `dotnet test --filter "KarisikWordPool"` → FAIL (dosya yok).
- [ ] **Step 3: Kelimeleri yaz ve denetle.**
  - Scratchpad'de konu başına dosyalar (ev, mutfak, yiyecek, içecek, doğa, hava, hayvanlar, bitkiler, beden, giyim, meslekler, şehir, ulaşım, okul, iş, spor, müzik ve sanat, zaman, duygular, renkler, sıfatlar, eşyalar, teknoloji, tatil). Sözlükteki yalın hal; özel isim, marka, kısaltma, şapkalı harf yok.
  - Denetim betiği (scratchpad'de, projeye girmez):
    - Açık bir Türkçe sıklık listesi (ör. OpenSubtitles tabanlı FrequencyWords `tr_50k`) ayrı, boş bir klasöre indirilir. Listenin ilk **20 000** sırasında olmayan kelime elenir. Uzun bantta kelime az kalırsa sınır en fazla **30 000**'e çıkarılır.
    - Geniş kelime listesi = sıklık listesinin tamamı + erişilebilirse TDK madde başları. Harfleri bu listede başka bir kelimeyi (havuzdaki kelimenin kendisi ve onun çekimli halleri hariç) oluşturan kelime elenir. Çekimli hal ayrımı yapılamayan durumda şüpheli kelime elenir.
    - Betik bant sayılarını ve elenenleri (sebebiyle) raporlar.
  - Elenenlerin yerine yenileri yazılır, betik yeniden çalıştırılır. Hedef ~2500, bantlar yaklaşık eşit (öncelik sırası Global Constraints'te).
  - Son listede her kelime tek tek okunur: herkesin bildiği bir kelime mi? Değilse çıkarılır.
  - Kelimeler alfabetik sırayla, satır başına bir kelime olacak biçimde yazılır.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `content(karisik-kelimeler): word pool with quality tests` (mesaja bant sayıları ve kullanılan denetim listeleri yazılır).

### Task 2: Kelime tabloları, seed ve kaynak

**Files:** Create `Data/KarisikWord.cs`, `Data/SeenWord.cs`, `Games/KarisikKelimeler/KarisikRules.cs` (yalnız `Band`), `Games/KarisikKelimeler/KarisikWordSeeder.cs`, `Games/KarisikKelimeler/KarisikWordSource.cs`, migration `KarisikWords`, tests `KarisikWordSourceTests.cs`, `FakeKarisikWords.cs`. Modify `AppDbContext.cs`, `Program.cs`.

**Interfaces — Produces:**
- `class KarisikWord { int Id; string Text; }` → tablo `KarisikWords`, `Text` en fazla 9, benzersiz.
- `class SeenWord { Guid UserId; int WordId; DateTimeOffset SeenAt; }` → tablo `SeenWords`, anahtar `(UserId, WordId)`; kullanıcıya ve kelimeye cascade FK.
- `enum WordBand { Short, Medium, Long }`; `static WordBand KarisikRules.BandOf(int length)` (4–5 Short, 6–7 Medium, 8–9 Long).
- `static Task KarisikWordSeeder.SeedAsync(AppDbContext db, string jsonPath)`: dosyadaki yeni kelimeleri ekler, dosyada olmayanları siler (liste boşsa silmez).
- `record KarisikWordDto(int Id, string Text)`.
- `interface IKarisikWordSource { Task<KarisikWordDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame, WordBand band); }`
  - İstenen banttan, oyunda kullanılmamış, hiçbir oyuncunun görmediği bir kelime; yoksa en az görülen, sonra en eski görülen.
  - O bantta oyunda kullanılmamış kelime kalmadıysa diğer bantlara bakar (Short, Medium, Long sırasıyla). Hiç kalmadıysa `null`.
  - Seçilen kelimeyi oyuncuların hepsi için "şimdi görüldü" kaydeder (`unnest` + `ON CONFLICT DO UPDATE`).
- `Program.cs`: `AddSingleton<IKarisikWordSource, EfKarisikWordSource>()`; seed, Kim Daha Muhtemel seed'inden sonra.
- `FakeKarisikWords(params string[] words)`: verilen kelimeleri sırayla verir (bant uyuyorsa önce o bant, yoksa ilk kullanılmamış), `Fail` bayrağıyla hata fırlatır, `Draws` listesinde istenen bantları tutar.

- [ ] **Step 1: Failing tests** (`KarisikWordSourceTests`, Testcontainers + gerçek seed):
  - `Seed_LoadsThePool_IsIdempotent_AndDropsRemovedWords`: sayım ≥ 2200; ikinci seed sayıyı değiştirmez; iki kelimelik geçici dosya ile seed → sayım 2 (transaction geri alınır).
  - `Draw_ReturnsAWordOfTheAskedBand`.
  - `Draw_PrefersWordsNoPlayerHasSeen`.
  - `Draw_WhenAllSeen_PicksLeastThenOldestSeen`.
  - `Draw_RecordsSeenForEveryPlayer_AndSkipsUsedInGame`.
  - `Draw_FallsBackToOtherBands_ThenNull`.
- [ ] **Step 2: Run** `dotnet test --filter "KarisikWordSource"` → FAIL.
- [ ] **Step 3: Implement**, migration `dotnet ef migrations add KarisikWords` (yalnız iki yeni tablo oluşturmalı; başka tabloya dokunan satır varsa durup incele).
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat(api): karisik kelimeler word tables, seed and source`.

### Task 3: Kurallar ve tur (sunucu)

**Files:** Modify `KarisikRules.cs`. Create `KarisikViews.cs`, `KarisikSession.cs`, `KarisikModule.cs`, `KarisikTable.cs`, `KarisikRulesTests.cs`, `KarisikSessionTests.cs`. Modify `Program.cs` (`AddSingleton<IGameModule, KarisikModule>()`).

**Interfaces — Produces:**
- `KarisikRules`:
  - `static string Normalize(string text)`: `Trim()` + `ToLower(tr-TR)`.
  - `static string Scramble(string word, Func<int, int> next)`: Fisher–Yates; sonuç `word`'e eşitse yeniden dener (en fazla 20 deneme, sonra ilk iki farklı harfi takas eder). `next(n)` 0..n−1 verir; üretimde `RandomNumberGenerator.GetInt32`.
  - `static int Points(int length, bool hinted) => hinted ? length - 1 : length`.
  - `const int RoundSeconds = 45, HintSecondsLeft = 20, MaxGuessLength = 20, MaxFeed = 200;` `static readonly TimeSpan GuessCooldown = 1 sn`.
- `record KarisikPlayer(UserDto User, bool Connected)`; `record KarisikSettings(int Words)`, `Default = new(10)`.
- `KarisikSession(Func<Guid> hostId, Func<IReadOnlyList<KarisikPlayer>> players, IKarisikWordSource words, TimeProvider time, KarisikSettings? remembered, Action<KarisikSettings> remember, Func<int, int>? random = null)`; `MinPlayers = 2`; `WordOptions = [10, 15, 20, 30, 40, 50]`.
- Eylemler:
  - `settings { words }` (yalnız sahip, yalnız kurulumda).
  - `begin` (yalnız sahip): bant sırasını karıştırır, ilk kelimeyi çeker.
  - `guess { round, text }`.
  - `next { round }` (yalnız o anki sahip, yalnız `roundOver`).
  - Eski `round` ile gelen `guess`/`next` sessizce yok sayılır (null döner).
- `record KarisikView(string Stage, bool IsHost, bool IsPlayer, KarisikSettings Settings, List<KarisikPlayerView> Players, int Round, string? Scrambled, int Length, string? Hint, string? Word, int RemainingMs, int CooldownMs, List<FeedRow> Feed, Solved? Solved, List<Guid> Winners)`.
  - `record KarisikPlayerView(UserDto User, int Total, bool Connected)`.
  - `record FeedRow(int Id, Guid User, string Text, bool Correct, int Points)`; `Id` tur içinde artan sıra numarası.
  - `record Solved(Guid User, int Points)`; turda kimse bilemediyse `null`.
  - `Scrambled`/`Length`: `playing` ve `roundOver`'da dolu. `Hint`: ipucu zamanı geldiyse ilk harf, yoksa `null`. `Word`: yalnız `roundOver` ve `finished`'de. `RemainingMs`: yalnız `playing`'de. `CooldownMs`: izleyen kişinin kalan bekleme süresi. `Winners`: yalnız `finished`'de.
- Mesajlar: "En az 2 oyuncu gerekli.", "Kelime sayısı 10, 15, 20, 30, 40 ya da 50 olmalı.", "Bunu yalnızca oda sahibi yapabilir.", "Oyun başladı.", "Oyun başlamadı.", "Bu turda oynamıyorsun.", "Tur bitti.", "Biraz bekle.", "Tahmin boş olamaz.", "Tahmin en fazla 20 karakter olabilir.", "Şu an sonraki kelime yok.", "Kelime alınamadı, tekrar dene.", "Kelime bulunamadı.", "Oyun bitti.", "Odada değilsin.".

- [ ] **Step 1: Failing tests.**
  - `KarisikRulesTests`:
    - `Normalize_TurkishCaseAndSpaces`: `Normalize(" KALEM ") == "kalem"`, `Normalize("IŞIK") == "ışık"`, `Normalize("İNCİR") == "incir"`.
    - `Scramble_IsAPermutation_NeverTheWord`: 1000 denemede harf çokluğu aynı, sonuç ≠ kelime ("kalem", "anne", "baba").
    - `Points_DropByOneAfterHint`: `Points(5,false)==5`, `Points(5,true)==4`.
  - `KarisikSessionTests` (`KarisikTable`: `Host`, `Add`, `SetConnected`, `Act`, `Guess(u, text)`, `View`, `V`, `Begin`, `Next`, `Time`, `Words` = `FakeKarisikWords("kalem", "deniz", "pencere", ...)`):
    - `Settings_HostOnly_Validated_AndRemembered`.
    - `Begin_NeedsTwoConnectedPlayers`.
    - `Begin_WithAnEmptyPool_StaysInSetup`: "Kelime bulunamadı.".
    - `Begin_StartsRound`: `Stage=="playing"`, `Round==1`, `Length==5`, `Scrambled` "kalem"in harfleri ama ≠ "kalem", `Word==null`, `Hint==null`, `RemainingMs==45_000`.
    - `Bands_RotateInTheShuffledOrder`: 6 turda `Words.Draws` = karışık sıra iki kez.
    - `Guess_GoesToTheFeed_ForEveryone`: yanlış tahmin herkeste `Feed` satırı olarak görünür, `Correct==false`.
    - `Guess_Validation`: boş, 21 karakter, izleyici, `setup`'ta.
    - `Guess_Cooldown_OneSecond`: 0,5 sn sonra "Biraz bekle." ve akışa düşmez; `View(u).CooldownMs` ~500; 1 sn sonra kabul.
    - `Guess_MatchesTurkishCaseAndSpaces` (Review Focus 5).
    - `CorrectGuess_EndsRound_GivesLengthPoints`: `Stage=="roundOver"`, `Solved==(A,5)`, `Word=="kalem"`, akıştaki satır `Correct==true`, `Points==5`, A'nın `Total==5`.
    - `CorrectAfterHint_GivesOneLess`: 25 sn sonra doğru → 4.
    - `SecondCorrectGuess_IsRejected` (Review Focus 3): ilk doğrudan sonra B'nin doğru tahmini "Tur bitti.", akışta yalnız bir yeşil satır.
    - `Hint_OpensAt20sLeft_AndTickBroadcastsItOnce` (Review Focus 2): 24,9 sn'de `Tick()==false`, `Hint==null`; 25 sn'de `Tick()==true`, `Hint=="k"`; sonraki `Tick()==false`.
    - `TimeUp_NobodyScores_WordRevealed`: 45 sn'de `Tick()==true`, `roundOver`, `Solved==null`, `Word=="kalem"`, toplamlar 0.
    - `LateGuess_ClosesRound_AndTheNextTickBroadcastsIt` (Review Focus 4).
    - `Feed_KeepsTheLast200`: 205 tahminde (zaman ilerletilerek) `Feed.Count==200`, ilk satır `Id==6`.
    - `Next_HostOnly_StartsNextWord_ClearsFeed`: yeni `Round`, boş akış, `Solved==null`, `RemainingMs==45_000`; eski `round` ile `next` yok sayılır.
    - `DrawFails_StateUnchanged`: "Kelime alınamadı, tekrar dene.".
    - `LastWord_NextFinishes_WinnersShareTheTop`.
    - `LateJoiner_Spectates_SeesTheFeed`.
    - `Disconnected_PlayerKeepsTotal_AndRoundStillTimesOut`.
- [ ] **Step 2: Run** `dotnet test --filter "Karisik"` → FAIL.
- [ ] **Step 3: Implement.**
  - Her `HandleAsync` ve `Tick` başında önce `Advance()` çalışır: ipucu zamanı yeni geldiyse "değişti" sayılır; süre dolduysa tur kapanır. Bir eylem reddedilse de durumu değiştirdiyse `_unbroadcast = true`; `Tick()` bunu bir kez true döndürüp sıfırlar.
  - Doğru tahmin `Advance()`'ten sonra, aynı kapı (room gate) içinde değerlendirilir; ilk doğru turu kapatır.
  - `begin` ve `next` kelimeyi kaynaktan `await` ile çeker; kaynak hata fırlatırsa durum değişmez.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat(api): karisik kelimeler rules, rounds and scoring`.

### Task 4: Hub üzerinden uçtan uca

**Files:** Create `KarisikHubTests.cs` (Kim Daha Muhtemel'in hub testi kalıbında ama ondan bağımsız: iki ya da üç kullanıcı, oda, `SelectGame("karisik-kelimeler")`, `StartGame`, `GameAction`). Gerçek EF kaynağı ve seed edilmiş havuz kullanılır.

- [ ] **Step 1: Failing tests:**
  - `Playing_WordNeverSentOverTheWire` (Review Focus 1): bir oyuncu yanlış tahmin yapar; ipucundan önce alınan her durumda `"hint":null` vardır. Ardından oyun saati 45 sn ilerletilir; tur sonu görünümünden kelime öğrenilir. Tur sonundan **önce** tüm istemcilerin aldığı her ham JSON'da bu kelime geçmez.
  - `FullGame_OverTheHub`: 10 kelime. Her turda oyunculardan biri doğru tahmin eder ya da süre dolar; `next` ile geçilir. Sonda `finished`, kazanan ve toplamlar beklenen değerdedir.
- [ ] **Step 2: Run** → FAIL. **Step 3:** gerekirse düzelt. **Step 4:** PASS.
- [ ] **Step 5: Commit** `test(api): karisik kelimeler over the hub`.

### Task 5: Web — türler, kurulum ve lobi kaydı

**Files:** Create `karisik-kelimeler/types.ts`, `fixtures.ts`, `Karisik.tsx`, `KarisikSetup.tsx` (+ test). Modify `pages/Room.tsx`, `pages/Room.test.tsx`.

**Interfaces — Produces:**
- `types.ts`: sunucu kayıtlarının camelCase karşılığı (`KarisikView`, `KarisikPlayerView`, `FeedRow`, `Solved`), `WORD_OPTIONS = [10, 15, 20, 30, 40, 50]`, `MIN_PLAYERS = 2`, `ROUND_MS = 45_000`, `HURRY_MS = 10_000`.
- `fixtures.ts`: kullanıcılar `me`, `host`, `ayse`, `can`; `setupView`, `playingView`, `roundOverView`, `finishedView`.
- `Karisik.tsx`: `room.game`'den görünümü alır, aşamaya göre ekran seçer (`setup` → `KarisikSetup`, `playing`/`roundOver` → `KarisikRound`, `finished` → `KarisikFinished`).

- [ ] **Step 1: Failing tests** (`KarisikSetup.test.tsx`):
  - Oda sahibi 6 seçeneği görür, seçince `settings { words }` gider; seçili olan işaretlidir.
  - Bağlı oyuncu 2'den azken "Başlat" kapalıdır ve "En az 2 oyuncu gerekli" yazar.
  - Sahip olmayan "Oda sahibi ayarlıyor, başlatınca oyun başlar." görür, seçenekler kapalıdır.
  - Kural satırı: "Karışık harflerden kelimeyi bul. İlk bilen, boş kutucuk kadar puan alır. 20 saniye kala ilk harf açılır.".
  - `Room.test.tsx`: lobide "Karışık Kelimeler" seçilebilir ve oynanabilir.
- [ ] **Step 2: Run** (PowerShell) `npx vitest run src/games/karisik-kelimeler src/pages/Room.test.tsx` → FAIL.
- [ ] **Step 3: Implement.** **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): karisik kelimeler setup`.

### Task 6: Web — tur ekranı

**Files:** Create `useViewportHeight.ts`, `parts.tsx`, `KarisikRound.tsx` (+ test). Modify `Karisik.tsx`.

**Interfaces — Produces:**
- `parts.tsx`:
  - `LetterTiles({ letters: string, dimIndex?: number })`: her harf bir taş; `dimIndex` soluk gösterilir. `aria-label="Karışık harfler"`, harfler büyük harfle (`tr-TR`) gösterilir.
  - `AnswerSlots({ length, word?, hint? })`: `length` kutucuk; `word` varsa hepsi dolu, yoksa `hint` varsa ilki dolu. Her kutucuk `aria-label` "boş" ya da harf.
  - `Feed({ rows, players, meId, solved?, timedOut })`: `role="log"`, `aria-label="Tahminler"`. Satır: avatar, isim, tahmin. Doğru satır yeşil ve "✓ doğru bildi, +N" eki taşır. `timedOut` ise sona "Süre doldu" satırı. Kendi satırlarım hafifçe ayrışır. Yeni satırda en alta kayar.
- `useViewportHeight(): number`: `visualViewport` boyut olayını dinler.

- [ ] **Step 1: Failing tests** (`KarisikRound.test.tsx`, oynama aşaması):
  - Kelime numarası ("Kelime 3/10"), karışık harfler ve 5 boş cevap kutucuğu görünür; geri sayım `aria-label="Kalan süre"` ile "45" gösterir.
  - Son 10 saniyede geri sayım kırmızıdır.
  - İpucu gelince ilk cevap kutucuğu harfle dolar ve karışık harflerden biri soluk görünür; puan bilgisi "Şimdi bilen 4 puan alır" olur (önce "5 puan").
  - Yazıp Enter'a basınca `guess { round, text }` gider, alan temizlenir ve odak alanda kalır. "Gönder" düğmesi de gönderir.
  - Boş metin gönderilmez. `cooldownMs > 0` iken gönderme kapalıdır.
  - Akış: her satırda isim ve tahmin; kendi satırım işaretli; doğru satır yeşil ve "doğru bildi, +5" metnini taşır.
  - İzleyici giriş alanı görmez, "İzliyorsun" notu görür, akışı görür.
  - Giriş özellikleri: `autocapitalize="none"`, `autocorrect="off"`, `spellcheck="false"`, `maxlength="20"`.
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement.** Tur ekranı `useViewportHeight` yüksekliğinde bir sütundur; yalnız akış kayar. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): karisik kelimeler round screen`.

### Task 7: Web — tur sonu, bildirim ve bitiş

**Files:** Create `SolvedBanner.tsx`, `KarisikFinished.tsx` (+ testleri). Modify `KarisikRound.tsx` (tur sonu hali), `Karisik.tsx`.

- [ ] **Step 1: Failing tests:**
  - Tur sonu: giriş alanı yok; cevap kutucukları doğru kelimeyle dolu; akış yerinde; kısa sıralama (eşit puanlı aynı sıra, `aria-label` "1. ayse, 12 puan" biçiminde).
  - Oda sahibi altta sabit "Sonraki kelime" görür; basınca `next { round }` gider; çift dokunuş bir kez gönderir. Son kelimede düğme "Sonuçları gör". Sahip olmayan "Oda sahibi sonraki kelimeye geçecek." görür.
  - Kimse bilemediyse akışın sonunda "Süre doldu" ve üstte "Kelime: kalem" görünür.
  - `SolvedBanner`: görünüm `playing`'den `roundOver`'a `solved` ile geçince "ayse doğru bildi! +5" `role="status"` ile görünür, ~2 sn sonra kaybolur, `navigator.vibrate(60)` bir kez çağrılır. Ekran zaten `roundOver`'da açılırsa (yeniden bağlanma) bildirim çıkmaz.
  - Bitiş: tek kazanan "ayse kazandı!", eşitlikte "Berabere: ayse ve can"; sıralama; oda sahibine "Lobiye dön" (`EndGame`).
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement.** Bildirim animasyonu bileşenin içinde Web Animations API ile (`element.animate`: ölçek 0.8→1 ve opaklık 0→1, sonra sönme); `prefers-reduced-motion` açıksa yalnız opaklık. Ortak CSS dosyasına dokunulmaz. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): karisik kelimeler round end, solved banner and finish`.

### Task 8: Telefonda uçtan uca deneme ve yayın

- [ ] **Step 1:** Yerel API ve web başlatılır. Playwright (`channel:'chrome'`, 390×844, `hasTouch`, `isMobile`) ile üç kullanıcı: kayıt → oda → Karışık Kelimeler → kurulum → en az 3 tur (biri ipucundan önce bilir, biri ipucundan sonra, biri süre dolar; arada yanlış tahminler) → tur sonu ekranları → bitiş → lobiye dön.
  - Her aşamanın ekran görüntüsü alınır ve **incelenir**: harfler okunaklı mı, 9 harfli kelime tek satıra sığıyor mu, akış doğru sırada mı, yeşil satır ve bildirim görünüyor mu, puanlar spec §5'e uyuyor mu, yatay taşma var mı.
  - Klavye benzetimi: görünür yükseklik 390×500'e indirilerek kart ve giriş alanının görünür kaldığı doğrulanır.
- [ ] **Step 2:** API ve web paketlerinin tamamı yeşil; `npx tsc -b`, `npm run lint`, `npm run build` temiz. `git diff main --stat` ile diğer oyunların dosyalarına dokunulmadığı doğrulanır.
- [ ] **Step 3:** Kullanıcı onayıyla `main`'e birleştirilir ve gönderilir; Vercel paketinde "Karışık Kelimeler" ve API `/health` kontrol edilir.
