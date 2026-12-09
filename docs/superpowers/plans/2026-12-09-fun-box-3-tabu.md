# Fun Box — Plan 3: Tabu Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Oda sahibinin lobide Tabu'yu seçip başlattığı; oyunun takım kurulumu ve ayarlarla açıldığı, takımların sırayla anlattığı, kartın yalnızca anlatıcıya ve rakiplere gittiği, süreyi ve puanı sunucunun tuttuğu, kelimelerin aynı gruba (sunucu yeniden başlasa bile) tekrar gelmediği eksiksiz bir Tabu oyunu ve ~2000 kartlık Türkçe havuz.

**Architecture:** Lobi oyunlardan bağımsız kalır. Tabu'ya özel her şey `TabuSession`'da yaşar: `setup` (takımlar, renkler, ayarlar) → `ready` (önceki anlatımın özeti + sıradaki anlatıcının "Hazırım"ı) → `turn` (kart, süre, Doğru/Pas/Tabu) → … → bitiş. İki genel altyapı eklenir, ikisi de oyundan bağımsız: (1) **oyun saati** — `IGameSession.Tick()` ve saniyede bir çalışan `GameTickService`, değişen odaları yayınlar (süre dolunca herkese ulaşsın diye); (2) **oyun hafızası** — `Room.GameMemory`, oyunun lobiye dönüşte saklamak istediği şey (Tabu takımları). Kartlar DB'de (`TabuCards`, `SeenCards`); oturum kartı `ITabuCardSource` üzerinden çeker, kaynak kartı seçer ve o anki oyuncular için görüldü yazar. Kurallar saf C#, sahte kart kaynağıyla birim testli.

**Tech Stack:** Plan 1–2 ile aynı (.NET 10, EF Core + Npgsql, SignalR, xUnit + FakeTimeProvider + Testcontainers; React 19 + Vite + Tailwind v4, Vitest + Testing Library). Yeni bağımlılık yok.

**Spec:** `docs/superpowers/specs/2026-12-08-fun-box-design.md` — §10 Tabu, §8 Odalar (lobinin bağımsızlığı, oyun sırasında katılma, "Tabu takımları lobiye dönüşte korunur", bağlantı kopması, sahiplik devri), §2 anti-hedefler, §12 Görsel tasarım.

## Global Constraints

- Plan 1–2'nin Global Constraints'i aynen geçerli (Türkçe arayüz, mobil öncelik, `RandomNumberGenerator`, `TimeProvider`, Oyun Masası teması, lobi oyunlardan bağımsız, commit'lerde Claude imzası yok).
- Kurulum: **en az 4 kişi, en az 2 takım, her takımda en az 2 kişi; en fazla 4 takım.** Takım adı ve rengini oda sahibi belirler; renkler tema paletinden: `brick, felt, mustard, plum, sea, olive`; iki takım aynı rengi alamaz.
- Oyuncu kendi istediği takıma geçer; oda sahibi "Rastgele dağıt" ile herkesi dengeli dağıtır ve tek tek oyuncu taşıyabilir.
- Ayarlar (oda sahibi): tur süresi **varsayılan 60 sn**; pas hakkı **varsayılan 3**; bitiş **hedef puan (varsayılan 30)** ya da **tur sayısı (varsayılan 5)**.
- Kartı **anlatıcı ve rakip takımların tümü** görür. **Anlatıcının takım arkadaşlarına gerçek kelime hiçbir mesajda gitmez**; onlar her zaman sabit kalıbı görür: başlık `✱✱✱✱✱` + 5 satır `✱✱✱✱✱`.
- Doğru +1, Pas 0 (anlatım başına sınırlı), Tabu −1; üçü de yeni karta geçer. **Aynı karta birden çok Tabu basışı tek ceza.** Tabu butonu yalnızca rakip takımlarda; basılınca anlatıcının telefonu titrer.
- Süreyi sunucu tutar. Anlatım sonu özeti: bilinen, pas, tabu kartları ve anlatımın puanı; ardından sıradaki anlatıcı "Hazırım" der.
- Anlatıcı koparsa süre en fazla **30 sn** durur; dönmezse anlatım biter, sıra sonrakine geçer.
- Bitiş: hedef puana ulaşılan **turun sonunda** en yüksek puan kazanır; eşitlikte berabere. Tur modunda son turdan sonra en yüksek puan.
- **Kart tekrarı yok:** kart ekrana geldiği anda o oyunun tüm oyuncuları için `SeenCards(UserId, CardId, SeenAt)` yazılır; yeni kart, oyunculardan hiçbirinin görmediği kartlardan kriptografik rastgele seçilir; kalmazsa en az görülen / en eski görülen öncelikli; aynı oyunda verilmiş kart o oyun bitene kadar tekrar verilmez.
- Anlatımlar başladıktan sonra katılan kişi kartı (gerçek ya da maskeli) hiç görmez, `SeenCards`'a yazılmaz, takımlara girmez; takım listeleri oyun boyunca değişmez. Kurulum sürerken gelen kişi takıma girip oynayabilir.
- Kart havuzu: `api/FunBox.Api/Data/taboo-cards.tr.json`; her kart 1 ana kelime + 5 yasaklı; özel isim (kişi/marka) ana kelime olmaz; ana kelimenin kökü yasaklılarda geçmez; yinelenen ana kelime yok; yazım TDK'ya uygun. Başlangıçta DB'ye eksikler eklenir (idempotent). Yayına ~2000 kartla çıkılır.

## Review Focus

1. **Kelime sızıntısı ağ trafiğinde:** anlatıcının takım arkadaşının ve oyun sırasında gelen izleyicinin aldığı **her** `RoomState` mesajının ham JSON'unda (anlatım sırasında ve özette) o anlatımın hiçbir kart kelimesi geçmemeli. → Task 5 `Teammate_NeverReceivesTheWord_OverTheWire`, `LateJoiner_SeesNoCard_AndIsNotRecordedAsSeen`.
2. **Tabu'ya iki rakip aynı anda / bir kişi iki kez basar:** tek ceza; ikinci basış sıradaki karta ceza yazmamalı. Anlatıcının "Doğru"ya çift dokunuşu da iki kart geçmemeli. → Task 4 `Taboo_TwoPresses_SameCard_OnePenalty`, `StaleCardSeq_IsIgnored`.
3. **Anlatıcı kopar ya da çıkar:** süre durur; 30 sn içinde dönerse kalan süreyle devam; dönmezse anlatım biter ve sıra o takımın bir sonraki bağlı oyuncusuna/sonraki takıma geçer. Sıradaki anlatıcı yoksa oyun takılmamalı. → Task 4 `NarratorDisconnects_PausesUpTo30s_ThenTurnEnds`, `NarratorReturns_ResumesWithRemainingTime`, `NextNarrator_SkipsDisconnectedPlayers_TeamKeepsTheTurn_WrapsAround`.
4. **Sunucu yeniden başladıktan sonra aynı grup:** daha önce görülen kartlar gelmemeli; havuz biterse en eski görülen gelmeli; aynı oyunda bir kart iki kez gelmemeli. → Task 2 `Draw_PrefersCardsNoPlayerHasSeen`, `Draw_WhenAllSeen_ReturnsOldestSeen`, `Draw_NeverRepeatsInsideAGame`.
5. **Oyun ortasında oda sahibi değişir:** kurulumdaki oda sahibi işlemleri ve oyunu bitirme yeni sahibe geçmeli, eski sahip yapamamalı. → Task 3 `HostActions_FollowCurrentHost`.

---

## Dosya Yapısı

```
api/FunBox.Api/
  Games/IGameModule.cs                 IGameSession.Tick() (varsayılan false)
  Games/GameTickService.cs             1 sn'lik saat → RoomManager.TickGames → yayın
  Rooms/Room.cs, Rooms/RoomManager.cs  Room.GameMemory, TickGames()
  Data/TabuCard.cs, Data/SeenCard.cs   varlıklar (+ migration TabuCards)
  Data/taboo-cards.tr.json             kart havuzu
  Games/Tabu/TabuCardSeeder.cs         JSON → DB (idempotent)
  Games/Tabu/TabuCardSource.cs         ITabuCardSource + EF uygulaması (seçim + SeenCards)
  Games/Tabu/TabuSession.cs            setup (takımlar, ayarlar)
  Games/Tabu/TabuSession.Turns.cs      ready / turn / bitiş, süre, rol görünümleri
  Games/Tabu/TabuViews.cs              kişiye özel görünüm kayıtları
  Games/Tabu/TabuModule.cs             IGameModule kaydı, GameMemory
api/FunBox.Api.Tests/
  GameTickTests.cs, TabuCardPoolTests.cs, TabuCardSourceTests.cs,
  FakeTabuCards.cs, TabuSetupTests.cs, TabuTurnTests.cs, TabuHubTests.cs
web/src/
  games/useCountdown.ts                TombalaPlay'den taşınır, Tabu da kullanır
  games/tabu/types.ts, fixtures.ts
  games/tabu/TabuSetup.tsx             takımlar, renkler, ayarlar
  games/tabu/TabuCard.tsx              kart (gerçek / maskeli)
  games/tabu/TabuTurn.tsx              anlatıcı / rakip / takım arkadaşı / izleyici
  games/tabu/TabuReady.tsx             anlatım özeti + Hazırım
  games/tabu/TabuResults.tsx           bitiş
  games/tabu/Tabu.tsx                  aşamaya göre ekran
  pages/Room.tsx                       tabu ekranı kaydı, "Yakında" kalkar
```

---

### Task 1: Oyun saati ve oyun hafızası (oyundan bağımsız altyapı)

**Files:** Modify `Games/IGameModule.cs`, `Rooms/Room.cs`, `Rooms/RoomManager.cs`, `Program.cs`, `Realtime/RoomBroadcaster.cs` (gerekirse); Create `Games/GameTickService.cs`; Modify `FunBox.Api.Tests/FakeGameModule.cs`; Test `GameTickTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  // IGameSession'a eklenir; Tombala dokunulmaz.
  /// <summary>Called about once a second under the room's gate. Return true if the state changed and must be broadcast.</summary>
  bool Tick() => false;

  public Dictionary<string, object> GameMemory { get; }   // Room: oyun anahtarı → oyunun sakladığı nesne; EndGame'de silinmez
  public List<Room> RoomManager.TickGames();               // Session.Tick() true dönen odalar (kilit altında çağrılır)
  public class GameTickService(RoomManager rooms, RoomBroadcaster broadcaster, TimeProvider time, ILogger<GameTickService> log) : BackgroundService
  // Interval = 1 sn; PeriodicTimer(Interval, time); her tikte TickGames() → her oda için BroadcastAsync; hata loglanır, döngü sürer.
  ```
- FakeGameModule oturumu: `"tickme"` işlemi sonraki `Tick()`'in bir kez `true` dönmesini sağlar; `"remember" {value}` → `room.GameMemory["fake"] = value` (modül room'u yakalar).

- [ ] **Step 1: Failing tests:** `RoomManagerTests.TickGames_ReturnsOnlyRoomsWhoseSessionChanged`; `HubTests.TickingSession_IsBroadcastWithoutAnyAction` (`"tickme"` → `api.Time.Advance(1 sn)` → istemci yeni `Version`'lu `RoomState` alır); `RoomManagerTests.GameMemory_SurvivesEndGameAndRestart`.
- [ ] **Step 2:** `dotnet test api` → yeni testler FAIL.
- [ ] **Step 3:** Uygula; `AddHostedService<GameTickService>()`.
- [ ] **Step 4:** `dotnet test api` → hepsi PASS.
- [ ] **Step 5: Commit** `feat(api): game clock and per-room game memory`

### Task 2: Kart havuzu altyapısı — varlıklar, tohum, kart seçimi

**Files:** Create `Data/TabuCard.cs`, `Data/SeenCard.cs`, `Games/Tabu/TabuCardSeeder.cs`, `Games/Tabu/TabuCardSource.cs`, migration `TabuCards`; Modify `Data/AppDbContext.cs`, `Program.cs`, `FunBox.Api.csproj` (JSON çıktıya kopyalanır); Test `TabuCardPoolTests.cs`, `TabuCardSourceTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public class TabuCard { int Id; string Word; string Category; string[] Forbidden; }   // Word benzersiz (unique index), Forbidden: Postgres text[]
  public class SeenCard { Guid UserId; int CardId; DateTimeOffset SeenAt; }          // PK (UserId, CardId); FK Users/TabuCards cascade; index CardId
  public sealed record TabuCardDto(int Id, string Word, string[] Forbidden);
  public interface ITabuCardSource
  {
      /// <summary>Picks a card none of <paramref name="players"/> has seen (else least-seen, oldest-seen first), never one in <paramref name="usedInGame"/>,
      /// and records it as seen now for every player. Null when every card is used in this game.</summary>
      Task<TabuCardDto?> DrawAsync(IReadOnlyCollection<Guid> players, IReadOnlySet<int> usedInGame);
  }
  public sealed class EfTabuCardSource(IServiceScopeFactory scopes, TimeProvider time) : ITabuCardSource   // singleton; her çağrı kendi scope'u
  public static class TabuCardSeeder { Task SeedAsync(AppDbContext db, string jsonPath); }                // Word'e göre upsert: yeni ekler, var olanın Category/Forbidden'ını günceller, silmez
  ```
  JSON şekli: `[{ "category": "...", "word": "...", "forbidden": ["...", ×5] }]`. Kategoriler: `ev, yemek, meslek, yer, doga, spor, ulasim, kavram, okul-is, eglence, deyim`.
- Seçim: kart kimlikleri bellekte önbelleklenir (ilk çağrıda yüklenir). Oyuncuların `SeenCards` satırları `CardId`'ye göre gruplanır (adet, en son `SeenAt`). Aday = tümü − `usedInGame`. Görülmemiş aday varsa aralarından `RandomNumberGenerator`; yoksa (adet ↑, en son görülme ↑) sıralamasında ilk. Görüldü yazma tek SQL: `INSERT … ON CONFLICT ("UserId","CardId") DO UPDATE SET "SeenAt" = excluded."SeenAt"`.
- `Program.cs`: migrate'ten sonra `TabuCardSeeder.SeedAsync(db, Path.Combine(AppContext.BaseDirectory, "Data", "taboo-cards.tr.json"))`; `AddSingleton<ITabuCardSource, EfTabuCardSource>()`.

- [ ] **Step 1: Failing tests:**
  - `TabuCardPoolTests` (JSON'u okur, DB'siz): `EveryCard_HasWordCategoryAndFiveDistinctForbidden`, `Words_AreUnique_IgnoringTurkishCase`, `Categories_AreFromTheFixedList`, `NoForbiddenWord_SharesTheMainWordsRoot` (Türkçe küçük harfle; ana kelimenin ≥3 harfli her parçasının ilk 3 harfi, yasaklı kelimenin herhangi bir parçasının başında geçmez), `NoText_HasLeadingOrTrailingSpaces`.
  - `TabuCardSourceTests` (Testcontainers, `ApiFactory` servisleri): `Seed_IsIdempotent_AndUpdatesChangedCards`, `Draw_PrefersCardsNoPlayerHasSeen`, `Draw_RecordsSeenForEveryPlayer`, `Draw_WhenAllSeen_ReturnsOldestSeen`, `Draw_NeverRepeatsInsideAGame` (tüm havuz çekilince `null`).
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula; `dotnet ef migrations add TabuCards`.
- [ ] **Step 4:** `dotnet test api` → PASS.
- [ ] **Step 5: Commit** `feat(api): tabu card pool, seeding and no-repeat card draw`

### Task 3: Tabu oturumu, aşama 1 — takımlar ve ayarlar

**Files:** Create `Games/Tabu/TabuSession.cs`, `TabuViews.cs`, `TabuModule.cs`; Modify `Program.cs`; Create `FunBox.Api.Tests/FakeTabuCards.cs`; Test `TabuSetupTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public sealed record TabuSettings(int TurnSeconds, int Passes, string Goal, int Target);   // Goal: "score" | "rounds"; varsayılan (60, 3, "score", 30)
  public sealed record TabuTeam(string Name, string Color, List<Guid> Members);
  public sealed record TabuMemory(List<TabuTeam> Teams, TabuSettings Settings);
  public sealed class TabuSession(Func<Guid> hostId, Func<Guid, UserDto?> member, Func<IReadOnlyList<Guid>> present,
      ITabuCardSource cards, TimeProvider time, TabuMemory? remembered, Action<TabuMemory> remember) : IGameSession
  public sealed class TabuModule(ITabuCardSource cards, TimeProvider time) : IGameModule   // Key "tabu"; GameMemory["tabu"] okur/yazar
  ```
  `present()` o an odadaki oyuncular (katılma sırasıyla). `FakeTabuCards : ITabuCardSource` — sabit kart listesi, `DrawAsync` sırayla verir, her çağrının `players` listesini kaydeder.
- Kurulum işlemleri (yalnızca `setup`'ta, sonra `"Takımlar kilitlendi."`):
  - Herkes: `"joinTeam" {team:int}`.
  - Oda sahibi (değilse `"Bunu yalnızca oda sahibi yapabilir."`): `"moveTeam" {user:Guid, team:int}`, `"randomize"` (odadaki herkesi takımlara karıştırıp dengeli dağıtır, takım sayısı değişmez), `"addTeam"` (en fazla 4 → `"En fazla 4 takım olabilir."`; boştaki ilk renk, ad `"Takım N"`), `"removeTeam" {team}` (en az 2 → `"En az 2 takım gerekli."`; üyeler takımsız kalır), `"renameTeam" {team, name}` (kırpılmış 1–16 karakter → `"Takım adı 1–16 karakter olmalı."`), `"colorTeam" {team, color}` (paletten ve boşta → `"Bu renk kullanılamaz."`), `"settings" {turnSeconds, passes, goal, target}` (`turnSeconds ∈ {30,45,60,90,120}`, `passes 0–5`, score hedefi `10–100`, tur `1–20`; değilse `"Geçersiz ayar."`).
  - `"begin"` (oda sahibi): odadaki takımlı oyuncular en az 4, her takımda (odadakilerden) en az 2 → değilse `"En az 4 kişi ve her takımda en az 2 kişi gerekli."`. Takımsız olanlar bu oyunu izler. Takımlardan odada olmayanlar düşer; takımlar kilitlenir; `remember(...)` çağrılır; aşama `ready`, ilk anlatıcı takım 0'ın ilk üyesi.
  - Hatalı `team`/`user` → `"Takım bulunamadı."` / `"Oyuncu bulunamadı."`. Odada olmayanın işlemi `"Odada değilsin."`.
- Başlangıç: `remembered` varsa takımlar (adlar, renkler, odadaki üyeler) ve ayarlar oradan; yoksa `Takım 1`/brick ve `Takım 2`/felt, ayarlar varsayılan, **herkes takımsız** başlar.
- Görünüm (tüm aşamalarda): `record TabuView(string Stage, bool IsHost, List<TeamView> Teams, List<UserDto> Unassigned, TabuSettings Settings, int Round, TurnView? Turn, ReadyView? Ready, FinishedView? Finished)`; `record TeamView(string Name, string Color, List<UserDto> Players, int Score)`. Bu task yalnızca `setup` alanlarını doldurur; diğerleri `null`.

- [ ] **Step 1: Failing tests:** `Start_EveryoneUnassigned_TwoDefaultTeams`, `Start_RestoresRememberedTeamsAndSettings` (odadan çıkmış üye düşer), `JoinTeam_MovesMe`, `HostOnlyActions_RejectedForOthers`, `HostActions_FollowCurrentHost`, `Randomize_BalancesEveryoneAcrossTeams` (5 kişi / 2 takım → 3+2), `AddTeam_UpToFour_RemoveTeam_DownToTwo`, `RenameAndColor_Validated` (aynı renk iki takımda olamaz), `Settings_Validated`, `Begin_NeedsFourPlayersAndTwoPerTeam`, `Begin_UnassignedPlayersWatch_AndTeamsAreRemembered`, `SetupActions_AfterBegin_Rejected`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula; `AddSingleton<IGameModule, TabuModule>()`.
- [ ] **Step 4:** `dotnet test api` → PASS.
- [ ] **Step 5: Commit** `feat(api): tabu team setup stage`

### Task 4: Tabu oturumu, aşama 2 — anlatım, süre, puan, bitiş

**Files:** Create `Games/Tabu/TabuSession.Turns.cs`; Modify `TabuSession.cs`, `TabuViews.cs`; Test `TabuTurnTests.cs`

**Interfaces:**
- Produces: işlemler `"ready"` (yalnızca sıradaki anlatıcı → `"Sıra sende değil."`), `"correct" {seq:int}`, `"pass" {seq}` (yalnızca anlatıcı → `"Bunu yalnızca anlatıcı yapabilir."`; pas bitti → `"Pas hakkın bitti."`), `"taboo" {seq}` (yalnızca rakip takımlardaki katılımcı → `"Tabu'ya yalnızca rakip takım basabilir."`). `seq` anlatımdaki kartın sırası; **güncel kart değilse işlem sessizce yok sayılır** (`null` döner, puan değişmez). `ready`/`turn` dışında bu işlemler `"Şu an anlatım yok."`. `IsFinished` sonrası her işlem `"Oyun bitti."`. Sabit `NarratorGrace = 30 sn`.
  ```csharp
  record CardView(string Word, List<string> Forbidden);                 // takım arkadaşına: ("✱✱✱✱✱", 5 × "✱✱✱✱✱")
  record TurnView(UserDto Narrator, int Team, string Role, CardView? Card, int Seq, int RemainingMs, bool Paused,
                  int PassesLeft, int Correct, int Passed, int Taboo);    // Role: "narrator" | "opponent" | "teammate" | "spectator"; spectator → Card null
  record TurnSummary(UserDto Narrator, int Team, List<string> Correct, List<string> Passed, List<string> Taboo, string? TimedOut, int Points);   // TimedOut: süre bitince ekrandaki kart, puansız
  record ReadyView(UserDto Narrator, int Team, bool IsMe, TurnSummary? Last);   // izleyiciye Last = null
  record FinishedView(List<int> Winners, TurnSummary? Last);                    // Winners birden çoksa berabere; izleyiciye Last = null
  ```
- Kurallar (testlerin tek başına belirlemediği kısım):
  - **Sıra:** takımlar sırayla (0,1,…); her takımın kendi anlatıcı imleci üyeleri arasında döner. Sıradaki anlatıcı odada değilse ya da bağlantısı kopuksa **atlanır ama anlatma hakkı takımda kalır**: aynı takımın bir sonraki bağlı üyesi anlatır; takımın sonuna gelinirse başa dönülür (kullanıcının kararı). Takımda bağlı hiç kimse yoksa o takımın sırası geçer (oyun takılmasın). Tüm takımlar birer kez sıra alınca `Round++`.
  - **ready → turn:** kart `cards.DrawAsync(katılımcılar (odada olanlar), oyunda kullanılanlar)` ile; süre `TurnSeconds`; `Seq = 1`. Her Doğru/Pas/Tabu'da `Seq++` ve yeni kart. `DrawAsync` `null` dönerse anlatım biter ve oyun biter.
  - **Puan:** Doğru +1, Tabu −1 anlatıcının takımına (eksiye düşebilir).
  - **Süre:** `Tick()`: `turn`'de ve duraklamada değilken süre dolduysa anlatım biter → `true`. Süre dolduğunda ekrandaki son kart özetin `TimedOut` alanına girer: ne doğru ne tabu, puana etkisi yok, ama herkes son kelimeyi görür (kullanıcının kararı). Anlatıcı koparsa (`OnPlayerConnectionChanged(narrator,false)`) süre durur; 30 sn içinde dönerse kalan süreyle devam; 30 sn dolunca `Tick()` anlatımı bitirir.
  - **Anlatım bitince:** hedef-puan modunda tur bittiyse ve bir takım ≥ hedefse, ya da tur modunda `Round > Target` ise oyun biter (`IsFinished`, kazananlar en yüksek puanlılar); değilse `ready`.
  - **Görünürlük:** rol `narrator` / `opponent` (başka takımdaki katılımcı) gerçek kartı alır; `teammate` sabit kalıbı; `spectator` (katılımcı olmayan) kartı da özeti de almaz.

- [ ] **Step 1: Failing tests** (`FakeTabuCards`, `FakeTimeProvider`; 2 takım × 2 kişi, gerekirse 3 takım): `Ready_OnlyNextNarrator`, `Ready_DrawsCardForPlayersInTheGame` (fake'e giden oyuncu listesi = katılımcılar), `Roles_SeeTheRightCard` (anlatıcı ve rakip gerçek, takım arkadaşı kalıp, izleyici null), `Correct_AddsPoint_NextCard`, `Pass_LimitedPerTurn`, `Taboo_OnlyOpponents_MinusOne`, `Taboo_TwoPresses_SameCard_OnePenalty`, `StaleCardSeq_IsIgnored`, `TimeUp_EndsTurn_SummaryListsCards_LastCardTimedOutWithoutPoints_NextTeamReady`, `NarratorRotatesWithinTeam`, `NextNarrator_SkipsDisconnectedPlayers_TeamKeepsTheTurn_WrapsAround`, `NarratorDisconnects_PausesUpTo30s_ThenTurnEnds`, `NarratorReturns_ResumesWithRemainingTime`, `ScoreGoal_FinishesAtEndOfRound_HighestWins`, `ScoreGoal_TieIsADraw`, `RoundsGoal_FinishesAfterLastRound`, `Spectator_GetsNoCardAndNoSummary`, `CardsRunOut_GameEnds`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** `dotnet test api` → PASS.
- [ ] **Step 5: Commit** `feat(api): tabu turns, timer, scoring and finish`

### Task 5: Tabu hub üzerinden uçtan uca

**Files:** Test `TabuHubTests.cs`; Modify `HubClient.cs` (gelen tüm `RoomState`'lerin ham JSON'unu tutan liste, yoksa)

- [ ] **Step 1: Tests:** `FullTurn_ThroughHub` (4 kişi: kurulum → begin → ready → doğru/tabu → süre dolunca saat yayını özeti getirir); `Teammate_NeverReceivesTheWord_OverTheWire` (anlatım sürerken — aşama `turn` — takım arkadaşının aldığı her mesajın ham JSON'unda o anlatımın hiçbir kart kelimesi yok; anlatım bitince özetteki kelimeleri görmesi serbest); `LateJoiner_SeesNoCard_AndIsNotRecordedAsSeen` (oyun sırasında gelen kişinin hiçbir mesajında kart/özet yok, DB'de `SeenCards` satırı yok); `TeamsSurviveReturnToLobby` (EndGame → yeniden Tabu başlat → takımlar aynı).
- [ ] **Step 2:** `dotnet test api` → PASS (yeni üretim kodu yok; fail ederse Task 1–4'e dönülür).
- [ ] **Step 3: Commit** `test(api): tabu end to end through the hub`

### Task 6: Web — Tabu kurulum ekranı

**Files:** Create `web/src/games/useCountdown.ts` (TombalaPlay'den taşınır), `games/tabu/types.ts`, `fixtures.ts`, `TabuSetup.tsx`, `Tabu.tsx`; Modify `games/tombala/TombalaPlay.tsx`, `pages/Room.tsx` (`GAME_SCREENS.tabu`, Tabu `ready: true`); Test `TabuSetup.test.tsx`, `Room.test.tsx`

**Interfaces:**
- `types.ts` Task 3–4'ün görünüm kayıtlarının TS karşılığı (camelCase). `TEAM_COLORS: Record<string, string>` → Tailwind sınıfı (`brick → bg-brick` …).
- Ekran: her takım bir renkli "masa kartı" (ad, oyuncular, "Bu takıma geç"); takımsızlar listesi; oda sahibine: takım adını düzenle, renk seç (6 renk, dolu olan pasif), takım ekle/çıkar, oyuncuya dokununca "Şu takıma taşı" sayfası, "Rastgele dağıt", ayarlar sayfası (süre, pas, bitiş türü ve hedef), "Oyunu başlat". Oyuncuya: "Oda sahibi başlatınca oyun başlar."

- [ ] **Step 1: Failing tests:** `shows teams and lets me join one` (`joinTeam {team}` gönderir), `host can randomize and start`, `host edits settings` (`settings` doğru gövdeyle), `non-host sees no host controls`, `Room shows Tabu as playable` (Yakında rozeti yok).
- [ ] **Step 2:** `npm --prefix web test` → FAIL.
- [ ] **Step 3:** Uygula (DESIGN.md'ye uy; frontend-design skill'i).
- [ ] **Step 4:** `npm --prefix web test` + `npx tsc -b` + `npm --prefix web run lint` → PASS.
- [ ] **Step 5: Commit** `feat(web): tabu team setup`

### Task 7: Web — anlatım, özet ve bitiş ekranları

**Files:** Create `games/tabu/TabuCard.tsx`, `TabuTurn.tsx`, `TabuReady.tsx`, `TabuResults.tsx`; Modify `Tabu.tsx`; Test `TabuTurn.test.tsx`, `TabuReady.test.tsx`, `TabuResults.test.tsx`

**Interfaces:**
- Kart: büyük ana kelime, altında çizgiyle ayrılmış 5 yasaklı kelime; takım arkadaşında aynı kalıp `✱`. Üstte geri sayım (`useCountdown(remainingMs, view)`), duraklamada "Anlatıcının bağlantısı koptu" notu; skor şeridi (takım renkleri).
- Anlatıcı: "Doğru" (felt) ve "Pas (n)" butonları, ekranın altında büyük; Tabu sayısı artınca `navigator.vibrate?.(200)`. Rakip: ekranın altında tam genişlik büyük kırmızı **"Tabu!"**. Takım arkadaşı: "Tahmin et!" ve maskeli kart. İzleyici: "Oyun devam ediyor" + skorlar. Tüm butonlar `{ seq }` gönderir.
- Ready: önceki anlatımın özeti (bilinen / pas / tabu listeleri, süre bitince ekrandaki kart "Süre bitti" diye puansız, anlatımın puanı), sıradaki anlatıcıya büyük "Hazırım", diğerlerine "Sıradaki: X".
- Bitiş: kazanan takım(lar) ya da "Berabere", puan tablosu; oda sahibine "Lobiye dön" (EndGame).

- [ ] **Step 1: Failing tests:** `narrator sees the card with Doğru and Pas` (`correct {seq}` gönderir), `pass button shows passes left and disables at zero`, `opponent gets the big Tabu button`, `teammate sees only the masked card`, `spectator sees no card`, `narrator phone vibrates when taboo count rises`, `countdown restarts on every new state`, `ready shows last turn summary and Hazırım only to the next narrator`, `results show the winner, a draw, and Lobiye dön for host`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** `npm --prefix web test` + `npx tsc -b` + lint → PASS.
- [ ] **Step 5: Commit** `feat(web): tabu turn, summary and results screens`

### Task 8: Kart havuzu — ~2000 kart

Kullanıcı 50 kartlık örneği onayladıktan sonra. Kartlar kategori kategori, partiler hâlinde yazılır (≈180 kart/kategori, 11 kategori; deyim/ikilemeler daha az olabilir).

**Files:** Modify `api/FunBox.Api/Data/taboo-cards.tr.json`; Modify `TabuCardPoolTests.cs`

- [ ] **Step 1:** `TabuCardPoolTests.Pool_HasAtLeast1900Cards` ekle → FAIL.
- [ ] **Step 2:** Her parti için: yaz → `TabuCardPoolTests` (tekrar, kök, 5 yasaklı, kategori) → elle kalite kontrolü (özel isim yok, ana kelime anlatılabilir, yasaklılar en bariz yollar, TDK yazımı) → parti başına commit `content(api): tabu cards — <kategori>`.
- [ ] **Step 3:** Tüm havuz: `dotnet test api` → PASS; kategori dağılımını ledger'a yaz.

### Task 9: Uçtan uca deneme ve yayın

- [ ] **Step 1:** Yerel API + Vite; Playwright ile 4–5 telefon (390×844): kurulum (takım seç, rastgele dağıt, ayar) → anlatım (doğru, pas, tabu, süre bitişi) → özet → sıradaki anlatıcı → bitiş → lobiye dönüş → yeniden Tabu (takımlar korunmuş). Her ekranın ekran görüntüsüne bakılır; takım arkadaşının ağ trafiğinde kelime aranır.
- [ ] **Step 2:** Bulunan her hata: önce başarısız test, sonra düzeltme.
- [ ] **Step 3:** `dotnet test api`, `npm --prefix web test` → PASS. Birleştirme ve push kullanıcı onayıyla (Render + Vercel otomatik yayınlar; migration başlangıçta uygulanır, kartlar tohumlanır).
