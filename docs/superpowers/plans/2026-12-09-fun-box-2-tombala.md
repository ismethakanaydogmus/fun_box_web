# Fun Box — Plan 2: Tombala Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Odada oda sahibinin Tombala'yı seçip başlattığı, oyuncuların lobide kart aldığı, sayıları oda sahibinin çektiği, oyuncuların kendi işaretlediği ve 1. Çinko → 2. Çinko → Tombala aşamalarının sunucuda doğrulandığı, kazanan ekranıyla biten eksiksiz bir Tombala oyunu.

**Architecture:** Plan 1'in `IGameModule` takma noktası genişletilir: her oyunun bir **lobi durumu** (`IGameLobby`, oyun seçilince oluşur, oyun bitince korunur) ve bir **oturumu** (`IGameSession`) olur; ikisi de oda kilidi (`Room.Gate`) altında çağrılır ve her oyuncuya kişiye özel görünüm verir. Hub çağrıları hata mesajını döndürür ("ok" ya da Türkçe mesaj). Tombala kuralları `api/FunBox.Api/Games/Tombala/` altında saf C# olarak (zaman `TimeProvider`, rastgele `RandomNumberGenerator`) yazılır ve doğrudan birim testlenir; web tarafında lobi, oyun ve sonuç ekranları `web/src/games/tombala/` altında.

**Tech Stack:** Plan 1 ile aynı (.NET 10, SignalR, xUnit + FakeTimeProvider; React 19 + Vite + Tailwind v4, Vitest + Testing Library). Yeni bağımlılık yok.

**Spec:** `docs/superpowers/specs/2026-12-08-fun-box-design.md` — §11 Tombala (tamamı), §8 Odalar (oyun seçimi, oyun sırasında katılma, sahiplik devri, bağlantı kopması), §12 Görsel tasarım.

## Global Constraints

- Plan 1'in Global Constraints'i aynen geçerli (Türkçe arayüz, mobil öncelik, `RandomNumberGenerator`, `TimeProvider`, Oyun Masası teması).
- Kart: **3 sıra × 9 sütun, her sırada 5 sayı, toplam 15 sayı (1–90)**; sütun aralıkları 1–9, 10–19, …, 70–79, **80–90**; sütun içinde yukarıdan aşağı artan. Aynı oyunda iki özdeş kart olmaz.
- Kişi başı **en fazla 6 kart**; oda sahibi de kart alır; oyun başladıktan sonra kart değişmez.
- Çekiliş 1–90 kriptografik karıştırma, tekrar imkânsız; **yalnızca oda sahibi** çeker; her çekimden sonra **3 sn** çekme kilidi.
- İşaretleme oyuncunun kendisinde; yalnızca **çekilmiş** sayı işaretlenir (sunucu doğrular); geri alınabilir; **geç işaretleme serbest**.
- Aşamalar: 1. Çinko (bir kartta 1 tam sıra) → 2. Çinko (aynı kartta 2 tam sıra) → Tombala (bir kartın 15 sayısı). Her aşama bir kez kazanılır; **aynı çekim aralığında** hak kazanan herkes kazanır; aralık yeni sayı çekilince kapanır.
- Buton bir aşama için oyuncuya **ilk kez** çıktığında **15 sn** çekiliş kilidi; aynı oyuncu aynı aşama için ikinci kez kilitleyemez; süre dolunca buton kalır ama kilitlemez.
- Tombala ilan edilen aralık kapanınca (oda sahibinin bir sonraki "çek" hamlesi) oyun biter; kazanan ekranı her aşamanın kazananlarını ve kartlarını gösterir.
- Oyun sürerken katılan kişi oyuna katılamaz; çekilen sayıları görür, kartı yoktur.
- Çekimde kısa titreşim (`navigator.vibrate`, destekleyen cihazda); büyük dokunma alanları; `prefers-reduced-motion` desteklenir.

## Review Focus

1. **Oyun ortasında oda sahibi değişir** (sahip çıkar ya da 2 dk dönmez): yeni sahip sayı çekebilmeli, eskisi çekememeli. → Task 4 `Draw_FollowsCurrentHost`.
2. **Oyun ortasında kopup geri gelen oyuncu** kartlarını ve işaretlerini aynen bulmalı. → Task 5 `Reconnect_MidGame_KeepsCardsAndMarks`.
3. **90 sayı bitti, Tombala çıkmadı:** "çek" çökmeden "Tüm sayılar çekildi." demeli; oda sahibi oyunu bitirebilmeli. → Task 4 `Draw_AllNumbersDrawn_ReturnsMessage`.
4. **Çinko butonuna iki kez basma / iki cihaz:** kazanan bir kez yazılmalı, ikinci basış "Çinko yok." almalı. → Task 4 `Claim_Twice_RecordsOnce`.
5. **Oyun sırasında gelen kişi** başkalarının kartlarını görmemeli, işaretleme/çinko yapamamalı. → Task 5 `LateJoiner_IsSpectator`.

---

## Dosya Yapısı

```
api/FunBox.Api/
  Games/IGameModule.cs                 IGameModule, IGameLobby, IGameSession (değişir)
  Games/Tombala/TombalaCard.cs         kart kaydı + üretici
  Games/Tombala/TombalaLobby.cs        lobi: kart al/çıkar/yenile
  Games/Tombala/TombalaSession.cs      çekiliş, işaret, aşama, kilit kuralları
  Games/Tombala/TombalaViews.cs        kişiye özel görünüm kayıtları
  Games/Tombala/TombalaModule.cs       IGameModule kaydı
  Rooms/Room.cs, Rooms/RoomManager.cs  lobiler, Phase "finished", EndGame(by host)
  Realtime/GameHub.cs                  LobbyAction, GameAction → string, StartGame(), EndGame()
  Common/Dtos.cs                       RoomView'a Lobby
api/FunBox.Api.Tests/
  FakeGameModule.cs (değişir), TombalaCardTests.cs, TombalaLobbyTests.cs,
  TombalaSessionTests.cs, TombalaHubTests.cs, HubTests.cs / RoomManagerTests.cs (değişir)
web/src/
  lib/types.ts                         RoomView.lobby, phase 'finished'
  games/tombala/types.ts               lobi/oyun görünüm tipleri
  games/tombala/TicketGrid.tsx         3×9 kart (işaretlenebilir / salt okunur)
  games/tombala/TombalaLobby.tsx       kart alma ekranı
  games/tombala/TombalaGame.tsx        oyun ekranı (son sayı, çek, çinko butonu)
  games/tombala/TombalaResults.tsx     kazanan ekranı
  pages/Room.tsx                       faza ve oyuna göre ekran seçer
```

---

### Task 1: Oyun lobisi altyapısı ve sonuç döndüren hub çağrıları

**Files:**
- Modify: `api/FunBox.Api/Games/IGameModule.cs`, `Rooms/Room.cs`, `Rooms/RoomManager.cs`, `Realtime/GameHub.cs`, `Common/Dtos.cs`
- Modify: `api/FunBox.Api.Tests/FakeGameModule.cs`, `RoomManagerTests.cs`, `HubTests.cs`

**Interfaces:**
- Produces (C#):
  ```csharp
  public interface IGameModule { string Key { get; } IGameLobby CreateLobby(Room room); IGameSession Start(Room room, IGameLobby lobby); } // Start: GameStartException
  public interface IGameLobby { object? ViewFor(Guid userId); string? Handle(Guid userId, string action, JsonElement payload); void OnPlayerLeft(Guid userId); } // Handle: null = ok
  public interface IGameSession { object? ViewFor(Guid userId); Task<string?> HandleAsync(Guid userId, string action, JsonElement payload); bool IsFinished { get; } void OnPlayerConnectionChanged(Guid userId, bool connected); }
  ```
  `Room.Lobby` (`IGameLobby?`, seçili oyunun lobisi; lobiler oyun anahtarına göre saklanır, oyun değiştirip geri gelince korunur). `Room.Phase`: `"lobby" | "playing" | "finished"` (`Session.IsFinished` → finished). `RoomView(..., object? Game, long Version, object? Lobby)`.
  `RoomManager.StartGame(string code, Guid byUserId) → string?`, `RoomManager.EndGame(string code, Guid byUserId) → string?` ("Oyunu yalnızca oda sahibi bitirebilir."). `Remove` her lobiye `OnPlayerLeft` çağırır.
  Hub: `LobbyAction(string action, JsonElement payload) → "ok" | mesaj`, `GameAction(...) → "ok" | mesaj`, `StartGame() → "ok" | mesaj`, `EndGame() → "ok" | mesaj`. Lobi işlemi yalnızca oyun yokken ve odadaki oyuncudan kabul edilir ("Oyun sürüyor."), aksi halde broadcast yok.
- `IGameModule` belge notu korunur: oturum/lobi asla `RoomManager`/`RoomBroadcaster` çağırmaz.

- [ ] **Step 1: Failing tests** — FakeGameModule'ü yeni arayüze taşı (lobi: `"ping"` işlemi sayaç artırır, `"bad"` → `"Olmaz."`; `ViewFor` → `{ pings }`; oturum `"bad"` → `"Olmaz."`). Testler:
  - `HubTests.LobbyAction_UpdatesLobbyView_ForEveryone` — host fake'i seçer, A `LobbyAction("ping")` → `"ok"`; iki istemci de `Lobby.pings == 1` alır.
  - `HubTests.LobbyAction_Error_ReturnsMessage` — `"bad"` → `"Olmaz."`.
  - `HubTests.GameAction_Error_ReturnsMessage` — oyun başlamışken `"bad"` → `"Olmaz."`.
  - `HubTests.FinishedSession_PhaseFinished_HostEndsToLobby` — `"finish"` sonrası `Phase == "finished"`; A `EndGame()` → hata mesajı; host `EndGame()` → `"ok"`, `Phase == "lobby"`, lobi sayacı korunmuş.
  - `RoomManagerTests.LeftPlayer_RemovedFromLobby` — süre dolup oyuncu düşünce fake lobi `OnPlayerLeft` kaydını içerir.
- [ ] **Step 2:** `dotnet test api` → yeni testler derlenmez/başarısız.
- [ ] **Step 3:** Arayüzleri, `Room`/`RoomManager`/hub/`RoomView` değişikliklerini uygula; `RoomBroadcaster` değişmez.
- [ ] **Step 4:** `dotnet test api` → hepsi PASS.
- [ ] **Step 5:** Web tipleri: `RoomView.lobby: unknown`, `phase: 'lobby' | 'playing' | 'finished'`; `fakes.tsx` `lobby: null`. `npm test` + `npx tsc -b` (web) → PASS.
- [ ] **Step 6: Commit** `feat(api): game lobbies and hub calls that report errors`

### Task 2: Tombala kartı ve üretici

**Files:** Create `Games/Tombala/TombalaCard.cs`; Test `TombalaCardTests.cs`

**Interfaces:**
- Produces: `public sealed record TombalaCard(int[][] Rows)` — 3 dizi × 9 hücre, `0` = boş. Üyeler: `IEnumerable<int> Numbers`, `int[] RowNumbers(int row)`, `string Key` (sıralı sayılar `","` ile; özdeşlik karşılaştırması için).
  `public static class TombalaCards { TombalaCard Generate(); TombalaCard GenerateUnique(ISet<string> takenKeys); }` — `GenerateUnique` ürettiği kartın `Key`'ini kümeye ekler.
- Sütun `c` aralığı: `c == 0 → 1–9`, `c == 8 → 80–90`, diğerleri `c*10 … c*10+9`. **Her sütunda en az 1, en çok 3 sayı** (gerçek kart düzeni).

- [ ] **Step 1: Failing tests** (`Generate` 2000 kez):
  - `Generate_HasThreeRowsOfFiveInNineColumns` — her sırada 9 hücre, tam 5 dolu; toplam 15 farklı sayı.
  - `Generate_NumbersFitColumnRanges_AndAscendDownColumns`.
  - `Generate_EveryColumnHasOneToThreeNumbers`.
  - `GenerateUnique_NeverRepeatsATakenCard` — 500 kartlık kümede tekrar yok; `takenKeys.Count == 500`.
- [ ] **Step 2:** Run → FAIL (tip yok).
- [ ] **Step 3:** Algoritma: sütun sayılarını belirle (her sütuna 1, kalan 6'yı en çok 3 olacak şekilde rastgele dağıt) → her sütunun dolu satırlarını rastgele seç, satır toplamları 5 değilse yeniden dene → her sütun için aralıktan farklı sayılar seç, yukarıdan aşağı artan yerleştir. Tüm rastgele seçimler `RandomNumberGenerator.GetInt32`.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5: Commit** `feat(api): tombala card generator`

### Task 3: Tombala lobisi (kart al / çıkar / yenile)

**Files:** Create `Games/Tombala/TombalaLobby.cs`, `Games/Tombala/TombalaViews.cs` (lobi kısmı); Test `TombalaLobbyTests.cs`

**Interfaces:**
- Produces: `TombalaLobby : IGameLobby` — `IReadOnlyDictionary<Guid, IReadOnlyList<TombalaCard>> Cards`. İşlemler: `"addCard"` (yük yok), `"removeCard" {index:int}`, `"renewCard" {index:int}`. `const int MaxCards = 6`. Mesajlar: `"En fazla 6 kart alabilirsin."`, `"Kart bulunamadı."`.
  Görünüm: `record TombalaLobbyView(List<TombalaCard> MyCards, List<CardCount> Counts, int MaxCards)`, `record CardCount(Guid UserId, int Cards)`. Kimse başkasının kart sayılarını değil, yalnızca adetini görür.
- Ruling'e açık karar: oyuncular **0 kartla** başlar (kart almayan izler); oyun bitip lobiye dönülünce kartlar korunur, "Yenile" ile değiştirilebilir.

- [ ] **Step 1: Failing tests:** `AddCard_UpToSix_ThenRejects`, `RemoveCard_DropsIt`, `RenewCard_ReplacesWithDifferentCard`, `Cards_AreUniqueAcrossPlayers` (6 oyuncu × 6 kart, `Key` tekrarı yok), `View_ShowsOnlyMyCards_AndOthersCounts`, `PlayerLeft_LosesCards`, `BadIndex_ReturnsMessage`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula. `TombalaLobby` doğrudan (`new TombalaLobby()`) testlenir; modül kaydı Task 4'te.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5: Commit** `feat(api): tombala lobby with card picking`

### Task 4: Tombala oturumu — çekiliş, işaret, aşamalar, kilitler

**Files:** Create `Games/Tombala/TombalaSession.cs`, `Games/Tombala/TombalaModule.cs`, `TombalaViews.cs` (oyun kısmı); Modify `Program.cs`; Test `TombalaSessionTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public sealed record TombalaPlayer(UserDto User, IReadOnlyList<TombalaCard> Cards);
  public sealed class TombalaSession(IReadOnlyDictionary<Guid, TombalaPlayer> players, Func<Guid> hostId, TimeProvider time, int[]? drawOrder = null) : IGameSession
  ```
  `drawOrder` verilmezse 1–90 `RandomNumberGenerator.Shuffle` ile karıştırılır (testler sırayı verir). Sabitler: `DrawCooldown = 3 sn`, `ClaimLock = 15 sn`.
  İşlemler: `"draw"`, `"mark" {card:int, number:int}`, `"unmark" {card, number}`, `"claim"`.
  Aşama: `1` = 1. Çinko, `2` = 2. Çinko, `3` = Tombala.
  Görünüm: `record TombalaGameView(List<int> Drawn, bool Participant, bool IsHost, List<MarkedCard> MyCards, List<int> Claimable, List<Winner> Winners, int DrawCooldownMs, int DrawBlockedMs, bool TombalaWon, bool Finished)`; `record MarkedCard(int[][] Rows, List<int> Marked)`; `record Winner(int Stage, UserDto User, int CardIndex, MarkedCard Card)`.
- Kurallar (algoritmanın testlerin belirlemediği kısmı):
  - **Karşılanan aşamalar** bir oyuncu için: kartlarından birinde tam sıra sayısı ≥1 → {1}; ≥2 → {1,2}; 3 → {1,2,3}.
  - **Claimable(u)** = karşılanan ∩ { aşama hiç kazanılmamış **ya da** bu aralıkta (`wonAtDraw == Drawn.Count`) kazanılmış } − u'nun zaten kazandıkları.
  - **Kilit:** `mark` sonrası Claimable'a **ilk kez** giren her (u, aşama) için `lockEnd[(u,aşama)] = now + 15 sn` (bir kez yazılır, yenilenmez). "draw", `lockEnd > now` olan **ve hâlâ Claimable(u)'da olan** bir çift varken reddedilir; `DrawBlockedMs` bunların en büyük kalanı.
  - `claim`: Claimable boşsa `"Çinko yok."`; değilse her aşama için kazanan kaydı (`CardIndex` = aşamayı karşılayan ilk kart, `wonAtDraw = Drawn.Count`).
  - `draw`: oda sahibi değil → `"Sayıyı yalnızca oda sahibi çeker."`; 3 sn dolmadı → `"Herkes işaretlesin, biraz bekle."`; kilit → `"Biri çinko yapmak üzere, biraz bekle."`; Tombala kazanılmışsa sayı çekmez, `Finished = true`; 90 sayı bittiyse `"Tüm sayılar çekildi."`.
  - `mark`: katılımcı değil → `"Bu oyunda kartın yok."`; kartta yok → `"Bu sayı kartında yok."`; çekilmedi → `"Bu sayı henüz çekilmedi."`. `Finished` sonrası her işlem `"Oyun bitti."`.
  - `TombalaModule : IGameModule` — `Key = "tombala"`, ctor `(TimeProvider time)`, `CreateLobby` → `new TombalaLobby()`. `Start` yalnızca o an odada olan oyuncuların lobi kartlarını ve `room.Players`'tan `UserDto`'yu alır; `hostId = () => room.HostId` (kilit altında okunur); kartı olan kimse yoksa `GameStartException("Başlamak için en az bir kişi kart almalı.")`. `Program.cs`: `AddSingleton<IGameModule, TombalaModule>()`.

- [ ] **Step 1: Failing tests** (sabit `drawOrder`, `FakeTimeProvider`; kartlar elle kurulan `TombalaCard`):
  - `Draw_NonHost_Rejected`, `Draw_WithinThreeSeconds_Rejected_ThenAllowed`, `Draw_NeverRepeats_AllNinety`
  - `Mark_UndrawnOrNotOnCard_Rejected`, `Unmark_RemovesMark`, `LateMark_StillCounts` (sayı çekildikten 5 çekim sonra işaretlenir, aşama açıksa claimable)
  - `FirstRow_MakesStageOneClaimable_AndLocksDrawFor15s` (14 sn'de draw → kilit mesajı; 15 sn'de serbest; buton hâlâ claimable)
  - `Lock_NotRenewed_ByUnmarkRemark`
  - `Claim_StageOne_RecordsWinnerWithCard`, `Claim_Twice_RecordsOnce`
  - `SameInterval_TwoPlayers_BothWin`, `AfterNextDraw_StageClosed_NoButton`
  - `SkipStages_ClaimsAllSatisfied` (aşama 1 açıkken iki sıra tamamlayan → claim {1,2})
  - `Tombala_ThenDraw_FinishesGame`, `Draw_AllNumbersDrawn_ReturnsMessage`, `Draw_FollowsCurrentHost`
  - `View_SpectatorHasNoCards_NotParticipant`, `Module_Start_NoCards_Throws`
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula; `TombalaModule`'ü kaydet.
- [ ] **Step 4:** `dotnet test api` → hepsi PASS.
- [ ] **Step 5: Commit** `feat(api): tombala session rules`

### Task 5: Tombala hub üzerinden uçtan uca

**Files:** Test `TombalaHubTests.cs` (gerekirse `HubClient`'a yardımcı)

**Interfaces:** Consumes Task 1–4. Yeni üretim kodu beklenmez; test bir hata gösterirse ilgili taskın kodu düzeltilir (ledger'a ruling).

- [ ] **Step 1: Tests:** `FullRound_ThroughHub` (host seçer, iki oyuncu kart alır, başlar, host çeker, oyuncu işaretler, çinko → herkes kazananı görür; `FakeTimeProvider` ile 3 sn ilerletilir), `Start_NoCards_ReturnsMessage`, `OthersCards_NeverInMyView` (B'nin görünüm JSON'unda A'nın kart sayıları geçmez), `LateJoiner_IsSpectator` (oyun sürerken katılan: `Participant == false`, `mark` → `"Bu oyunda kartın yok."`), `Reconnect_MidGame_KeepsCardsAndMarks`, `HostLeaves_NewHostCanDraw`.
- [ ] **Step 2:** `dotnet test api` → PASS (kırmızı çıkanı düzelt).
- [ ] **Step 3: Commit** `test(api): tombala end to end through the hub`

### Task 6: Web — Tombala kartı ve lobi ekranı

**Files:** Create `web/src/games/tombala/types.ts`, `TicketGrid.tsx`, `TombalaLobby.tsx` (+ testler); Modify `pages/Room.tsx`, `pages/Room.test.tsx`

**Interfaces:**
- Produces (TS, sunucu JSON'u camelCase):
  ```ts
  export type Stage = 1 | 2 | 3
  export interface TicketDto { rows: number[][] }
  export interface MarkedTicket extends TicketDto { marked: number[] }
  export interface TombalaLobbyView { myCards: TicketDto[]; counts: { userId: string; cards: number }[]; maxCards: number }
  export interface TombalaGameView { drawn: number[]; participant: boolean; isHost: boolean; myCards: MarkedTicket[]; claimable: Stage[]; winners: { stage: Stage; user: UserDto; cardIndex: number; card: MarkedTicket }[]; drawCooldownMs: number; drawBlockedMs: number; tombalaWon: boolean; finished: boolean }
  export const STAGE_NAMES: Record<Stage, string> = { 1: '1. Çinko', 2: '2. Çinko', 3: 'Tombala' }
  ```
  `TicketGrid({ ticket, drawn?, onToggle?, highlight? })` — 3×9 ızgara; boş hücreler dolgu deseni; `onToggle` verilirse çekilmiş sayılar dokunulabilir `button`, çekilmemiş olanlar `disabled`; işaretli hücre pul gibi (masa yeşili daire). Hücre en az 36 px, 390 px genişliğe sığar.
  `TombalaLobby({ view, players })` — "Kart al" (`LobbyAction('addCard')`, 6'da pasif ve "En fazla 6 kart"), her kart altında "Yenile"/"Çıkar"; oyuncu listesinde kart adedi. Hata mesajı `useToast` ile.
- `Room.tsx`: Tombala kartındaki "Yakında" kalkar (Tabu'da kalır); seçili oyun `tombala` ve `phase === 'lobby'` ise `TombalaLobby` + oda sahibine "Oyunu başlat" (`StartGame`, hata → toast). `playing`/`finished` için Task 7 bileşenleri.

- [ ] **Step 1: Failing tests:** `TicketGrid` — 27 hücre, 15 sayı; çekilmemiş sayı `disabled`; çekilmiş sayıya dokununca `onToggle(n)`. `TombalaLobby` — "Kart al" → `invoke('LobbyAction','addCard', {})`; 6 kartta buton pasif; "Çıkar" → `removeCard {index}`. `Room` — host Tombala lobisinde "Oyunu başlat" → `invoke('StartGame')`; hata dönerse toast metni görünür.
- [ ] **Step 2:** `npm test` → FAIL.
- [ ] **Step 3:** Uygula (DESIGN.md token'ları; kart gerçek tombala kartı görünümünde: krem zemin, mürekkep çizgiler, hafif eğik `piece`).
- [ ] **Step 4:** `npm test`, `npx tsc -b`, `npm run lint` → PASS.
- [ ] **Step 5: Commit** `feat(web): tombala tickets and lobby`

### Task 7: Web — oyun ve kazanan ekranı

**Files:** Create `games/tombala/TombalaGame.tsx`, `TombalaResults.tsx` (+ testler); Modify `pages/Room.tsx`

**Interfaces:**
- `TombalaGame({ view })`:
  - Üstte son çekilen sayı büyük (Fraunces, mustard pul); "Çekilenler (n)" dokununca `Sheet` içinde 1–90 tablosu, çekilenler dolu.
  - Oda sahibine büyük "Sayı çek" (`GameAction('draw')`); `drawCooldownMs`/`drawBlockedMs` > 0 iken pasif ve yerel geri sayımla "3…" / "Çinko bekleniyor 12 sn"; `tombalaWon` ise metin "Sonuçları göster".
  - Kartlarım: `TicketGrid` ile işaretleme (`mark`/`unmark`).
  - `claimable` doluysa ekranın altına sabit, tuğla rengi, tam genişlik buton: etiket aşama adlarından (`[1]` → "1. Çinko!", `[1,2]` → "1. ve 2. Çinko!", `3` içeriyorsa "Tombala!"); basınca `claim`.
  - Son sayı değişince `navigator.vibrate?.(40)`; kazanan eklenince toast ("Ayşe 1. Çinko yaptı!").
  - İzleyici (`participant === false`): "Oyun devam ediyor, bir sonraki elde kart alabilirsin." + çekilen sayılar.
  - Oda sahibi için küçük "Oyunu bitir" (onay `Sheet`'i) → `EndGame`.
- `TombalaResults({ view })` (`phase === 'finished'`): her aşama için kazanan(lar), avatar + ad + `TicketGrid` (kazanan kart, `highlight` ile tamamlanan sıralar); oda sahibine "Lobiye dön" (`EndGame`), diğerlerine "Oda sahibi lobiye dönünce yeni el başlar."

- [ ] **Step 1: Failing tests:** claim butonu etiketleri (3 durum) ve `invoke('GameAction','claim', {})`; host olmayan "Sayı çek" görmez; `drawBlockedMs: 12000` iken buton pasif ve "12" metni; izleyici metni; sonuç ekranı kazananı ve "Lobiye dön" (yalnızca host) gösterir.
- [ ] **Step 2:** `npm test` → FAIL.
- [ ] **Step 3:** Uygula; geri sayım `setInterval` ile yerel, görünüm her gelişte sıfırlanır.
- [ ] **Step 4:** `npm test`, `npx tsc -b`, `npm run lint` → PASS.
- [ ] **Step 5: Commit** `feat(web): tombala game and results screens`

### Task 8: Uçtan uca deneme ve yayın

**Files:** yok (yalnızca doğrulama); gerekirse küçük düzeltmeler.

- [ ] **Step 1:** Yerelde API (5080) + Vite (5173) + Postgres (5434) çalıştır; playwright ile 3 telefon (390×844): host + 2 oyuncu → kayıt, oda, Tombala seç, kart al, başlat, çek (3 sn), işaretle, 1. Çinko, Tombala, sonuç ekranı, lobiye dön. Her adımın ekran görüntüsüne bak.
- [ ] **Step 2:** `dotnet test api` ve `npm test` tam → PASS.
- [ ] **Step 3:** Kullanıcı onayıyla `main`'e birleştir ve gönder (Render + Vercel otomatik yayınlar); canlıda `/health` ve kısa bir el.
- [ ] **Step 4: Commit** (varsa düzeltmeler) `fix: tombala polish from end-to-end run`
