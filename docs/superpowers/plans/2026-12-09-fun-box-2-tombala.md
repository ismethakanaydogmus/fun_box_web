# Fun Box — Plan 2: Tombala Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Oda sahibinin lobide Tombala'yı seçip başlattığı; oyunun önce kart seçimi aşamasıyla açıldığı, oda sahibi "Çekilişi başlat" deyince sayıların çekildiği, oyuncuların kendi işaretlediği ve 1. Çinko → 2. Çinko → Tombala aşamalarının sunucuda doğrulandığı, kazanan ekranıyla biten eksiksiz bir Tombala oyunu.

**Architecture:** Lobi oyunlardan bağımsız kalır (Plan 1'deki gibi: oyuncular, oyun seçimi, başlat). Oyuna özel her şey oyunun **oturumunda** (`IGameSession`) yaşar; Tombala oturumu iki aşamalıdır: `setup` (kart al/çıkar/yenile) → `drawing` (çekiliş, işaret, çinko). Hub çağrıları sonuç döndürür ("ok" ya da Türkçe mesaj) ki oyuncu "3 sn bekle" gibi uyarıları görsün; biten oyun `finished` fazında kazanan ekranını gösterir, oda sahibi lobiye döndürür. Tombala kuralları `api/FunBox.Api/Games/Tombala/` altında saf C# (zaman `TimeProvider`, rastgele `RandomNumberGenerator`) ve doğrudan birim testli; web ekranları `web/src/games/tombala/` altında.

**Tech Stack:** Plan 1 ile aynı (.NET 10, SignalR, xUnit + FakeTimeProvider; React 19 + Vite + Tailwind v4, Vitest + Testing Library). Yeni bağımlılık yok.

**Spec:** `docs/superpowers/specs/2026-12-08-fun-box-design.md` — §11 Tombala, §8 Odalar (oyun seçimi ve lobinin oyunlardan bağımsızlığı, oyun sırasında katılma, sahiplik devri, bağlantı kopması), §12 Görsel tasarım.

## Global Constraints

- Plan 1'in Global Constraints'i aynen geçerli (Türkçe arayüz, mobil öncelik, `RandomNumberGenerator`, `TimeProvider`, Oyun Masası teması).
- **Lobi oyunlardan bağımsız:** lobiye oyuna özel durum, buton ya da kural eklenmez; oyun kuralları yalnızca oyun başlatıldıktan sonra işler.
- Kart: **3 sıra × 9 sütun, her sırada 5 sayı, toplam 15 sayı (1–90)**; sütun aralıkları 1–9, 10–19, …, 70–79, **80–90**; sütun içinde yukarıdan aşağı artan. Aynı oyunda iki özdeş kart olmaz.
- Kart seçimi oyunun ilk aşamasında: kişi başı **en fazla 6 kart** (al/çıkar/yenile); oda sahibi de alır; "Çekilişi başlat" sonrası kart değişmez; kartsız olan izler.
- Çekiliş 1–90 kriptografik karıştırma, tekrar imkânsız; **yalnızca oda sahibi** çeker; her çekimden sonra **3 sn** çekme kilidi.
- İşaretleme oyuncunun kendisinde; yalnızca **çekilmiş** sayı işaretlenir (sunucu doğrular); geri alınabilir; **geç işaretleme serbest**.
- Aşamalar: 1. Çinko (bir kartta 1 tam sıra) → 2. Çinko (aynı kartta 2 tam sıra) → Tombala (bir kartın 15 sayısı). Her aşama bir kez kazanılır; **aynı çekim aralığında** hak kazanan herkes kazanır; aralık yeni sayı çekilince kapanır.
- Buton bir aşama için oyuncuya **ilk kez** çıktığında **15 sn** çekiliş kilidi; aynı oyuncu aynı aşama için ikinci kez kilitleyemez; süre dolunca buton kalır ama kilitlemez.
- Tombala ilan edilen aralık kapanınca (oda sahibinin bir sonraki "çek" hamlesi) oyun biter; kazanan ekranı her aşamanın kazananlarını ve kartlarını gösterir.
- Çekiliş başladıktan sonra katılan kişi o eli izler; kart seçimi sürerken katılan kart alıp oynayabilir.
- Çekimde kısa titreşim (`navigator.vibrate`, destekleyen cihazda); büyük dokunma alanları; `prefers-reduced-motion` desteklenir.

## Review Focus

1. **Oyun ortasında oda sahibi değişir** (sahip çıkar ya da 2 dk dönmez): yeni sahip çekilişi başlatabilmeli/sayı çekebilmeli, eskisi çekememeli. → Task 4 `Draw_FollowsCurrentHost`, Task 5 `HostLeaves_NewHostCanDraw`.
2. **Oyun ortasında kopup geri gelen oyuncu** kartlarını ve işaretlerini aynen bulmalı. → Task 5 `Reconnect_MidGame_KeepsCardsAndMarks`.
3. **90 sayı bitti, Tombala çıkmadı:** "çek" çökmeden "Tüm sayılar çekildi." demeli; oda sahibi oyunu bitirebilmeli. → Task 4 `Draw_AllNumbersDrawn_ReturnsMessage`.
4. **Çinko butonuna iki kez basma / iki cihaz:** kazanan bir kez yazılmalı, ikinci basış "Çinko yok." almalı. → Task 4 `Claim_Twice_RecordsOnce`.
5. **Kart seçimi sırasında odadan çıkan kişi** çekiliş başlayınca oyuncu sayılmamalı; çekiliş başladıktan sonra gelen başkalarının kartlarını görmemeli, işaretleme/çinko yapamamalı. → Task 3 `Begin_IgnoresCardsOfPlayersWhoLeft`, Task 5 `LateJoiner_IsSpectator`.

---

## Dosya Yapısı

```
api/FunBox.Api/
  Games/IGameModule.cs                 IGameModule.Start(room) (settings kalkar), IGameSession.HandleAsync → string?
  Games/Tombala/TombalaCard.cs         kart kaydı + üretici
  Games/Tombala/TombalaSession.cs      setup (kart seçimi) + drawing (çekiliş, işaret, aşama, kilit)
  Games/Tombala/TombalaViews.cs        kişiye özel görünüm kayıtları
  Games/Tombala/TombalaModule.cs       IGameModule kaydı
  Rooms/Room.cs, Rooms/RoomManager.cs  Phase "finished", StartGame/EndGame(by host)
  Realtime/GameHub.cs                  GameAction/StartGame/EndGame → string
api/FunBox.Api.Tests/
  FakeGameModule.cs (değişir), TombalaCardTests.cs, TombalaSetupTests.cs,
  TombalaDrawingTests.cs, TombalaHubTests.cs, HubTests.cs / RoomManagerTests.cs (değişir)
web/src/
  lib/types.ts                         phase 'finished'
  games/tombala/types.ts               görünüm tipleri
  games/tombala/TicketGrid.tsx         3×9 kart (işaretlenebilir / salt okunur)
  games/tombala/TombalaSetup.tsx       kart seçimi ekranı
  games/tombala/TombalaPlay.tsx        çekiliş ekranı (son sayı, çek, çinko butonu)
  games/tombala/TombalaResults.tsx     kazanan ekranı
  games/tombala/Tombala.tsx            görünümün aşamasına göre ekran seçer
  pages/Room.tsx                       lobi ya da oyun ekranı
```

---

### Task 1: Sonuç döndüren hub çağrıları, bitiş fazı ve oda sahibinin oyunu bitirmesi

**Files:**
- Modify: `api/FunBox.Api/Games/IGameModule.cs`, `Rooms/Room.cs`, `Rooms/RoomManager.cs`, `Realtime/GameHub.cs`
- Modify: `api/FunBox.Api.Tests/FakeGameModule.cs`, `RoomManagerTests.cs`, `HubTests.cs`; `web/src/lib/types.ts`, `web/src/test/fakes.tsx`

**Interfaces:**
- Produces (C#):
  ```csharp
  public interface IGameModule { string Key { get; } IGameSession Start(Room room); } // GameStartException ile Türkçe hata
  public interface IGameSession { object? ViewFor(Guid userId); Task<string?> HandleAsync(Guid userId, string action, JsonElement payload); bool IsFinished { get; } void OnPlayerConnectionChanged(Guid userId, bool connected); } // HandleAsync: null = ok
  ```
  `Room.Phase`: `"lobby" | "playing" | "finished"` (`Session.IsFinished` → finished).
  `RoomManager.StartGame(string code, Guid byUserId) → string?`; `RoomManager.EndGame(string code, Guid byUserId) → string?` (sahip değilse `"Oyunu yalnızca oda sahibi bitirebilir."`, oyun yoksa `"Oyun yok."`).
  Hub: `StartGame() → "ok" | mesaj`, `GameAction(string action, JsonElement payload) → "ok" | mesaj` (odada değil / oyun yok → `"Oyun yok."`), `EndGame() → "ok" | mesaj`. Hata dönen işlemde broadcast yapılmaz.
- `IGameModule` belge notu korunur: oturum asla `RoomManager`/`RoomBroadcaster` çağırmaz; oturum `room`'u yalnızca kilit altında okur.

- [ ] **Step 1: Failing tests** — FakeGameModule'ü yeni arayüze taşı: `Start(room)` odada 2'den az kişi varsa `GameStartException("En az 2 oyuncu gerekli.")` atar (eski `{"fail":true}` ayarının yerine; onu kullanan testler buna uyarlanır); fake oturumda `"bad"` → `"Olmaz."`, `"finish"` → `IsFinished = true`, diğerleri `null`. Testler:
  - `HubTests.GameAction_Error_ReturnsMessage_NoBroadcast` — `"bad"` → `"Olmaz."`, ardından 300 ms içinde yeni `RoomState` gelmez.
  - `HubTests.FinishedSession_PhaseFinished_HostEndsToLobby` — `"finish"` → `Phase == "finished"`; oyuncu `EndGame()` → `"Oyunu yalnızca oda sahibi bitirebilir."`; host `EndGame()` → `"ok"`, `Phase == "lobby"`, `SelectedGame` korunur.
  - `HubTests.HostCanEndRunningGame` — `playing` iken host `EndGame()` → `"ok"`, `Phase == "lobby"`.
  - `RoomManagerTests.StartGame_ByNonHost_ReturnsMessage` (mevcut test yeni imzaya uyarlanır).
- [ ] **Step 2:** `dotnet test api` → yeni testler başarısız.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** `dotnet test api` → hepsi PASS.
- [ ] **Step 5:** Web: `RoomView.phase: 'lobby' | 'playing' | 'finished'`. `npm test` + `npx tsc -b` → PASS.
- [ ] **Step 6: Commit** `feat(api): hub calls report errors, finished phase, host ends game`

### Task 2: Tombala kartı ve üretici

**Files:** Create `Games/Tombala/TombalaCard.cs`; Test `TombalaCardTests.cs`

**Interfaces:**
- Produces: `public sealed record TombalaCard(int[][] Rows)` — 3 dizi × 9 hücre, `0` = boş. Üyeler: `IEnumerable<int> Numbers`, `int[] RowNumbers(int row)`, `string Key` (sıralı sayılar `","` ile; özdeşlik için).
  `public static class TombalaCards { TombalaCard Generate(); TombalaCard GenerateUnique(ISet<string> takenKeys); }` — `GenerateUnique` ürettiğinin `Key`'ini kümeye ekler.
- Sütun `c` aralığı: `c == 0 → 1–9`, `c == 8 → 80–90`, diğerleri `c*10 … c*10+9`. **Her sütunda 1–3 sayı** (gerçek kart düzeni).

- [ ] **Step 1: Failing tests** (`Generate` 2000 kez): `Generate_HasThreeRowsOfFiveInNineColumns` (her sıra 9 hücre, tam 5 dolu; 15 farklı sayı), `Generate_NumbersFitColumnRanges_AndAscendDownColumns`, `Generate_EveryColumnHasOneToThreeNumbers`, `GenerateUnique_NeverRepeatsATakenCard` (500 kart, tekrar yok, `takenKeys.Count == 500`).
- [ ] **Step 2:** Run → FAIL (tip yok).
- [ ] **Step 3:** Algoritma: her sütuna 1 sayı, kalan 6'yı sütun başına en çok 3 olacak şekilde rastgele dağıt → her sütunun dolu sıralarını rastgele seç, sıra toplamları 5 değilse yeniden dene → her sütuna aralığından farklı sayılar, yukarıdan aşağı artan. Tüm seçimler `RandomNumberGenerator.GetInt32`.
- [ ] **Step 4:** Run → PASS.
- [ ] **Step 5: Commit** `feat(api): tombala card generator`

### Task 3: Tombala oturumu, aşama 1 — kart seçimi

**Files:** Create `Games/Tombala/TombalaSession.cs`, `TombalaViews.cs`, `TombalaModule.cs`; Modify `Program.cs`; Test `TombalaSetupTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public sealed class TombalaSession(Func<Guid> hostId, Func<Guid, UserDto?> member, TimeProvider time, int[]? drawOrder = null) : IGameSession
  ```
  `member(id)` o an odadaki oyuncunun `UserDto`'su, değilse `null` (modülde `room.Players`'tan okunur, kilit altında). `drawOrder` verilmezse 1–90 `RandomNumberGenerator.Shuffle` ile karıştırılır (testler sırayı verir). `public string Stage` → `"setup" | "drawing"`.
  Kart seçimi işlemleri (yalnızca `setup`'ta; değilse `"Kartlar kilitlendi."`): `"addCard"`, `"removeCard" {index:int}`, `"renewCard" {index:int}`; `"begin"` (yalnızca oda sahibi → `"Çekilişi oda sahibi başlatır."`; kartı olan ve hâlâ odada olan kimse yoksa `"Başlamak için en az bir kişi kart almalı."`). `const int MaxCards = 6`; mesajlar `"En fazla 6 kart alabilirsin."`, `"Kart bulunamadı."`. Odada olmayan kullanıcının işlemi `"Odada değilsin."`.
  `begin`: kartı olan **ve o an odada olan** oyuncular katılımcı olur; kartlar kilitlenir; `Stage = "drawing"`.
  Görünüm (`setup`): `record TombalaView(string Stage, bool IsHost, List<TombalaCard> MyCards, List<CardCount> Counts, int MaxCards, TombalaDrawState? Drawing)`; `record CardCount(UserDto User, int Cards)`. Başkasının kart **içeriği** hiçbir görünümde yoktur, yalnızca adedi.
  `TombalaModule : IGameModule` — `Key = "tombala"`, ctor `(TimeProvider time)`; `Start(room)` yeni `TombalaSession` döner (`hostId = () => room.HostId`). `Program.cs`: `AddSingleton<IGameModule, TombalaModule>()`.
- Oyuncular kart seçimine **0 kartla** başlar; kartsız olan izler. *(ruling)*

- [ ] **Step 1: Failing tests:** `AddCard_UpToSix_ThenRejects`, `RemoveCard_DropsIt`, `RenewCard_ReplacesWithDifferentCard`, `Cards_UniqueAcrossPlayers` (6 oyuncu × 6 kart, `Key` tekrarı yok), `View_ShowsOnlyMyCards_AndOthersCounts`, `Begin_NonHost_Rejected`, `Begin_NoCards_ReturnsMessage`, `Begin_IgnoresCardsOfPlayersWhoLeft`, `CardActions_AfterBegin_Rejected`, `BadIndex_ReturnsMessage`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula; modülü kaydet.
- [ ] **Step 4:** `dotnet test api` → PASS.
- [ ] **Step 5: Commit** `feat(api): tombala card selection stage`

### Task 4: Tombala oturumu, aşama 2 — çekiliş, işaret, çinkolar, kilitler

**Files:** Modify `Games/Tombala/TombalaSession.cs`, `TombalaViews.cs`; Test `TombalaDrawingTests.cs`

**Interfaces:**
- Produces: işlemler `"draw"`, `"mark" {card:int, number:int}`, `"unmark" {card, number}`, `"claim"` (yalnızca `drawing`'de; `setup`'ta `"Çekiliş henüz başlamadı."`). Sabitler `DrawCooldown = 3 sn`, `ClaimLock = 15 sn`. Aşama: `1` = 1. Çinko, `2` = 2. Çinko, `3` = Tombala.
  `record TombalaDrawState(List<int> Drawn, bool Participant, List<MarkedCard> MyCards, List<int> Claimable, List<Winner> Winners, int DrawCooldownMs, int DrawBlockedMs, bool TombalaWon)`; `record MarkedCard(int[][] Rows, List<int> Marked)`; `record Winner(int Stage, UserDto User, int CardIndex, MarkedCard Card)`. `drawing`'de `TombalaView.MyCards` boş, kartlar `Drawing.MyCards`'ta işaretleriyle.
- Kurallar (testlerin tek başına belirlemediği kısım):
  - **Karşılanan aşamalar:** kartlarından birinde tam sıra sayısı ≥1 → {1}; ≥2 → {1,2}; 3 → {1,2,3}.
  - **Claimable(u)** = karşılanan ∩ { hiç kazanılmamış **ya da** bu aralıkta (`wonAtDraw == Drawn.Count`) kazanılmış } − u'nun kazandıkları.
  - **Kilit:** `mark` sonrası Claimable'a **ilk kez** giren her (u, aşama) için `lockEnd[(u,aşama)] = now + 15 sn` (bir kez yazılır). `draw`, `lockEnd > now` olan **ve hâlâ Claimable(u)'da** bir çift varken reddedilir; `DrawBlockedMs` bunların en büyük kalanı.
  - `claim`: Claimable boşsa `"Çinko yok."`; değilse her aşama için kazanan (`CardIndex` = aşamayı karşılayan ilk kart, `wonAtDraw = Drawn.Count`).
  - `draw`: sahip değil → `"Sayıyı yalnızca oda sahibi çeker."`; 3 sn dolmadı → `"Herkes işaretlesin, biraz bekle."`; kilit → `"Biri çinko yapmak üzere, biraz bekle."`; Tombala kazanılmışsa sayı çekmez, `IsFinished = true`; 90 sayı bittiyse `"Tüm sayılar çekildi."`.
  - `mark`: katılımcı değil → `"Bu oyunda kartın yok."`; kartta yok → `"Bu sayı kartında yok."`; çekilmedi → `"Bu sayı henüz çekilmedi."`. `IsFinished` sonrası her işlem `"Oyun bitti."`.

- [ ] **Step 1: Failing tests** (sabit `drawOrder`, `FakeTimeProvider`, elle kurulan kartlar; her test `begin` ile başlar): `Draw_NonHost_Rejected`, `Draw_WithinThreeSeconds_Rejected_ThenAllowed`, `Draw_NeverRepeats_AllNinety`, `Mark_UndrawnOrNotOnCard_Rejected`, `Unmark_RemovesMark`, `LateMark_StillCounts`, `FirstRow_MakesStageOneClaimable_AndLocksDrawFor15s` (14 sn'de kilit mesajı, 15 sn'de serbest, buton hâlâ claimable), `Lock_NotRenewed_ByUnmarkRemark`, `Claim_StageOne_RecordsWinnerWithCard`, `Claim_Twice_RecordsOnce`, `SameInterval_TwoPlayers_BothWin`, `AfterNextDraw_StageClosed_NoButton`, `SkipStages_ClaimsAllSatisfied`, `Tombala_ThenDraw_FinishesGame`, `Draw_AllNumbersDrawn_ReturnsMessage`, `Draw_FollowsCurrentHost`, `Spectator_NotParticipant_NoCards`, `DrawActions_DuringSetup_Rejected`.
- [ ] **Step 2:** Run → FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** `dotnet test api` → PASS.
- [ ] **Step 5: Commit** `feat(api): tombala drawing, marking and wins`

### Task 5: Tombala hub üzerinden uçtan uca

**Files:** Test `TombalaHubTests.cs` (gerekirse `HubClient`'a görünüm çözümleme yardımcısı)

**Interfaces:** Consumes Task 1–4. Yeni üretim kodu beklenmez; kırmızı çıkan test ilgili taskın kodunda düzeltilir (ledger'a ruling).

- [ ] **Step 1: Tests:** `FullRound_ThroughHub` (host Tombala'yı seçip başlatır, iki oyuncu kart alır, host `begin`, çeker — `FakeTimeProvider` 3 sn ilerletilir — oyuncu işaretler, çinko → herkes kazananı görür), `OthersCards_NeverInMyView` (B'nin görünüm JSON'unda A'nın kart sayıları geçmez), `JoinDuringSetup_CanTakeCards`, `LateJoiner_IsSpectator` (çekiliş başladıktan sonra katılan: `Participant == false`, `mark` → `"Bu oyunda kartın yok."`), `Reconnect_MidGame_KeepsCardsAndMarks`, `HostLeaves_NewHostCanDraw`, `SwitchGame_AfterEnd_LobbyHasNoTombalaState` (oyun bitince lobiye dönülür, `Game == null`).
- [ ] **Step 2:** `dotnet test api` → PASS (kırmızıyı düzelt).
- [ ] **Step 3: Commit** `test(api): tombala end to end through the hub`

### Task 6: Web — Tombala kartı ve kart seçimi ekranı

**Files:** Create `web/src/games/tombala/types.ts`, `TicketGrid.tsx`, `TombalaSetup.tsx`, `Tombala.tsx` (+ testler); Modify `pages/Room.tsx`, `pages/Room.test.tsx`

**Interfaces:**
- Produces (TS, sunucu JSON'u camelCase):
  ```ts
  export type Stage = 1 | 2 | 3
  export interface TicketDto { rows: number[][] }
  export interface MarkedTicket extends TicketDto { marked: number[] }
  export interface TombalaDrawState { drawn: number[]; participant: boolean; myCards: MarkedTicket[]; claimable: Stage[]; winners: { stage: Stage; user: UserDto; cardIndex: number; card: MarkedTicket }[]; drawCooldownMs: number; drawBlockedMs: number; tombalaWon: boolean }
  export interface TombalaView { stage: 'setup' | 'drawing'; isHost: boolean; myCards: TicketDto[]; counts: { user: UserDto; cards: number }[]; maxCards: number; drawing: TombalaDrawState | null }
  export const STAGE_NAMES: Record<Stage, string> = { 1: '1. Çinko', 2: '2. Çinko', 3: 'Tombala' }
  ```
  `TicketGrid({ ticket, drawn?, onToggle?, highlightRows? })` — 3×9 ızgara; boş hücre dolgu deseni; `onToggle` verilirse çekilmiş sayılar dokunulabilir `button`, çekilmemişler `disabled`; işaretli hücre masa yeşili pul. Hücre ≥ 36 px, 390 px genişliğe sığar.
  `TombalaSetup({ view })` — büyük "Kart al" (`GameAction('addCard')`; 6'da pasif, "En fazla 6 kart"), her kartın altında "Yenile" / "Çıkar"; kimin kaç kartı var listesi; oda sahibine "Çekilişi başlat" (`begin`), diğerlerine "Oda sahibi çekilişi başlatınca kartlar kilitlenir." Hatalar `useToast`.
  `Tombala({ view, phase })` — `phase === 'finished'` → `TombalaResults`; `stage === 'setup'` → `TombalaSetup`; değilse `TombalaPlay` (Task 7; bu taskta yer tutucu).
- `Room.tsx`: lobi değişmeden kalır (oyuncular, oyun seçimi, davet); Tombala kartındaki "Yakında" kalkar (Tabu'da kalır); oda sahibine seçili oyun için "Oyunu başlat" (`StartGame`, hata → toast). `phase !== 'lobby'` ve `selectedGame === 'tombala'` ise lobi yerine `Tombala` gösterilir (oda kodu ve oyuncular üstte küçük kalır).

- [ ] **Step 1: Failing tests:** `TicketGrid` — 27 hücre, 15 sayı; çekilmemiş sayı `disabled`; çekilmiş sayıya dokununca `onToggle(n)`. `TombalaSetup` — "Kart al" → `invoke('GameAction','addCard', {})`; 6 kartta pasif; "Çıkar" → `('GameAction','removeCard',{index:0})`; "Çekilişi başlat" yalnızca host'ta. `Room` — host lobide Tombala seçili iken "Oyunu başlat" → `invoke('StartGame')`; hata dönerse toast metni; `phase: 'playing'` iken lobi oyun kartları görünmez.
- [ ] **Step 2:** `npm test` → FAIL.
- [ ] **Step 3:** Uygula (DESIGN.md token'ları; kart gerçek tombala kartı görünümünde: krem zemin, mürekkep çizgiler, `piece`).
- [ ] **Step 4:** `npm test`, `npx tsc -b`, `npm run lint` → PASS.
- [ ] **Step 5: Commit** `feat(web): tombala tickets and card selection`

### Task 7: Web — çekiliş ve kazanan ekranı

**Files:** Create `games/tombala/TombalaPlay.tsx`, `TombalaResults.tsx` (+ testler); Modify `games/tombala/Tombala.tsx`

**Interfaces:**
- `TombalaPlay({ view })`:
  - Üstte son çekilen sayı büyük (Fraunces, mustard pul); "Çekilenler (n)" dokununca `Sheet` içinde 1–90 tablosu, çekilenler dolu.
  - Oda sahibine büyük "Sayı çek" (`GameAction('draw')`); `drawCooldownMs`/`drawBlockedMs` > 0 iken pasif ve yerel geri sayımla ("Çinko bekleniyor · 12"); `tombalaWon` ise metin "Sonuçları göster".
  - Kartlarım: `TicketGrid` ile işaretleme (`mark`/`unmark`).
  - `claimable` doluysa ekranın altına sabit, tuğla rengi, tam genişlik buton: `[1]` → "1. Çinko!", `[1,2]` → "1. ve 2. Çinko!", `3` içeriyorsa "Tombala!"; basınca `claim`.
  - Son sayı değişince `navigator.vibrate?.(40)`; yeni kazanan gelince toast ("Ayşe 1. Çinko yaptı!").
  - İzleyici (`participant === false`): "Bu elde kartın yok, izliyorsun." + çekilen sayılar.
  - Oda sahibine küçük "Oyunu bitir" (onay `Sheet`'i) → `EndGame`.
- `TombalaResults({ view })`: her aşama için kazanan(lar): avatar + ad + kazanan kart (`TicketGrid`, `highlightRows` ile tamamlanan sıralar); oda sahibine "Lobiye dön" (`EndGame`), diğerlerine "Oda sahibi lobiye dönünce yeni oyun seçilir."

- [ ] **Step 1: Failing tests:** claim butonu etiketleri (3 durum) ve `invoke('GameAction','claim', {})`; host olmayan "Sayı çek" görmez; `drawBlockedMs: 12000` iken buton pasif ve "12" metni; izleyici metni; sonuç ekranı kazananı ve yalnızca host'ta "Lobiye dön".
- [ ] **Step 2:** `npm test` → FAIL.
- [ ] **Step 3:** Uygula; geri sayım yerel `setInterval`, her yeni görünümde sıfırlanır.
- [ ] **Step 4:** `npm test`, `npx tsc -b`, `npm run lint` → PASS.
- [ ] **Step 5: Commit** `feat(web): tombala drawing and results screens`

### Task 8: Uçtan uca deneme ve yayın

**Files:** yok (yalnızca doğrulama); gerekirse küçük düzeltmeler.

- [ ] **Step 1:** Yerelde API (5080) + Vite (5173) + Postgres (5434); playwright ile 3 telefon (390×844): kayıt, oda, Tombala seç ve başlat, kart al, çekilişi başlat, çek (3 sn), işaretle, 1. Çinko, Tombala, sonuç ekranı, lobiye dön. Her ekran görüntüsüne bak.
- [ ] **Step 2:** `dotnet test api` ve `npm test` tam → PASS.
- [ ] **Step 3:** Kullanıcı onayıyla `main`'e birleştir ve gönder (Render + Vercel otomatik yayınlar); canlıda `/health` ve kısa bir el.
- [ ] **Step 4: Commit** (varsa düzeltmeler) `fix: tombala polish from end-to-end run`
