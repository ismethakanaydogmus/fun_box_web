# Çiz Geçir Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fun Box'a yazı ve çizimle oynanan "kulaktan kulağa" oyunu Çiz Geçir'i (klasik mod) eklemek.

**Architecture:**
- **Sunucu:** `Games/CizGecir` altında bellekte tutulan bir oturum, zinciri, süreleri ve albüm gösterimini yönetir.
  - Çizimler çizgi verisi (JSON) olarak saklanır.
  - Oda durumunda yalnızca çizimlerin kimlikleri bulunur. Çizimin kendisi yeni ve genel bir hub çağrısıyla (`GameAsset`) ayrı alınır. Kimin neyi alabileceğine oturum karar verir.
- **Web:** `games/ciz-gecir` altında saf bir çizim modeli (adımlar, geri al, doldurma) ve tek bir çizim motoru bulunur. Bu motor çizim ekranında, tahmin ekranında ve albümde aynı şekilde kullanılır.

**Tech Stack:** ASP.NET Core 10 + SignalR, xUnit + FakeTimeProvider + Testcontainers; React 19 + Vite + TS + Tailwind v4, vitest + Testing Library; Playwright (yerel deneme).

**Spec:** `docs/superpowers/specs/2026-12-11-ciz-gecir-design.md`

## Global Constraints

- **Kimlik:**
  - Anahtar `ciz-gecir`, lobide ad "Çiz Geçir".
  - Tanıtım: "Yaz, çiz, tahmin et; zincirin sonunda ne çıktığına gül."
  - Rozet `[3, 20]`. En az 3 kişi.
  - Gartic adı, logosu ve mod adları hiçbir yerde geçmez.
- **Süreler (sn):** Yazma / çizim / tanımlama:
  - hızlı 20/45/20
  - normal 40/90/40 (varsayılan)
  - yavaş 80/180/80
  - süresiz: süre yok
  - Süre bittikten sonra gönderim için 3 sn tolerans.
- **Tur sayısı:** tam = N (varsayılan); kısa = `min(N, max(3, ceil(N/2)))`.
- **Adım türü:** 0 → `write`, tek sayılı → `draw`, 2 ve üstü çift sayılı → `describe`. Oyuncu `i` adım `k`'da `(i − k) mod N` numaralı albümde çalışır.
- **Metin:** en çok 80 karakter. Baştaki ve sondaki boşluk silinir, art arda gelen boşluklar teke iner.
- **Tuval ve araçlar:**
  - Tuval 800×800, beyaz.
  - Palet 18 renk: indeks 0 siyah, 1 beyaz. Kalınlıklar `[4, 10, 22, 44]`.
  - Seyreltme: önceki noktaya 2 px'ten yakın noktalar atılır.
- **Çizim sınırları:**
  - En çok 3000 adım, toplam 60.000 nokta, ham JSON 256 KB.
  - Hub'ın alabileceği mesaj sınırı 512 KB'a çıkar.
- **Ortak kodda değişmesine izin verilenler, yalnızca bunlar:**
  - `IGameSession.AssetFor` (varsayılan null)
  - `GameHub.GameAsset`
  - `Program.cs`'de `AddSignalR` ayarı ve kayıt satırı
  - `Room.tsx` / `Room.test.tsx` kayıt satırları
  - Oda yer tutma süresi değişmez.
- **Dil ve araçlar:**
  - Kullanıcıya görünen metinler Türkçedir.
  - Commit mesajları İngilizcedir ve Claude imzası taşımaz.
  - prettier çalıştırılmaz. vitest PowerShell üzerinden çalıştırılır.
  - API testleri için Docker Desktop açık olmalıdır.

## Review Focus

1. **Çizim sızıntısı:** Oyun sırasında herhangi bir oyuncunun `RoomState` JSON'unda `ops` bulunmamalı. `GameAsset` başkasına ait, oyuncuya gelmemiş bir çizimi `null` döndürmeli. → Task 6 `Drawings_NeverLeak`.
2. **Süre dolarken gelen çizim:** Süre bittikten sonraki 3 sn içinde gelen gönderim kaydedilmeli, sonrakiler "Bu adım bitti." almalı. → Task 4 `Submit_InGrace_IsKept` ve `Submit_AfterGrace_Refused`.
3. **Büyük çizim:** 200 KB'lık geçerli bir çizim hub üzerinden kabul edilmeli, bağlantı kopmamalı. → Task 6 `LargeDrawing_Accepted`.
4. **Ardışık boş adımlar:** Sonraki oyuncuya en son dolu adım gelmeli. Tür uyuşmazsa "yeniden" notu çıkmalı. → Task 4 `EmptyDraw_DescriberGetsSentence_Redo`.
5. **Herkes aynı anda kopunca:** Adımlar art arda kapanıp albüme atlanmamalı. → Task 5 `AllDisconnected_DoesNotCascade`.

---

### Task 1: Ortak altyapı: GameAsset ve mesaj sınırı

**Files:**
- Modify:
  - `api/FunBox.Api/Games/IGameModule.cs`
  - `api/FunBox.Api/Realtime/GameHub.cs`
  - `api/FunBox.Api/Program.cs:57`
  - `api/FunBox.Api.Tests/FakeGameModule.cs`
- Test: `api/FunBox.Api.Tests/HubTests.cs`

**Interfaces — Produces:**
- `IGameSession`: `object? AssetFor(Guid userId, string id) => null;`
- `GameHub.GameAsset(string id)` → `Task<object?>`:
  - Odada değilse ya da oturum yoksa `null`.
  - Aksi halde `room.Gate` altında `room.Session.AssetFor(Me, id)`.
  - `id` null ise ya da 64 karakterden uzunsa `null`.
- `AddSignalR(o => o.MaximumReceiveMessageSize = 512 * 1024)`.
- `FakeSession.AssetFor`: `id == "mine"` ise `{ owner = userId }`, değilse null.

- [ ] **Step 1: Failing tests** (HubTests):
  - `GameAsset_AsksTheSession`: "mine" → `owner` çağıranın id'si; "other" → null.
  - `GameAsset_NotInRoom_Null`.
  - `LargeMessage_Accepted`: 300 KB'lık bir metin alanı taşıyan `GameAction("poke", …)` → `"ok"`.
- [ ] **Step 2:** `dotnet test --filter "GameAsset|LargeMessage"` → FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** Tüm `HubTests` → PASS.
- [ ] **Step 5: Commit** `feat(api): generic game asset fetch, larger hub messages`

### Task 2: Fikir havuzu

**Files:**
- Create: `api/FunBox.Api/Games/CizGecir/CizGecirIdeas.cs`
- Test: `api/FunBox.Api.Tests/CizGecirIdeasTests.cs`

**Interfaces — Produces:** `static class CizGecirIdeas { public static readonly string[] All; }`
- Cümleler en az 200, Türkçe, çizilebilir, aileye uygun ve biraz absürt. Örnek: "Penguen sörf yaparken dondurma yiyor."

- [ ] **Step 1: Failing test** `Ideas_AtLeast200_Distinct_Short`:
  - Sayı ≥ 200 ve hepsi tekil.
  - Her biri 1–80 karakter.
  - Normalleştirilmiş hâli kendisine eşit (Task 4'teki `CizGecirText.Clean`; bu testte aynı kural satır içinde yazılır).
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(api): ciz gecir idea pool`

### Task 3: Çizim doğrulama

**Files:**
- Create: `api/FunBox.Api/Games/CizGecir/CizGecirDrawing.cs`
- Test: `api/FunBox.Api.Tests/CizGecirDrawingTests.cs`

**Interfaces — Produces:**
- Biçim: `{"ops":[ … ]}`. Her adım şunlardan biridir:
  - `{"t":"s","c":0..17,"w":0..3,"p":[x,y,x,y,…]}`: `p` en az 2 ve çift sayıda tam sayı, her biri 0..800.
  - `{"t":"f","c":0..17,"x":0..800,"y":0..800}`
  - `{"t":"c"}`
- `static string? CizGecirDrawing.Validate(JsonElement drawing, out string json)`:
  - Geçerliyse null döner. `json`, yalnızca bilinen alanlarla yeniden yazılmış hâlidir.
  - Geçersizse "Çizim okunamadı." ya da "Çizim çok büyük." döner.
  - Bilinmeyen `t` ve fazladan alanlar → okunamadı.
  - Sınırlar Global Constraints'teki gibidir. Boyut, giriş `GetRawText().Length` ile ölçülür.
- Boş `ops` geçerlidir. Boş çizim olarak kabul edilir ve oturum onu boş adım sayar.

- [ ] **Step 1: Failing tests:**
  - `Valid_StrokeFillClear_RoundTrips`.
  - `Rejects_BadColor_OddPoints_OutOfRange_UnknownType` → "Çizim okunamadı.".
  - `Rejects_TooManyOps_TooManyPoints` (3001 adım; 60.002 nokta) → "Çizim çok büyük.".
  - `Rejects_ExtraFields`.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(api): ciz gecir drawing validation`

### Task 4: Oturum: kurulum, zincir, gönderim, süre

**Files:**
- Create:
  - `api/FunBox.Api/Games/CizGecir/CizGecirViews.cs`
  - `CizGecirSession.cs`
  - `CizGecirText.cs`
- Test:
  - `api/FunBox.Api.Tests/CizGecirTable.cs`
  - `CizGecirSessionTests.cs`

**Interfaces:**
- **Consumes:** Task 2 `CizGecirIdeas.All`, Task 3 `CizGecirDrawing.Validate`.
- **Produces:**
  - `record CizPlayer(UserDto User, bool Connected)`
  - `record CizSettings(string Pace, string Length)`:
    - `Pace` ∈ `hizli|normal|yavas|suresiz`, `Length` ∈ `tam|kisa`.
    - `Default = new("normal","tam")`.
  - `static string CizGecirText.Clean(string)`
  - Kurucu:
    ```
    CizGecirSession(Func<Guid> hostId, Func<IReadOnlyList<CizPlayer>> players, TimeProvider time,
        CizSettings? remembered, Action<CizSettings> remember,
        Func<IReadOnlyList<UserDto>, List<UserDto>>? order = null, Func<int,int>? random = null)
    ```
    - `order` varsayılanı `RandomNumberGenerator` ile karıştırmadır.
    - `random(n)` 0..n−1 verir. Fikir seçmek ve boş ilk cümlenin yerine öneri koymak için kullanılır.
  - **Aşamalar:** `setup → playing → album → finished`.
  - **Eylemler:**

    | Eylem | Yük | Kim / ne zaman |
    |---|---|---|
    | `settings` | `{pace, length}` | oda sahibi, setup |
    | `begin` | `{}` | oda sahibi, setup; en az 3 bağlı kişi |
    | `submit` | `{step, text}` ya da `{step, drawing}` | oyuncu, playing; adım türüne uygun alan |
    | `edit` | `{step}` | oyuncu; "hazır" işaretini kaldırır, gönderim yedek kalır |
    | `idea` | `{step}` | oyuncu, yalnız `write` adımında; `Task.Idea`'yı yeniler |
    | `endStep` | `{step}` | oda sahibi, playing: süre bitişini şimdiye çeker |
    | `next` | `{album, revealed}` | oda sahibi, album (Task 5) |

  - **Görünüm** (`CizGecirViews.cs`):
    - `CizView(string GameId, string Stage, bool IsHost, bool IsPlayer, CizSettings Settings, List<UserDto> Players, List<UserDto> Candidates, int Step, int Steps, string? Kind, int? RemainingMs, MyTask? Task, List<Guid> Done, ShowView? Show, List<AlbumView>? Albums)`
    - `MyTask(string Kind, EntryView? Prompt, bool Redo, bool PromptSkipped, bool Submitted, string? Text, string? DrawingId, string? Idea)`
      - `Prompt`, sana gelen en son dolu adımdır.
      - `PromptSkipped`: bir önceki adım boşsa true → "Önceki adım boş kaldı".
      - `Redo`: Prompt'un türü adım türüne uymuyorsa true.
      - `Text` / `DrawingId`, oyuncunun bu adımdaki son gönderimidir (Düzenle için).
    - `EntryView(Guid Author, string Kind, string? Text, string? DrawingId, bool Empty, bool Suggested)`
    - `ShowView` ve `AlbumView`: Task 5.
  - **Görünüm kuralları:**
    - `Candidates` yalnız setup'ta doludur (bağlı herkes).
    - `Players` oyun sırasıdır.
    - `RemainingMs` yalnız `playing` aşamasında ve süreli modda doludur; tolerans sırasında 0'dır.
    - `Task` yalnız oyuncuda ve `playing` aşamasında doludur.
  - **Kimlikler:** `GameId` oturum başına rastgele 8 hex karakterdir. Çizim kimliği `"d" + sayaç`. Yeni gönderim yeni kimlik alır, eskisi silinir.
  - **Hata metinleri (birebir):**
    - "Bunu yalnızca oda sahibi yapabilir."
    - "Geçersiz ayar."
    - "En az 3 kişi gerekli."
    - "Oyun başladı."
    - "Oyun başlamadı."
    - "Bu oyunda oynamıyorsun."
    - "Bu adım bitti."
    - "Bir şey yaz."
    - "En fazla 80 karakter."
    - "Bu adımda çizim yapılır."
    - "Bu adımda yazı yazılır."
    - "Çizim okunamadı."
    - "Çizim çok büyük."
    - "Zaten açıldı."
    - "Oyun bitti."
  - **Adımın kapanışı:**
    - Her oyuncunun gönderimi o albüme eklenir. Gönderimi yoksa boş adım eklenir. Boş metin ya da boş `ops` da boş sayılır.
    - Adım 0'da boş kalan yerine `random` ile bir fikir konur ve `Suggested=true` olur.
    - Son adımdan sonra aşama `album` olur.
  - **Erken bitiş:** Odada olan her oyuncu `Done` ya da bağlı değilse, ve en az bir bağlı oyuncu `Done` ise adım kapanır.
  - **Tick:** `now ≥ deadline + 3 sn` ise adım kapanır ve `true` döner.
  - **Süresiz modda** `deadline` null'dır; `endStep` onu şimdiye çeker.
- **Test masası (`CizGecirTable`):**
  - Ev sahibi ve `p1..pN` oyuncularını kurar. `order` kimliği değiştirmez (sıra: host, p1, p2…). `random = n => 0`.
  - Yardımcılar: `Begin(settings?)`, `Write(u, text)`, `Draw(u, opsCount=1)`, `Edit(u)`, `TimeUp()` (o adımın süresi + 3 sn ilerletir ve `Tick` çağırır), `V`, `View(u)`.

- [ ] **Step 1: Failing tests** (`CizGecirSessionTests`):

  **Kurulum**
  - `Settings_HostOnly_Remembered`: `{yavas,kisa}` saklanır; geçersiz değer → "Geçersiz ayar."; oyuncu → oda sahibi metni.
  - `Begin_NeedsThree`: 2 bağlı → "En az 3 kişi gerekli."
  - `Begin_FixesPlayers_LateJoinerSpectates`: sonradan eklenen için `IsPlayer=false`, `Task=null`.
  - `Steps_FullAndShort`: 3 kişide kısa → 3; 7 kişide kısa → 4; 7 kişide tam → 7.

  **Zincir**
  - `Chain_RotatesAlbums`: 4 kişi, 4 adım tamamlanır. Albüm a'daki yazarlar sırasıyla `order[a], order[a+1], order[a+2], order[a+3]` (mod 4). Kimse aynı albümde iki kez yok.
  - `Kinds_WriteDrawDescribe`: adım 0 `write`, 1 `draw`, 2 `describe`, 3 `draw`.
  - `Prompt_IsPreviousEntry`: adım 1'de p1'in `Prompt.Text`'i host'un yazdığıdır.

  **Gönderim**
  - `Submit_Text_CleanedAndLimited`: `"  a   b "` → `"a b"`; 81 karakter → "En fazla 80 karakter."; yalnız boşluk → "Bir şey yaz."
  - `Submit_WrongKind_Refused`: yazma adımında çizim → "Bu adımda yazı yazılır."; tersi → "Bu adımda çizim yapılır."
  - `Submit_StaleStep_Refused` → "Bu adım bitti."
  - `Edit_ClearsDone_KeepsSubmission`: edit sonrası `Done` içinde değil. Süre dolunca eski gönderim kaydedilir.
  - `AllDone_EndsEarly`: dördüncü gönderimde `Step` 1 olur.
  - `Editing_PreventsEarlyEnd`: biri edit'teyken diğer herkes bitirince adım sürer.

  **Süre**
  - `Durations_PerPace`: normal/draw → `RemainingMs` 90000; hızlı/write → 20000.
  - `Submit_InGrace_IsKept`: süre + 2 sn'de gönderilen kabul edilir ve kaydedilir.
  - `Submit_AfterGrace_Refused`: süre + 3 sn'de Tick adımı kapatır; sonraki gönderim → "Bu adım bitti."
  - `Untimed_NoDeadline_EndStepClosesAfterGrace`: `RemainingMs` null. `endStep` sonrası `RemainingMs` 0. 3 sn sonra Tick adımı kapatır.

  **Boş adımlar**
  - `EmptyFirst_GetsSuggestion`: gönderim yapmayan için `Suggested=true` ve metin `CizGecirIdeas.All[0]`.
  - `EmptyDraw_DescriberGetsSentence_Redo`: adım 1'de boş çizim. Adım 2'de o albümün tanımlayıcısında `Prompt.Kind=="text"`, `Redo=true`, `PromptSkipped=true`.
  - `Idea_OnlyInWriteStep`: `idea` adım 0'da `Task.Idea`'yı doldurur; adım 1'de "Bu adımda çizim yapılır."
- [ ] **Step 2:** `dotnet test --filter CizGecirSessionTests` → FAIL (derlenmez).
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(api): ciz gecir session chain and timing`

### Task 5: Oturum: ayrılanlar, albüm, bitiş, çizim izni; modül kaydı

**Files:**
- Modify: `CizGecirSession.cs`, `CizGecirViews.cs`, `api/FunBox.Api/Program.cs`
- Create: `api/FunBox.Api/Games/CizGecir/CizGecirModule.cs`
- Test: `CizGecirSessionTests.cs`

**Interfaces — Produces:**
- `CizGecirModule(TimeProvider)`: `Key "ciz-gecir"`. Oyuncular ve ayarlar `room.GameMemory` üzerinden gelir, SonKartModule gibi.
- `ShowView(int Album, int Albums, Guid Owner, int Revealed, int Total, List<EntryView> Entries)`:
  - `Entries`, ilk `Revealed` adımdır.
  - Gösterim `Album=0, Revealed=1` ile başlar.
- `AlbumView(Guid Owner, List<EntryView> Entries)`: yalnız `finished` aşamasında, hepsi.
- **`next {album, revealed}`:**
  - Değerler mevcut durumla eşleşmezse → "Zaten açıldı."
  - Albümde açılacak adım kaldıysa `Revealed++`.
  - Kalmadıysa sonraki albüme geçilir (`Revealed=1`).
  - Son albüm de bittiyse aşama `finished` olur.
- **`AssetFor(user, id)`:**
  - Döndürdüğü: `JsonElement` (çizimin `{"ops":[…]}` hâli).
  - Alınabilenler:
    - yazarı kullanıcının kendisi olan çizim;
    - `playing` aşamasında kullanıcının o anki `Task.Prompt.DrawingId`'si;
    - `album` aşamasında açılmış adımlar;
    - `finished` aşamasında albümlerdeki her çizim.
  - Diğer her şey null döner.
- **Ayrılanlar:**
  - `HandleAsync` ve `Tick` başında oyuncu listesiyle eşitlenir. Odada olmayan oyuncu bekletmez.
  - Adım kapanınca gönderimi yoksa adımı boş sayılır.
  - Odaya geri dönen, aynı kimlikle o anki adımdan devam eder.
- **İki kişiden az:** Oyuncu sırasından odada kalan 2'den azsa, kalan bütün adımlar boş eklenir ve aşama `album` olur.

- [ ] **Step 1: Failing tests:**
  - `Leaver_NotWaitedFor_StepsEmpty`: 4 kişiden biri çıkınca diğer üçü bitirir ve adım kapanır. Çıkanın adımı `Empty`.
  - `Rejoiner_ContinuesFromCurrentStep`.
  - `Disconnected_StillWaited_UntilTime`: kopuk oyuncu erken bitişi engellemez, adımı süre dolunca kapanır.
  - `AllDisconnected_DoesNotCascade`: 3 kişi de kopuk; 10 Tick'te (süre dolmadan) adım değişmez.
  - `BelowTwo_JumpsToAlbum`: 3 kişiden ikisi çıkar → `Stage=="album"`. Albüm uzunlukları `Steps`'e eşit.
  - `Album_RevealOrder_HostOnly`: 3 kişi, 3 adım. Toplam `next` sayısı 3×3 − 1 = 8 olunca `finished`. Eski `{album, revealed}` → "Zaten açıldı." Oyuncu → oda sahibi metni.
  - `Asset_Permissions`:
    - Adım 1'de p1, host'un çizimini alamaz.
    - Adım 2'de p2, p1'in çizimini (kendisine gelen) alabilir; host'unkini alamaz.
    - Yazar kendi çizimini her zaman alabilir.
    - Albümde açılmamış çizim null; açılınca gelir.
    - `finished` aşamasında izleyici hepsini alabilir.
  - `Finished_ListsAllAlbums`.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula ve `Program.cs`'e `AddSingleton<IGameModule, CizGecirModule>()` ekle. **Step 4:** Tüm `CizGecir*` testleri → PASS.
- [ ] **Step 5: Commit** `feat(api): ciz gecir leavers, album, assets`

### Task 6: Hub testi

**Files:**
- Create: `api/FunBox.Api.Tests/CizGecirHubTests.cs` (SonKartHubTests düzeninde)

- [ ] **Step 1:**
  - `Drawings_NeverLeak`: 3 kullanıcı oyunu başlatır, herkes yazar, herkes çizer.
    - Bütün alınan `RoomState`'lerin ham JSON'unda `"ops"` geçmez.
    - Adım 2'de her oyuncunun `GameAsset`'i kendi `Prompt.DrawingId`'si için dolu, diğer iki çizim için null döner.
  - `LargeDrawing_Accepted`: yaklaşık 200 KB'lık geçerli bir çizim (2900 çizgi) → `"ok"`, ve `GameAsset` ile geri okunur.
- [ ] **Step 2:** `dotnet test --filter CizGecirHubTests` → PASS (Docker açık). Testi doğrulamak için `AssetFor`'daki izin kontrolünü geçici olarak kaldırıp testin kırmızıya döndüğünü gör, sonra geri al.
- [ ] **Step 3:** Tüm API testleri → PASS.
- [ ] **Step 4: Commit** `test(api): ciz gecir hub leak and size`

### Task 7: Web: türler, çizim modeli, çizim motoru

**Files:**
- Create in `web/src/games/ciz-gecir/`:
  - `types.ts`
  - `fixtures.ts`
  - `drawing.ts`
  - `render.ts`
  - Testler: `drawing.test.ts`, `render.test.ts`

**Interfaces — Produces:**
- `types.ts`: sunucu görünümlerinin camelCase karşılıkları: `CizView`, `MyTask`, `EntryView`, `ShowView`, `AlbumView`, `CizSettings`. Ayrıca `Op = {t:'s';c:number;w:number;p:number[]} | {t:'f';c:number;x:number;y:number} | {t:'c'}` ve `Drawing = {ops: Op[]}`.
- `drawing.ts`:
  - `PALETTE: string[18]`: indeks 0 `#1f1a17` (mürekkep), 1 `#ffffff`. Diğerleri kurucunun seçimi; sitenin renklerini içerir.
  - `WIDTHS = [4,10,22,44]`, `SIZE = 800`.
  - `simplify(points: number[], min = 2): number[]`: ilk ve son nokta her zaman kalır.
  - `type Pad = {ops: Op[]; undone: Op[]}`.
  - `padReducer(pad, a: {type:'add';op}|{type:'undo'}|{type:'redo'}|{type:'clear'}): Pad`: `add` ve `clear` sonrası `undone` boşalır. `clear`, `{t:'c'}` adımı ekler.
  - `isBlank(ops): boolean`: son `clear`'dan sonra hiç adım yoksa true.
  - `pointCount(ops)`.
- `render.ts`:
  - `renderOps(ctx: CanvasRenderingContext2D, ops: Op[], progress = 1)`:
    - Önce beyaz zemin.
    - `progress` (0..1) toplam nokta sayısına göre kesilir: yarıda kalan çizgi kısmi çizilir, doldurma kendi sırası gelince olur.
    - Çizgiler `lineCap/lineJoin='round'`. Tek nokta, daire olarak çizilir.
  - `floodFill(img: {data: Uint8ClampedArray; width:number; height:number}, x:number, y:number, rgba:[number,number,number,number], tolerance = 48)`:
    - Satır taramalı doldurma.
    - Doldurulan alan 1 px genişletilir (kenar yumuşatmasındaki boşluk kalmasın diye).
    - Hedef renk zaten doldurma rengiyse hiçbir şey yapılmaz.

- [ ] **Step 1: Failing tests:**
  - `simplify drops points closer than 2px and keeps the ends`.
  - `undo/redo/clear`: add, add, undo → 1 adım, `undone` 1. redo → 2. add sonrası `undone` boş. clear → `isBlank` true; undo → false.
  - `floodFill fills a closed box and stops at its border`: 20×20 görüntü, 1 px siyah kare çerçeve, içi doldurulur, dışı değişmez.
  - `floodFill grows one pixel into the anti-aliased edge`: çerçeve yanında gri piksel varsa o da boyanır.
  - `floodFill on same color is a no-op`.
- [ ] **Step 2:** `npx vitest run src/games/ciz-gecir` → FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): ciz gecir drawing model and renderer`

### Task 8: Web: tuval bileşenleri

**Files:**
- Create in `web/src/games/ciz-gecir/`:
  - `useAsset.ts`
  - `DrawingView.tsx`
  - `DrawPad.tsx`
  - `Toolbar.tsx`
  - `saveImage.ts`
  - Testler: `Toolbar.test.tsx`, `DrawingView.test.tsx`

**Interfaces — Produces:**
- `useAsset(id: string | null): Drawing | null | 'missing'`:
  - `invoke('GameAsset', id)` çağırır.
  - Modül düzeyinde `Map` ile önbelleğe alır.
  - Sunucu null döndürürse `'missing'` olur.
- `<DrawingView id replay? label />`:
  - Kare bir `<canvas role="img" aria-label={label}>`, 800×800 ölçeklenmiş.
  - `replay` ise `requestAnimationFrame` ile en çok 3 sn'de `progress` 0→1 ilerler.
  - `prefers-reduced-motion` ise doğrudan 1.
  - Yüklenirken iskelet; `'missing'` için "Çizim yüklenemedi".
- `<DrawPad pad dispatch tool color width />`:
  - `touch-action:none`, pointer olayları. Mantıksal koordinat = (offset / clientWidth) × 800, yuvarlanmış.
  - Çizgi `pointerup` anında `simplify` ile eklenir; çizilirken canlı önizleme gösterilir.
  - İkinci `pointerdown` aktif çizgiyi iptal eder.
  - Kova, `pointerdown` anında görüntüden `floodFill` yapmaz; `{t:'f'}` adımı ekler. Görüntü her değişimde `renderOps` ile baştan çizilir.
- `<Toolbar …/>`:
  - Düğmeler (etiketleri birebir): "Kalem", "Silgi", "Kova" (`aria-pressed`); "Renk" (paleti açar; renkler "Renk 1".."Renk 18" ve seçili olan `aria-pressed`); kalınlıklar "İnce", "Orta", "Kalın", "Çok kalın"; "Geri al", "Yinele", "Temizle".
  - "Temizle" onay ister: "Çizim silinsin mi?", "Sil" / "Vazgeç".
  - Geri al ve yinele, yapılacak bir şey yoksa `disabled`.
- `saveImage(ops, name)`: 800×800 canvas → PNG blob. `navigator.canShare?.({files})` ise paylaşma menüsü, değilse `<a download>`.

- [ ] **Step 1: Failing tests** (canvas jsdom'da yok; `HTMLCanvasElement.prototype.getContext` stub'lanır):
  - `Toolbar`: araç seçimi `aria-pressed`; "Temizle" → onay → "Sil" ile `clear` dispatch edilir; boş pad'de "Geri al" disabled.
  - `DrawingView`: `invoke` `GameAsset` ile id'yi bir kez çağırır (iki örnekte de tek çağrı, önbellek); null → "Çizim yüklenemedi".
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): ciz gecir canvas, toolbar, asset fetch`

### Task 9: Web: kurulum ve adım ekranları

**Files:**
- Create in `web/src/games/ciz-gecir/`:
  - `useScreenColumn.ts` (son-kart'tan kopya)
  - `CizSetup.tsx`
  - `StepTimer.tsx`
  - `WriteStep.tsx`
  - `DrawStep.tsx`
  - `WaitStep.tsx`
  - `draft.ts`
  - `useSubmit.ts`
  - Testler

**Interfaces — Produces:**
- `CizSetup`:
  - Oda sahibi "Süre" (Hızlı/Normal/Yavaş/Süresiz) ve "Tur" (Tam/Kısa) seçer.
  - Kural satırı birebir: "Bir cümle yaz, sana gelen cümleyi çiz, sana gelen çizimi tahmin et. Sonunda tüm zincirleri birlikte izleyin."
  - "Başlat" (aday < 3 ise disabled + "En az 3 kişi gerekli").
  - Diğerleri "Oda sahibi ayarları seçiyor."
- `StepTimer`:
  - `role="timer"` ve "Adım k/K".
  - Kalan süre çubuğu (`useCountdown`); son 10 sn uyarı rengi.
  - Süresiz modda yalnız "Süresiz"; oda sahibinde "Turu bitir" (`endStep`).
- `draft.ts`: `loadDraft<T>(key)` / `saveDraft(key, value)`. `sessionStorage` anahtarı `ciz:{gameId}:{step}`.
- `useSubmit(view)`:
  - Gönderir ve tekrar göndermeyi engeller.
  - Kalan süre 0'a indiğinde `Submitted` değilse ve taslak boş değilse eldekini bir kez gönderir.
- `WriteStep`:
  - `kind==='write'`: başlık "Bir cümle yaz". "Fikir ver" düğmesi `idea` gönderir; gelen `Task.Idea` kutuya yazılır.
  - `kind==='describe'`: başlık "Bu çizim ne?" ve `DrawingView`.
  - `Redo` için not: "Bu cümleyi kendi sözlerinle yeniden yaz". `PromptSkipped` için not: "Önceki adım boş kaldı".
  - `maxLength=80`, sayaç "12/80", "Bitti".
- `DrawStep`:
  - Üstte "Çiz:" ve cümle. `Redo` ise `DrawingView` ve "Bu çizimi kendi elinle yeniden çiz".
  - Ortada `DrawPad`, altta `Toolbar`, "Bitti".
  - Pad durumu taslakta saklanır.
- `WaitStep`: "Bitti! Diğerleri bekleniyor", "5/8 hazır", hazır olanların avatarları, "Düzenle" (`edit`).
- Yeni adımda `navigator.vibrate?.(80)`.

- [ ] **Step 1: Failing tests:**
  - `CizSetup`: oda sahibi "Yavaş" seçince `settings {pace:'yavas', length:'tam'}` gider; 2 adayda "Başlat" disabled.
  - `WriteStep`: 81. karakter girilemez; "Bitti" → `submit {step, text}`; describe'da `DrawingView` etiketi "Tahmin edilecek çizim"; `PromptSkipped` notu görünür.
  - `useSubmit`: süre 0 olunca taslak bir kez gönderilir; `Submitted` iken gönderilmez.
  - `WaitStep`: "2/3 hazır"; "Düzenle" → `edit {step}`.
  - `draft`: yeniden yüklemede metin geri gelir.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** PASS.
- [ ] **Step 5: Commit** `feat(web): ciz gecir setup and step screens`

### Task 10: Web: albüm, bitiş, oyun kökü, lobi kaydı

**Files:**
- Create in `web/src/games/ciz-gecir/`:
  - `AlbumShow.tsx`
  - `CizFinished.tsx`
  - `CizGecir.tsx`
  - Testler
- Modify: `web/src/pages/Room.tsx`, `Room.test.tsx`

**Interfaces — Produces:**
- `AlbumShow`:
  - Başlık "{ad}'in albümü (2/6)". Türkçe iyelik ekini son-kart'taki `turkish.ts` gibi kendi kopyasıyla üret: `ayse'nin`, `can'ın`.
  - Adımlar bir liste. Her adımda avatar ve ad bulunur. Yazı konuşma balonu gibi, çizim `DrawingView replay`.
  - `(öneri)` etiketi, boş adımda "Boş kaldı" yazar.
  - Yeni adıma `scrollIntoView({behavior: reduced ? 'auto' : 'smooth'})`.
  - Oda sahibinde "Sonraki" / "Sonraki albüm" / "Gösterimi bitir" (`next {album, revealed}`). Diğerlerinde "Oda sahibi albümü açıyor."
- `CizFinished`:
  - Albüm seçici: avatar şeridi, "Albümler" listesi.
  - Seçili albüm baştan sona, `replay` yok.
  - Her çizimde "Resmi kaydet".
  - Oda sahibinde "Lobiye dön" (`EndGame`); diğerlerinde "Oda sahibi lobiye dönünce yeni oyun seçilir."
- `CizGecir({room})`:
  - Aşamaya göre ekranı seçer.
  - `playing` aşamasında `IsPlayer=false` → "Oyun sürüyor, albüm gösteriminde sen de izleyeceksin."
  - `playing` aşamasında `useWakeLock(true)`.
- `Room.tsx`:
  - `GAMES`'e `{ key: 'ciz-gecir', name: 'Çiz Geçir', players: [3, 20], blurb: 'Yaz, çiz, tahmin et; zincirin sonunda ne çıktığına gül.', ready: true }`.
  - `GAME_SCREENS`'e `'ciz-gecir'`.

- [ ] **Step 1: Failing tests:**
  - `AlbumShow`: başlık "ayse'nin albümü (1/3)"; oda sahibi "Sonraki" → `next {album:0, revealed:1}`; son adımda "Sonraki albüm"; son albümün son adımında "Gösterimi bitir".
  - `CizFinished`: albüm değiştirme; "Lobiye dön" → `EndGame`.
  - `CizGecir`: izleyici metni; aşama → ekran.
  - `Room.test`: rozet listesinde "3–20 kişi" Çiz Geçir kartında.
- [ ] **Step 2:** FAIL. **Step 3:** Uygula. **Step 4:** Bütün web: `npx vitest run`, `npx tsc -b`, `npm run lint`, `npm run build` → temiz.
- [ ] **Step 5: Commit** `feat(web): ciz gecir album, finish, lobby entry`

### Task 11: Uçtan uca deneme (commit yok)

- [ ] **Step 1:** Yerel DB, API ve Vite'ı başlat. Playwright ile 4 kullanıcı (390×844):
  - Kayıt olur, aynı odaya girer. Oda sahibi Çiz Geçir'i seçer, "Hızlı" ve "Tam" ile başlatır.
  - Her oyuncu yazar. Çizimde fareyle 3–4 çizgi çizer, kova ile bir alanı doldurur.
  - Bir oyuncu hiçbir şey yapmaz; süreyle oto-gönderim ve boş adım yolu denenir.
  - Tahmin edilir. Albüm baştan sona açılır, bitiş ekranında "Resmi kaydet" görülür.
- [ ] **Step 2:** Her ekranın ekran görüntüsüne bak:
  - Tuval kare ve tam görünür. Sayfa kaymaz.
  - Araç çubuğu tek elle erişilebilir.
  - Konsolda hata yok.
- [ ] **Step 3:** Bulunan her sorun için ilgili task'ın testine bir kırmızı test ekle ve düzelt.
