# Fun Box — Plan 5: Kim Daha Muhtemel Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Kim Daha Muhtemel oyunu. Lobiden seçilir. Her soruda herkes geri sayım içinde gizlice bir kişiye oy verir. Süre bitince oy alanlar ve kimin kime oy verdiği açılır. En çok seçilen +2 puan, onu tahmin edenler +1 puan alır. Kendine oy verilebilir ama "en çok seçilen" sayımına girmez. Sonraki soruya oda sahibi geçer. Oyunda 1000 özgün Türkçe soru bulunur ve sorular oyunlar arasında da tekrar etmez.

**Architecture:** Kalıp İsim Şehir ile aynıdır.
- Oyuna özel mantığın tamamı `MuhtemelSession`'da, saf C# olarak yazılır ve `FakeTimeProvider` ile birim testlenir.
- Aşamalar: `setup → voting → result → … → finished`.
- Oylama süresi sunucuda tutulur. `Tick()` süreyi kapatır; bağlı herkes oy verince oylama hemen kapanır.
- Sorular bu oyunun kendi tablolarında (`MuhtemelQuestions`, `SeenQuestions`) durur ve kendi kaynağından (`IMuhtemelQuestionSource`) çekilir.
- Web'de her aşamanın bir ekranı olur: `games/kim-daha-muhtemel/`.

**Tech Stack:** Plan 1–4 ile aynı. Yeni bağımlılık yok.

**Spec:** `docs/superpowers/specs/2026-12-09-kim-daha-muhtemel-design.md` (+ ana belge `2026-12-08-fun-box-design.md` §8 Odalar, §12 Görsel tasarım).

## Global Constraints

- Plan 1–4'ün Global Constraints'i aynen geçerli: Türkçe arayüz, mobil öncelik, `RandomNumberGenerator`, `TimeProvider`, commit'lerde Claude imzası yok.
- **Bağımsızlık (spec §10):**
  - Yeni kod yalnızca `api/FunBox.Api/Games/KimDahaMuhtemel/`, `api/FunBox.Api/Data/Muhtemel*.cs` + `SeenQuestion.cs`, `web/src/games/kim-daha-muhtemel/` ve `Muhtemel*` test dosyalarında durur.
  - Tabu, Tombala ve İsim Şehir klasörlerinden hiçbir şey `using`/`import` edilmez ve o klasörlerdeki dosyalar değişmez.
  - Değişebilecek ortak dosyalar şunlardır: `Program.cs` (DI ve seed), `FunBox.Api.csproj` (JSON kopyalama), `AppDbContext.cs`, `Migrations/`, `ApiFactory.cs` (gerekirse), `pages/Room.tsx`, `pages/Room.test.tsx`.
  - Kullanılabilecek ortak web parçaları: `games/useCountdown.ts`, `games/useGameAction.ts`, `games/useWakeLock.ts`, `ui/*`, `lib/*`.
- **Oyun kuralları:**
  - Oyun anahtarı `kim-daha-muhtemel`. Lobide ad "Kim Daha Muhtemel", açıklama "Soruyu oku, en çok kime uyduğunu oyla.".
  - En az **3** oyuncu gerekir, üst sınır yoktur (oda en fazla 20). `begin`, bağlı oyuncu 3'ten azsa "En az 3 oyuncu gerekli." döner.
  - Soru sayısı **10 / 15 / 20** (varsayılan 10). Oylama süresi **10 / 15 / 20 sn** (varsayılan 10). Ayarlar `Room.GameMemory["kim-daha-muhtemel"]`'de bir sonraki oyuna taşınır.
  - Oyuncular `begin` anında bağlı olanlardır. Sonradan gelen ya da o an bağlı olmayan kişi izler. Oy verilebilecek kişiler yalnızca oyunculardır.
- **Gizlilik:**
  - Oylama sürerken hiçbir mesajda başkasının hedefi gitmez. Oyuncu yalnızca `myVote`'unu, herkes yalnızca `voted` (oy vermiş oyuncuların id listesi) bilgisini alır.
  - Hedefler sonuç aşamasında açılır.
- **Oylama:**
  - Süre bitene kadar oy değiştirilebilir. Hedef yalnızca oyunculardan biri olabilir; kişi kendisi de olabilir.
  - Bağlı tüm oyuncular oy verince oylama hemen kapanır.
  - Süre dolduktan sonra gelen oy, `Tick` henüz çalışmamış olsa bile "Süre doldu." ile reddedilir. Ancak aşama değişikliği bir sonraki tick'te yayınlanır (İsim Şehir'deki `_unbroadcast` dersi).
- **Puanlama:**
  - `received[x]` = x'e **başkalarından** gelen oy sayısı; kendine oy sayılmaz.
  - `max = received`'ın en büyük değeri. `max == 0` ise o turda kimse puan almaz.
  - `top` = `received == max` olan herkes. `top` içindeki her kişi **+2**, hedefi `top` içinde olan her oy veren **+1** alır (kendine verip `top`'ta olan da +1 alır).
  - Oy vermeyen tahmin puanı alamaz, ama `top`'taysa +2 alır.
- **Akış:**
  - Sonuç ekranında süre yoktur. `next` yalnızca **o anki** oda sahibinindir. Son sorudan sonra `next` oyunu bitirir.
  - Kazananlar, en yüksek toplamı paylaşan herkestir.
  - "Oyunun en muhtemeli", oyun boyunca toplam `received` sayısı en yüksek olan(lar)dır; bu sayı 0 ise kimse gösterilmez.
- **Sorular:**
  - Her soru "Kim " ile başlar, "?" ile biter ve en fazla **90** karakterdir. Toplam **1000** soru bulunur.
  - Konu anahtarları (sıra sabit): `arkadaslik`, `seyahat`, `okul-is`, `para`, `yemek`, `teknoloji`, `ask`, `ev-aliskanlik`, `gelecek`, `sakarlik`, `macera`, `eglence`. Her konuda en az **60** soru bulunur.
  - Dış görünüş, kilo, din, etnik köken, hastalık, cinsellik, alkol ve uyuşturucu konuları yasaktır. Hakaret içeren soru da yasaktır.

### Mobil gereksinimler

- Dokunma hedefleri en az 48px. Oyuncu düğmeleri iki sütunlu ızgarada ve en az 56px yüksekliktedir. İsim uzunsa `truncate` ile kısaltılır.
- Soru kartı üstte durur: en az 22px, okunaklı ve ortalı yazı. Altında ince bir geri sayım çubuğu bulunur; son 3 saniyede `bg-brick` olur.
- Oy verince `navigator.vibrate?.(30)` çalışır. Oylama ve sonuç ekranında `useWakeLock(true)` açıktır.
- Sabit alt çubuk (sonuçta "Sonraki soru") `env(safe-area-inset-bottom)` dolgusu alır.
- 20 oyuncuda da ekranlar kaydırılabilir kalır ve yatay taşma olmaz.

## Review Focus

1. **Oy sızıntısı ağ trafiğinde:** Oylama sürerken diğer oyuncunun ve izleyicinin aldığı her ham `RoomState` JSON'unda başkasının hedef id'si `myVote`/`votes` alanlarında geçmemeli. → Task 5 `Voting_TargetsNeverSentOverTheWire`.
2. **Kendine oy açığı:** Herkes kendine oy verirse kimse +2 almamalı. 3 kişide A kendine, B ve C A'ya oy verirse A en çok seçilen olmalı (2 oy), kendine oyu sayıma eklenmemeli. → Task 4 `SelfVotes_NeverCountTowardTop`, `SelfVote_IsACorrectGuess_WhenOthersAgree`.
3. **Geç oy ve donma:** Süre dolup tick çalışmadan gelen oy reddedilmeli, aşama değişmeli ve sonraki `Tick()` true dönmeli. → Task 3 `LateVote_ClosesVoting_AndTheNextTickBroadcastsIt`.
4. **Kopan oyuncu:** Oylamada beklenmemeli (bağlı herkes verince kapanmalı), kopan oyuncunun önceki oyu sayılmalı, dönünce `myVote` korunmalı. → Task 3 `AllConnectedVoted_ClosesEarly_DisconnectedNotAwaited`, `Vote_SurvivesReconnect`.
5. **Soru tekrarı:** Aynı oyunda soru tekrar etmemeli; aynı grup bir sonraki oyunda önce görmediği soruları almalı. → Task 2 `Draw_PrefersQuestionsNoPlayerHasSeen`, Task 3 `Questions_NeverRepeatInAGame`.

---

## Dosya Yapısı

```
api/FunBox.Api/Data/
  kim-daha-muhtemel.tr.json  1000 soru: [{ "category", "text" }]
  MuhtemelQuestion.cs        varlık (Id, Category, Text)
  SeenQuestion.cs            varlık (UserId, QuestionId, SeenAt)
  AppDbContext.cs            + iki DbSet ve yapılandırma (değişir)
  Migrations/<ts>_MuhtemelQuestions.cs
api/FunBox.Api/Games/KimDahaMuhtemel/
  MuhtemelQuestionSeeder.cs  JSON → tablo (ekle/güncelle, silme yok)
  MuhtemelQuestionSource.cs  IMuhtemelQuestionSource + EF uygulaması
  MuhtemelViews.cs           ayar ve görünüm kayıtları
  MuhtemelSession.cs         kurulum + aşama makinesi + puanlama + Tick
  MuhtemelModule.cs          IGameModule, GameMemory
api/FunBox.Api.Tests/
  MuhtemelQuestionPoolTests.cs, MuhtemelQuestionSourceTests.cs, FakeMuhtemelQuestions.cs,
  MuhtemelTable.cs, MuhtemelSessionTests.cs, MuhtemelScoringTests.cs, MuhtemelHubTests.cs
web/src/games/kim-daha-muhtemel/
  types.ts, fixtures.ts, Muhtemel.tsx (aşama seçici),
  MuhtemelSetup.tsx, MuhtemelVoting.tsx, MuhtemelResult.tsx (+ testleri)
web/src/pages/Room.tsx       GAMES + GAME_SCREENS kaydı (değişir)
```

---

### Task 1: 1000 soru ve kalite testleri

**Files:** Create `api/FunBox.Api/Data/kim-daha-muhtemel.tr.json`, `api/FunBox.Api.Tests/MuhtemelQuestionPoolTests.cs`. Modify `FunBox.Api.csproj` (JSON'u `CopyToOutputDirectory="PreserveNewest"` ile kopyala, `taboo-cards.tr.json` satırının yanına).

**Interfaces — Produces:** JSON biçimi `[{ "category": "arkadaslik", "text": "Kim ...?" }]`. `record MuhtemelQuestionSeed(string Category, string Text)` (Task 2'de `Games/KimDahaMuhtemel/MuhtemelQuestionSeeder.cs` içine konur; bu task'taki test kendi küçük kaydını kullanabilir ya da tipi şimdiden o dosyaya koyar. Tercih: tipi şimdiden koy).

- [ ] **Step 1: Kalite testleri** (`MuhtemelQuestionPoolTests`, `TabuCardPoolTests` kalıbında ama ondan bağımsız):
  - `Pool_HasAtLeast1000Questions` → `Count >= 1000`.
  - `EveryQuestion_StartsWithKim_EndsWithQuestionMark_AtMost90Chars`.
  - `Categories_AreKnown_AndEachHasAtLeast60`, Global Constraints'teki 12 anahtarı kullanır.
  - `Texts_AreUnique_IgnoringTurkishCaseAndPunctuation`. Anahtar: `tr-TR` küçük harf, harf ve rakam dışı karakterler atılır, boşluk teke indirilir.
  - `NoNearDuplicates`. "kim"i ve 3 harften kısa sözcükleri atar, kalan sözcük kümesi üzerinden Jaccard ≥ 0,8 olan çift olmamalı. Hata mesajı çifti yazdırır.
  - `NoBannedTopics`: `tr-TR` küçük harfle sözcük başında eşleşen hiçbir kök geçmemeli. Kökler: `kilo`, `şişman`, `çirkin`, `namaz`, `oruç`, `ibadet`, `kürt`, `ermeni`, `kanser`, `depresyon`, `seks`, `alkol`, `rakı`, `bira`, `sarhoş`, `içki`, `uyuşturucu`, `esrar`. Başka sözcükleri de yakalayan kökler ("din" → "dinlemek", "boy" → "boya") bilerek listede yok; o konular Step 5'teki elle okumada elenir. Yanlış pozitif çıkarsa soru yeniden yazılır, liste gevşetilmez.
  - `NoTemplateOveruse`. İlk iki sözcük ("Kim ilk") aynı olan soru sayısı en fazla 40 olmalı. Böylece "Kim ilk ..." kalıbı yığılmaz.
- [ ] **Step 2: Run** `dotnet test --filter "MuhtemelQuestionPool"` → FAIL (dosya yok).
- [ ] **Step 3: Soruları yaz.** Her konu için ayrı bir partide yaklaşık 84 soru yazılır ve her parti ayrı commit edilir (`content(api): kim daha muhtemel questions, <konu>`). Yazım kuralları (spec §6):
  - Gündelik, tanıdık bir durum anlatılır; okuyanın aklına hemen bir arkadaşı gelmelidir. Somut ayrıntı genelden iyidir: "Kim markete ekmek almaya gidip üç poşetle döner?", "Kim kötü bir şey yapar?"dan iyidir.
  - Soruların çoğu bir alışkanlığı, huyu ya da komik bir olasılığı yoklar. Her konuda olumlu sorular da bulunur ("Kim gece 3'te arasan açar?").
  - Soru tek bir kişiyi seçtirmelidir. "Kim ... ya da ...?" gibi iki ayrı şey soran ve evet/hayır cevaplı soru olmaz.
  - Kalıp çeşitlenir: "Kim ilk …", "Kim … unutur?", "Kim yıllar sonra …" gibi açılışlar dağıtılır.
  - Saçma, zorlama, sayıyı doldurmak için yazılmış ya da bir başkasının hafif değiştirilmiş hâli olan soru yazılmaz.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Elle okuma (kalite kapısı, spec §6).** Bin sorunun tamamı konu konu baştan sona okunur. Anlamca aynı, zorlama, kırıcı ya da sıkıcı olanlar silinip yerine yenisi yazılır. Ledger'a `Task 1: review: <silinen sayı> silindi, <yazılan sayı> yeniden yazıldı` satırı düşülür. Testler yeniden çalıştırılır → PASS.
- [ ] **Step 6: Commit** `content(api): kim daha muhtemel question review`.

### Task 2: Soru tabloları, seed ve kaynak

**Files:** Create `Data/MuhtemelQuestion.cs`, `Data/SeenQuestion.cs`, `Games/KimDahaMuhtemel/MuhtemelQuestionSeeder.cs`, `Games/KimDahaMuhtemel/MuhtemelQuestionSource.cs`, migration `MuhtemelQuestions`, tests `MuhtemelQuestionSourceTests.cs`, `FakeMuhtemelQuestions.cs`. Modify `AppDbContext.cs`, `Program.cs` (seed + `AddSingleton<IMuhtemelQuestionSource, EfMuhtemelQuestionSource>()`).

**Interfaces — Produces:**
- `class MuhtemelQuestion { int Id; string Category (max 20); string Text (max 120, unique) }`.
- `class SeenQuestion { Guid UserId; int QuestionId; DateTimeOffset SeenAt }`: anahtar `(UserId, QuestionId)`, `QuestionId` indeksli; User ve MuhtemelQuestion'a cascade FK.
- `static Task MuhtemelQuestionSeeder.SeedAsync(AppDbContext db, string jsonPath)`: metne göre eşleştirir, yenileri ekler, konusu değişeni günceller, hiçbir şeyi silmez.
- `record MuhtemelQuestionDto(int Id, string Text)`.
- `interface IMuhtemelQuestionSource { Task<MuhtemelQuestionDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame); }`: oyunculardan hiçbirinin görmediği bir soru seçer; yoksa en az ve en eski görülen soruyu seçer; `usedInGame`'dekiler hiç seçilmez. Seçilen soruyu tüm oyuncular için "şimdi görüldü" diye yazar. Soru kalmadıysa null döner.
- `FakeMuhtemelQuestions(int count = 100)`: 1..count sırayla, `Text = $"Kim soru {id}?"`, `Fail` bayrağı. `FakeTabuCards` ile aynı fikir, ama ondan bağımsız yazılır.

- [ ] **Step 1: Failing tests** (`MuhtemelQuestionSourceTests`, `[Collection("api")]`, gerçek Postgres):
  - `Seed_IsIdempotent_AndUpdatesCategory`: iki kez seed edildiğinde sayı aynı kalır.
  - `Draw_PrefersQuestionsNoPlayerHasSeen`: A tümünü görmüş ama biri hariç → o gelir.
  - `Draw_FallsBackToLeastAndOldestSeen`.
  - `Draw_NeverReturnsUsedInGame_NullWhenAllUsed`.
  - `Draw_RecordsSeenForEveryPlayer`.
- [ ] **Step 2: Run** `dotnet test --filter "MuhtemelQuestionSource"` → FAIL.
- [ ] **Step 3: Implement.** Tabu kaynağıyla aynı yöntem kullanılır (`unnest` + `ON CONFLICT`), ama kod bu oyunun dosyasında ayrıca yazılır. Migration `dotnet ef migrations add MuhtemelQuestions` ile oluşturulur. Oluşan migration yalnızca iki yeni tablo içermelidir; Tabu tablolarına dokunan satır varsa durup nedenini bul.
- [ ] **Step 4: Run** → PASS, tüm API paketi yeşil.
- [ ] **Step 5: Commit** `feat(api): kim daha muhtemel questions table and source`.

### Task 3: Kurulum ve oylama (sunucu)

**Files:** Create `MuhtemelViews.cs`, `MuhtemelSession.cs`, `MuhtemelModule.cs`, `MuhtemelTable.cs`, `MuhtemelSessionTests.cs`. Modify `Program.cs` (`AddSingleton<IGameModule, MuhtemelModule>()`).

**Interfaces — Produces:**
- `record MuhtemelPlayer(UserDto User, bool Connected)`.
- `record MuhtemelSettings(int Questions, int Seconds)`; varsayılan `(10, 10)`.
- `MuhtemelSession(Func<Guid> hostId, Func<IReadOnlyList<MuhtemelPlayer>> players, IMuhtemelQuestionSource questions, TimeProvider time, MuhtemelSettings? remembered, Action<MuhtemelSettings> remember)`; `const int MinPlayers = 3`; `int[] QuestionOptions = [10,15,20]`, `SecondOptions = [10,15,20]`.
- Eylemler:
  - `settings { questions, seconds }` (yalnızca sahip, yalnızca kurulumda).
  - `begin` (yalnızca sahip).
  - `vote { round, target }`.
  - `next` (yalnızca o anki sahip, yalnızca sonuçta).
  - Eski `round` ile gelen eylem sessizce yok sayılır (null döner, durum değişmez).
- `record MuhtemelView(string Stage, bool IsHost, bool IsPlayer, MuhtemelSettings Settings, List<MuhtemelPlayerView> Players, int Round, string? Question, int RemainingMs, Guid? MyVote, List<Guid> Voted, MuhtemelRoundResult? Result, List<Guid> Winners, List<MostLikely> MostLikely)`.
  - `record MuhtemelPlayerView(UserDto User, int Total, int RoundPoints, bool Connected)`.
  - `record MuhtemelRoundResult(List<Tally> Tally, List<Guid> Top, List<VoteRow> Votes)`.
  - `record Tally(Guid User, int Votes)`: yalnızca başkalarından gelen oylar; `Votes > 0` olanlar, çoktan aza sıralı.
  - `record VoteRow(Guid Voter, Guid? Target, int Points)`: her oyuncu için bir satır; `Target == Voter` kendine oy, `null` oy vermedi demektir.
  - `record MostLikely(Guid User, int Votes)`.
  - `Result` yalnızca `result`/`finished` aşamalarında doludur. `Winners` ve `MostLikely` yalnızca `finished`'de doludur.
- Mesajlar:
  - "En az 3 oyuncu gerekli."
  - "Soru sayısı 10, 15 ya da 20 olmalı."
  - "Süre 10, 15 ya da 20 sn olmalı."
  - "Bunu yalnızca oda sahibi yapabilir."
  - "Oyun başladı."
  - "Bu turda oynamıyorsun."
  - "Süre doldu."
  - "Oyuncu bulunamadı."
  - "Şu an sonraki soru yok."
  - "Soru alınamadı, tekrar dene." (kaynak hata fırlatırsa durum değişmez)

- [ ] **Step 1: Failing tests** (`MuhtemelTable`: `Host`, `Add`, `SetConnected`, `Act`, `View`, `Begin`, `Time`, `Questions` = `FakeMuhtemelQuestions`):
  - `Settings_HostOnly_AndValidated`.
  - `Settings_RememberedForNextGame`.
  - `Begin_NeedsThreeConnectedPlayers`.
  - `Begin_DrawsAQuestion_StartsVoting`: `Stage=="voting"`, `Round==1`, `Question=="Kim soru 1?"`, `RemainingMs==10_000`.
  - `Vote_OnlyMineIsVisible`: A, B'ye oy verir → `View(A).MyVote==B`, `View(B).MyVote==null`, herkeste `Voted==[A]`, `Result==null`.
  - `Vote_CanChangeUntilTimeUp`.
  - `Vote_ForSelf_Allowed`.
  - `Vote_Validation`: oyuncu olmayan hedef "Oyuncu bulunamadı.", izleyici "Bu turda oynamıyorsun.", eski round null.
  - `TimeUp_TickClosesVoting`: 10 sn sonra `Tick()` true döner, `Stage=="result"`, `Result` doludur.
  - `LateVote_ClosesVoting_AndTheNextTickBroadcastsIt`: süre dolar, `Tick` çağrılmadan gelen `vote` → "Süre doldu.", `Stage=="result"`, ardından `Tick()==true`, sonraki `Tick()==false`.
  - `AllConnectedVoted_ClosesEarly_DisconnectedNotAwaited`: C kopuk, A ve B oy verir → hemen `result`.
  - `Vote_SurvivesReconnect`.
  - `Next_FollowsCurrentHost`: eski sahip reddedilir; yeni sahip `next` → `voting`, `Round==2`, oylar temizlenir.
  - `Questions_NeverRepeatInAGame`: 10 tur boyunca soru metinleri farklıdır.
  - `DrawFails_StateUnchanged`: `Fail=true` → "Soru alınamadı, tekrar dene.", aşama aynı kalır.
  - `LastQuestion_NextFinishesTheGame`: `IsFinished` olur.
  - `LateJoiner_Spectates`: `IsPlayer==false`, hedef olarak da reddedilir.
- [ ] **Step 2: Run** `dotnet test --filter "MuhtemelSession"` → FAIL.
- [ ] **Step 3: Implement.** Her `HandleAsync` ve `Tick` başında süre dolmuşsa önce oylama kapatılır. Bir eylem reddedilse de aşamayı değiştirdiyse `_unbroadcast = true` olur ve `Tick()` bunu bir kez true döndürüp sıfırlar. `begin` ve `next` soruyu kaynaktan `await` ile çeker. Puanlama Task 4'te yazılır; bu task'ta `Result` yalnızca `Votes` satırlarıyla dolar, puanlar 0 olur.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat(api): kim daha muhtemel setup and voting`.

### Task 4: Puanlama ve bitiş (sunucu)

**Files:** Modify `MuhtemelSession.cs`. Create `MuhtemelScoringTests.cs`.

**Interfaces — Consumes:** Task 3'ün görünüm kayıtları. **Produces:** `Tally`, `Top`, `VoteRow.Points`, `RoundPoints`, `Total`, `Winners`, `MostLikely` dolu.

- [ ] **Step 1: Failing tests** (spec §5 örneği dahil):
  - `SpecExample`: Ali→Can, Berk→Can, Can→Can, Deniz→Ali, Ece→Berk. Beklenen: `Tally==[(Can,2),(Ali,1),(Berk,1)]`, `Top==[Can]`, puanlar Can 3 (+2 ve +1), Ali 1, Berk 1, Deniz 0, Ece 0.
  - `SelfVotes_NeverCountTowardTop`: 3 kişi, herkes kendine → `Tally` boş, `Top` boş, tüm puanlar 0.
  - `SelfVote_IsACorrectGuess_WhenOthersAgree`: A→A, B→A, C→B → `Top==[A]`, A +3, B +1, C 0.
  - `Tie_AllTopGetTwo_AndTheirVotersGetOne`: 4 kişi, A→B, B→A, C→D, D→C → dört kişi de `Top`'ta, herkes +3.
  - `NoVote_GetsNoGuessPoint_ButCanBeTop`: A oy vermez, B→A, C→A → A +2, B ve C +1, A'nın satırında `Target==null`.
  - `Totals_AccumulateAcrossRounds`.
  - `Finished_WinnersShareTheMax_AndMostLikelyCountsReceivedVotes`.
  - `MostLikely_EmptyWhenNobodyGotAVoteFromOthers`.
- [ ] **Step 2: Run** `dotnet test --filter "MuhtemelScoring"` → FAIL.
- [ ] **Step 3: Implement** Global Constraints'teki puanlama tanımıyla.
- [ ] **Step 4: Run** → PASS, tüm API paketi yeşil.
- [ ] **Step 5: Commit** `feat(api): kim daha muhtemel scoring and results`.

### Task 5: Hub üzerinden uçtan uca

**Files:** Create `MuhtemelHubTests.cs` (`IsimSehirHubTests` kalıbında ama ondan bağımsız: üç kullanıcı, oda, `SelectGame("kim-daha-muhtemel")`, `StartGame`, `GameAction`). Hub testlerinde gerçek EF kaynağı ve seed edilmiş sorular kullanılır.

- [ ] **Step 1: Tests:**
  - `Voting_TargetsNeverSentOverTheWire`: A, C'ye oy verir. Oylama sürerken B'nin aldığı tüm ham `RoomState` JSON'larında C'nin id'si `myVote` alanında ya da `votes`/`result` altında geçmez. Oylama kapandıktan sonra B'nin görünümünde A→C satırı vardır.
  - `FullGame_OverTheHub`: kurulumda soru sayısı 10 seçilir → `begin` → üçü oy verir → hemen `result` → `next` … → 10. sorudan sonra `finished`.
- [ ] **Step 2: Run** → bu noktada PASS beklenir. Geçmezse hata sunucudadır; systematic-debugging uygulanır.
- [ ] **Step 3: Commit** `test(api): kim daha muhtemel over the hub`.

### Task 6: Web — kayıt, türler, kurulum

**Files:** Create `kim-daha-muhtemel/types.ts` (sunucu kayıtlarının camelCase karşılığı + `QUESTION_OPTIONS=[10,15,20]`, `SECOND_OPTIONS=[10,15,20]`, `MIN_PLAYERS=3`), `fixtures.ts`, `Muhtemel.tsx`, `MuhtemelSetup.tsx` (+ test). Modify `pages/Room.tsx` (`GAMES` ve `GAME_SCREENS` kaydı), `pages/Room.test.tsx`.

- [ ] **Step 1: Failing tests:**
  - `MuhtemelSetup.test.tsx`:
    - Sahip, soru sayısı (10/15/20) ve süre (10/15/20 sn) seçimlerini segmentli düğmelerle yapar; dokununca `settings { questions, seconds }` tam nesneyle gider.
    - "Oyunu başlat" → `begin`. Bağlı oyuncu 3'ten azsa düğme disabled olur ve "En az 3 oyuncu gerekli" yazar.
    - Sahip olmayan seçenekleri salt okunur görür ve "Oda sahibi ayarlıyor, başlatınca oyun başlar." yazısı çıkar.
    - Kısa kural özeti görünür: "En çok seçilen +2, onu tahmin eden +1. Kendine oy sayılmaz."
  - `Room.test.tsx`: lobide "Kim Daha Muhtemel" seçilebilir (`SelectGame`, `'kim-daha-muhtemel'`).
- [ ] **Step 2: Run** (PowerShell'den) `npx vitest run src/games/kim-daha-muhtemel src/pages/Room.test.tsx` → FAIL.
- [ ] **Step 3: Implement.** Seçim düğmeleri bu oyunun kendi bileşenidir; İsim Şehir'in `Choice`'u kullanılmaz. Görsel dil diğer kurulum ekranlarıyla aynıdır.
- [ ] **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): kim daha muhtemel setup`.

### Task 7: Web — oylama ekranı

**Files:** Create `MuhtemelVoting.tsx` (+ test). Modify `Muhtemel.tsx`.

- [ ] **Step 1: Failing tests:**
  - `shows the question, a countdown bar and one button per player`: kendi düğmesinde "Sen" yazar; düğmeler `aria-pressed` taşır.
  - `tapping a player sends vote at once and marks it chosen`: `vote { round, target }` gider; seçilen `aria-pressed="true"` olur, sunucunun `myVote`'u gelince ona göre güncellenir; aynı kişiye ikinci dokunuş çağrı yapmaz.
  - `vibrates on vote`: `navigator.vibrate` bir kez çağrılır.
  - `shows how many voted, never whom`: "2/4 oy verdi"; oy verenlerin isim çiplerinde tik görünür.
  - `bar turns red in the last 3 seconds`.
  - `spectator sees the question without buttons`: "Bu soruyu izliyorsun." yazısı.
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** "Mobil gereksinimler"e göre. Sayaç için `useCountdown(remainingMs, room)` ve `useWakeLock(true)` kullanılır.
- [ ] **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): kim daha muhtemel voting screen`.

### Task 8: Web — sonuç ve bitiş

**Files:** Create `MuhtemelResult.tsx` (+ test). Modify `Muhtemel.tsx`.

- [ ] **Step 1: Failing tests:**
  - **Sonuç ekranı:**
    - Başlıkta en çok seçilen büyük yazılır: tek kişiyse "En muhtemel: Can", eşitlikte "En muhtemel: Ali ve Berk", kimse seçilmediyse "Kimse seçilmedi".
    - `Tally` çubukları ad ve oy sayısıyla gösterilir (`aria-label "{ad}: {n} oy"`).
    - "Kim kime" listesi (`aria-label "Kim kime"`) satırları: "Ali → Can +1", kendine oyda "Can → kendine +1", oy yoksa "Deniz · oy vermedi". `Top`'taki kişinin satırında +2 ayrıca görünür.
    - Toplam sıralama özeti görünür.
    - Sahipte sabit "Sonraki soru" düğmesi `next` gönderir; son soruda adı "Sonuçları gör" olur. Diğerlerinde "Oda sahibi sonraki soruya geçecek." yazar.
    - Süre ya da otomatik geçiş yoktur.
  - **Bitiş ekranı:**
    - "X kazandı!" ya da "Berabere: A ve B".
    - "Oyunun en muhtemeli: Can (7 oy)", boşsa gösterilmez.
    - Sıralama listesi.
    - Sahipte "Lobiye dön" (`EndGame`).
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement.** Sonuç ekranında `useWakeLock(true)` kullanılır.
- [ ] **Step 4:** PASS; ardından tüm web paketi, `npm run build` ve `npm run lint` çalıştırılır.
- [ ] **Step 5: Commit** `feat(web): kim daha muhtemel results`.

### Task 9: Telefonda uçtan uca deneme ve yayın

- [ ] **Step 1:** Yerel API ve web başlatılır (docs/deploy.md). Playwright (`channel:'chrome'`, 390×844, `hasTouch`, `isMobile`) ile üç kullanıcı şu akışı oynar: kayıt → oda → Kim Daha Muhtemel → kurulum → 3 soru boyunca oylama (biri kendine oy verir, biri bir turda oy vermez) → sonuç ekranları → bitiş → lobiye dön. Her aşamanın ekran görüntüsü alınır ve **incelenir**: soru okunaklı mı, düğmeler başparmak boyunda mı, yatay taşma var mı, kendine oy listede "kendine" olarak görünüyor mu, puanlar spec §5'e uyuyor mu.
- [ ] **Step 2:** API ve web paketlerinin tamamı yeşil olmalı. `git diff main --stat` ile Tabu, Tombala ve İsim Şehir dosyalarına dokunulmadığı doğrulanır. Ardından kullanıcı onayıyla main'e birleştirilir ve gönderilir; Render ve Vercel'de yayın sonrası sağlık kontrolü yapılır.
