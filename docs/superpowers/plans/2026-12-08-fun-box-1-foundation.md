# Fun Box — Plan 1: Temel (Hesaplar, Profil, Arkadaşlar, Odalar, Dağıtım) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Kullanıcıların kayıt olup giriş yaptığı, profil fotoğrafını yönettiği, arkadaş eklediği, 8 haneli kodla oda açıp katıldığı, arkadaşlarını davet ettiği ve oda sahibinin oyun seçtiği (henüz oyunsuz) lobiye sahip, Vercel + Render + Supabase'e dağıtılabilir bir Fun Box iskeleti.

**Architecture:** `api/` ASP.NET Core (.NET 10) minimal API + SignalR hub; odalar bellekte (`RoomManager`), kalıcı veri EF Core ile Supabase Postgres'te, profil fotoğrafları Supabase Storage'da. `web/` React + Vite + TS + Tailwind SPA; REST için fetch istemcisi, anlık iletişim için tek bir SignalR bağlantısı. Oyunlar `IGameModule` arayüzüyle odaya takılır (Plan 2: Tombala, Plan 3: Tabu).

**Tech Stack:** .NET 10, ASP.NET Core minimal API, SignalR, EF Core 10 + Npgsql, xUnit, Testcontainers.PostgreSql, Microsoft.Extensions.TimeProvider.Testing; React 19, Vite, TypeScript, Tailwind CSS v4, react-router, @microsoft/signalr, Vitest + Testing Library; Docker (Render), Vercel.

**Spec:** `docs/superpowers/specs/2026-12-08-fun-box-design.md` (§3, §5–§9, §12–§13 bu planda; §10 Tabu ve §11 Tombala sonraki planlarda)

## Global Constraints

- Arayüz metinleri yalnızca **Türkçe**; mobil öncelikli (telefon dikey birincil).
- Kullanıcı adı: 3–20 karakter, `[a-zA-ZçğıöşüÇĞİÖŞÜ0-9_]`; **tr-TR kültürüyle küçük harfe normalize edilerek** benzersiz; görünen hâl olduğu gibi saklanır.
- Şifre en az 6 karakter; `PasswordHasher<User>` ile hash.
- Kullanıcı etiketi (`Tag`): 1000–9999 rastgele, benzersiz; gösterim `ad#1234`.
- JWT ömrü 30 gün; SignalR token'ı `access_token` query parametresiyle alır.
- Auth uç noktalarında IP başına 10 istek/dk sabit pencere hız sınırı.
- Oda kodu: 10000000–99999999, aktif odalarla çakışmaz; oda kapasitesi 20.
- Kopan oyuncunun yeri 2 dk tutulur; boş oda 5 dk sonra kapanır; sahip ayrılınca sahiplik en erken katılan bağlı oyuncuya geçer.
- Hesap başına tek bağlantı/tek oda; yeni bağlantı eskisini `Replaced` mesajıyla düşürür.
- Davet yalnızca arkadaşa, 2 dk geçerli; odadaki herkes davet edebilir.
- Profil fotoğrafı: istemcide 256×256 WebP; sunucu ≤ 300 KB ve WebP imzası kontrolü. Hazır avatar anahtarları `a01`–`a24`.
- Rastgelelik gereken her yerde `System.Security.Cryptography.RandomNumberGenerator`.
- Zamana bağlı tüm mantık `TimeProvider` üzerinden (testte `FakeTimeProvider`).
- Görsel dil: spec §12 "B · Oyun Masası" — krem kâğıt zemin, koyu kahve mürekkep, tuğla kırmızısı `#b8432f`, masa yeşili `#1f5c45`, ofset sert gölge; başlık Fraunces, gövde Inter.
- CORS yalnızca `Cors__Origins` ortam değişkenindeki kökenler.

## Review Focus

1. **Türkçe büyük/küçük harf çakışması:** "İlker", "ilker", "ILKER" → ilk ikisi aynı ad sayılır, "ILKER" (tr-TR'de "ılker") ayrıdır; kullanıcı beklentisi "İlker" ile "ilker"in çakışması. → Task 2 testi `Register_TurkishCaseVariants_Conflict`.
2. **Eşzamanlı aynı ad kaydı:** iki istek aynı anda gelirse biri 409 almalı, 500 değil (unique index ihlali yakalanır). → Task 2 testi `Register_ConcurrentSameName_OneSucceedsOneConflicts`.
3. **Yeniden bağlanma ve ikinci cihaz:** 2 dk içinde dönen oyuncu yerini ve sahipliğini korur; ikinci cihazdan giriş ilkini `Replaced` ile düşürür ama oyuncuyu odadan çıkarmaz. → Task 5 `Reconnect_WithinHold_KeepsSeatAndHost`, Task 6 `SecondConnection_ReplacesFirst_KeepsSeat`.
4. **Ters yönlü bekleyen istek:** A→B isteği beklerken B, A'ya istek atarsa ikisi doğrudan arkadaş olur; kendine istek ve arkadaşa tekrar istek reddedilir. → Task 4 testleri.
5. **Hatalı yükleme:** WebP olmayan ya da 300 KB üstü dosya 400 döner, eski foto silinmez. → Task 3 `UploadAvatar_InvalidFile_Returns400_KeepsOld`.

---

## Dosya Yapısı

```
.gitignore                      (.superpowers/, bin/, obj/, node_modules/, .env*)
DESIGN.md                       tema token'ları (Task 7)
render.yaml, docs/deploy.md     (Task 10)
api/
  FunBox.sln
  Dockerfile
  FunBox.Api/
    Program.cs                  servis kaydı + uç nokta eşleme
    Data/AppDbContext.cs, Data/User.cs, Data/FriendRequest.cs, Data/Friendship.cs, Migrations/
    Auth/UsernameRules.cs, Auth/TagGenerator.cs, Auth/TokenService.cs, Auth/AuthEndpoints.cs
    Profile/AvatarStorage.cs (IAvatarStorage + SupabaseAvatarStorage), Profile/ProfileEndpoints.cs
    Friends/FriendService.cs, Friends/FriendEndpoints.cs
    Rooms/Room.cs, Rooms/RoomManager.cs, Rooms/RoomCleanupService.cs, Rooms/RoomEndpoints.cs
    Games/IGameModule.cs
    Realtime/GameHub.cs, Realtime/PresenceTracker.cs, Realtime/RoomBroadcaster.cs
    Common/Dtos.cs              tüm REST/hub DTO kayıtları
  FunBox.Api.Tests/
    ApiFactory.cs               WebApplicationFactory + Testcontainers Postgres + FakeTimeProvider + FakeAvatarStorage
    *Tests.cs
web/
  index.html, vite.config.ts, vercel.json
  src/main.tsx, src/App.tsx (router)
  src/lib/api.ts, src/lib/auth.tsx, src/lib/realtime.tsx, src/lib/image.ts
  src/ui/ (Button, Card, Input, Avatar, Toast, ServerWaking)
  src/assets/avatars/a01.svg … a24.svg, src/assets/avatars/index.ts
  src/pages/ (Login, Register, Home, Profile, Friends, Room)
```

## Paylaşılan DTO'lar (`api/FunBox.Api/Common/Dtos.cs`, web'de `src/lib/types.ts` aynası)

```csharp
public record AvatarDto(string Kind, string? Value);          // Kind: "none" | "preset" | "upload"
public record UserDto(Guid Id, string Username, int Tag, AvatarDto Avatar);
public record AuthResponse(string Token, UserDto User);
public record FriendDto(UserDto User, string Status);          // Status: "offline" | "online" | "inRoom"
public record FriendRequestDto(Guid Id, UserDto From, UserDto To, DateTimeOffset CreatedAt);
public record FriendsResponse(List<FriendDto> Friends, List<FriendRequestDto> Incoming, List<FriendRequestDto> Outgoing);
public record PlayerView(UserDto User, bool Connected, bool IsHost);
public record RoomView(string Code, List<PlayerView> Players, string? SelectedGame, string Phase, object? Game); // Phase: "lobby" | "playing"
public record InviteDto(Guid Id, UserDto From, string RoomCode, DateTimeOffset ExpiresAt);
```

---

### Task 1: Repo, backend iskeleti, sağlık kontrolü ve test düzeneği

**Files:**
- Create: `.gitignore`, `api/FunBox.sln`, `api/FunBox.Api/FunBox.Api.csproj`, `api/FunBox.Api/Program.cs`, `api/FunBox.Api/Data/AppDbContext.cs`, `api/FunBox.Api.Tests/FunBox.Api.Tests.csproj`, `api/FunBox.Api.Tests/ApiFactory.cs`, `api/FunBox.Api.Tests/HealthTests.cs`, `api/.config/dotnet-tools.json` (dotnet-ef)

**Interfaces:**
- Produces: `ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime` — Postgres container başlatır, `ConnectionStrings__Default`'u ezer, `FakeTimeProvider Time` ve `FakeAvatarStorage Avatars` özelliklerini sunar, `HttpClient CreateAuthedClient(string token)` ve `Task<AuthResponse> RegisterAsync(string username, string password = "secret1")` yardımcıları (Task 2'de doldurulur). `public partial class Program {}`.
- Produces: `GET /health` → 200 `{"status":"ok"}` (DB'ye `SELECT 1`), DB erişilemezse 503.

- [ ] **Step 1:** `git init`, `.gitignore` yaz; `dotnet new sln`, `dotnet new web -n FunBox.Api`, `dotnet new xunit -n FunBox.Api.Tests`; paketler: Npgsql.EntityFrameworkCore.PostgreSQL, Microsoft.AspNetCore.Authentication.JwtBearer, Microsoft.AspNetCore.Identity (PasswordHasher için `Microsoft.Extensions.Identity.Core`); testte Microsoft.AspNetCore.Mvc.Testing, Testcontainers.PostgreSql, Microsoft.Extensions.TimeProvider.Testing, Microsoft.AspNetCore.SignalR.Client.
- [ ] **Step 2: Failing test** `HealthTests.Health_ReturnsOk_WhenDbReachable`: `GET /health` → `200`, gövde `status == "ok"`.
- [ ] **Step 3:** `dotnet test` → FAIL (404).
- [ ] **Step 4:** `AppDbContext` (boş), `Program.cs`'te `AddDbContext` (`ConnectionStrings:Default`), `TimeProvider.System` singleton, `/health` uç noktası. Başlangıçta `db.Database.MigrateAsync()` (testte de çalışır).
- [ ] **Step 5:** `dotnet test` → PASS.
- [ ] **Step 6:** Commit `chore: scaffold api with health check and test harness`.

---

### Task 2: Kullanıcılar, kayıt/giriş, JWT, hız sınırı

**Files:**
- Create: `Data/User.cs`, `Auth/UsernameRules.cs`, `Auth/TagGenerator.cs`, `Auth/TokenService.cs`, `Auth/AuthEndpoints.cs`, `Common/Dtos.cs`, migration `InitUsers`
- Test: `FunBox.Api.Tests/UsernameRulesTests.cs`, `FunBox.Api.Tests/AuthTests.cs`

**Interfaces:**
- Produces: `User { Guid Id; string Username; string UsernameNormalized (unique); int Tag (unique); string PasswordHash; string? AvatarKind; string? AvatarValue; DateTimeOffset CreatedAt }`
- Produces: `static class UsernameRules { bool IsValid(string); string Normalize(string) }` — `Normalize` = `ToLower(CultureInfo.GetCultureInfo("tr-TR"))`.
- Produces: `TagGenerator.NextAsync(AppDbContext db, CancellationToken ct) : Task<int>` — rastgele 1000–9999, kullanılmayanı bulana kadar en çok 50 deneme, sonra sıralı boş arama; tümü doluysa `InvalidOperationException`.
- Produces: `TokenService.Create(User u) : string` (claim `sub` = Id, `name` = Username, 30 gün); yardımcı `ClaimsPrincipal.UserId() : Guid`.
- Produces: `static UserDto ToDto(this User u)`.
- Produces REST: `POST /api/auth/register {username,password}` → 200 `AuthResponse` | 400 `{error}` | 409 `{error:"Bu kullanıcı adı alınmış"}`; `POST /api/auth/login` → 200 `AuthResponse` | 401 `{error:"Kullanıcı adı veya şifre hatalı"}`; `GET /api/auth/username-available?u=` → `{available: bool, valid: bool}`; `GET /api/me` (auth) → `UserDto`.

- [ ] **Step 1: Failing tests** (`UsernameRulesTests`): `IsValid("ali")==true`, `IsValid("al")==false`, `IsValid(new string('a',21))==false`, `IsValid("şükrü_99")==true`, `IsValid("ali veli")==false`, `IsValid("ali-veli")==false`; `Normalize("İlker")==Normalize("ilker")`, `Normalize("ILKER")=="ılker"`.
- [ ] **Step 2: Failing tests** (`AuthTests`):
  - `Register_ReturnsTokenAndTagInRange`: `Tag` 1000–9999, `Token` boş değil, `Avatar.Kind=="none"`.
  - `Register_TurkishCaseVariants_Conflict`: "İlker" kaydı sonrası "ilker" → 409.
  - `Register_ConcurrentSameName_OneSucceedsOneConflicts`: aynı adla `Task.WhenAll` iki istek → durum kodları kümesi `{200,409}`.
  - `Register_ShortPassword_Returns400` ("12345").
  - `Login_WrongPassword_Returns401`, `Login_IsCaseInsensitiveOnUsername` ("İlker" kaydı, "ilker" ile giriş 200).
  - `Me_WithToken_ReturnsUser`, `Me_WithoutToken_Returns401`.
  - `UsernameAvailable_ReflectsState`.
  - `Auth_RateLimited_After10PerMinute`: aynı istemciden 11. login → 429.
- [ ] **Step 3:** `dotnet test` → FAIL.
- [ ] **Step 4:** Entity + `OnModelCreating` unique index'ler, migration `InitUsers`; `UsernameRules`, `TagGenerator`, `TokenService` (anahtar `Jwt:Key`, ≥ 32 bayt; testte factory sabit verir), JwtBearer + SignalR için `OnMessageReceived` içinde `access_token` query okuma (yalnızca `/hubs` yollarında); `AddRateLimiter` "auth" politikası (`RemoteIpAddress` bazlı, 10/dk) ve `UseForwardedHeaders` (Render proxy); `AuthEndpoints`. Unique ihlali (`PostgresException.SqlState == "23505"`) → 409; `Tag` çakışmasında yeniden dene.
- [ ] **Step 5:** `dotnet test` → PASS.
- [ ] **Step 6:** Commit `feat(api): registration, login and JWT auth`.

---

### Task 3: Profil fotoğrafı ve hazır avatarlar

**Files:**
- Create: `Profile/AvatarStorage.cs`, `Profile/ProfileEndpoints.cs`; test `FunBox.Api.Tests/FakeAvatarStorage.cs`, `FunBox.Api.Tests/ProfileTests.cs`

**Interfaces:**
- Produces: `interface IAvatarStorage { Task<string> UploadAsync(Guid userId, Stream webp, CancellationToken ct); Task DeleteAsync(string publicUrl, CancellationToken ct); }`
- Produces: `SupabaseAvatarStorage` — `Supabase:Url`, `Supabase:ServiceKey`, bucket `avatars`; yükleme `POST {Url}/storage/v1/object/avatars/{userId}/{Guid}.webp` (`Authorization: Bearer {ServiceKey}`, `Content-Type: image/webp`), dönen URL `{Url}/storage/v1/object/public/avatars/{path}`; silme `DELETE {Url}/storage/v1/object/avatars/{path}`.
- Produces REST (auth): `PUT /api/me/avatar/preset {key}` → `UserDto` (key `^a(0[1-9]|1[0-9]|2[0-4])$`, değilse 400); `POST /api/me/avatar/upload` (multipart `file`) → `UserDto`; `DELETE /api/me/avatar` → `UserDto` (`Kind=="none"`). Önceki `upload` URL'i her değişiklikte `DeleteAsync` ile silinir.

- [ ] **Step 1: Failing tests:** `SetPreset_Valid_UpdatesAvatar` (`Kind=="preset"`, `Value=="a07"`); `SetPreset_Invalid_Returns400` ("a25", "x01"); `UploadAvatar_Valid_StoresAndReturnsUrl` (12 baytlık `RIFF????WEBP` başlıklı geçerli WebP gövdesi → `Kind=="upload"`, `FakeAvatarStorage.Uploaded.Count==1`); `UploadAvatar_InvalidFile_Returns400_KeepsOld` (PNG imzası ve 301 KB'lık WebP → 400, önceki avatar değişmez, `Deleted` boş); `ReplacingUpload_DeletesPrevious`; `RemoveAvatar_ResetsToNone_AndDeletesUpload`.
- [ ] **Step 2:** `dotnet test` → FAIL.
- [ ] **Step 3:** Uygula; `ApiFactory`'de `IAvatarStorage`'ı `FakeAvatarStorage` ile değiştir.
- [ ] **Step 4:** `dotnet test` → PASS.
- [ ] **Step 5:** Commit `feat(api): avatar presets, upload and reset`.

---

### Task 4: Arkadaşlık

**Files:**
- Create: `Data/FriendRequest.cs`, `Data/Friendship.cs`, `Friends/FriendService.cs`, `Friends/FriendEndpoints.cs`, migration `Friends`; test `FunBox.Api.Tests/FriendTests.cs`

**Interfaces:**
- Produces: `FriendRequest { Guid Id; Guid FromId; Guid ToId; DateTimeOffset CreatedAt }` (unique `(FromId,ToId)`); `Friendship { Guid UserAId; Guid UserBId; DateTimeOffset CreatedAt }` — her zaman `UserAId < UserBId`, PK `(UserAId,UserBId)`.
- Produces: `FriendService` — `Task<FriendRequestResult> SendAsync(Guid fromId, Guid toId)` (`FriendRequestResult`: `Sent | BecameFriends | AlreadyFriends | AlreadyPending | Self`), `AcceptAsync(Guid userId, Guid requestId)`, `DeclineAsync(Guid userId, Guid requestId)`, `RemoveAsync(Guid userId, Guid friendId)`, `Task<bool> AreFriendsAsync(Guid a, Guid b)`, `Task<List<Guid>> FriendIdsAsync(Guid userId)`.
- Produces: `event`-benzeri kanca — `FriendService` constructor'ı `IFriendNotifier` alır: `Task RequestReceived(Guid toUserId, FriendRequestDto dto)`, `Task FriendsChanged(Guid userId)`. Task 4'te boş uygulama (`NullFriendNotifier`), Task 6'da SignalR uygulaması.
- Produces REST (auth): `GET /api/friends` → `FriendsResponse` (durumlar Task 6'ya kadar `"offline"`; `IPresenceReader.StatusOf(Guid) : string` arayüzü burada tanımlanır, varsayılan uygulama "offline"); `POST /api/friends/requests` `{username, tag}` veya `{userId}` → `{result}` (404 kullanıcı yoksa; `Self` → 400); `POST /api/friends/requests/{id}/accept|decline` → 204; `DELETE /api/friends/{userId}` → 204.

- [ ] **Step 1: Failing tests:** `SendByNameAndTag_CreatesIncomingForTarget`; `SendByNameAndTag_WrongTag_Returns404`; `SendToSelf_Returns400`; `Accept_MakesBothFriends` (iki tarafın `Friends` listesinde de görünür, istek kaybolur); `Decline_RemovesRequest_NoFriendship`; `ReversePending_BecomesFriendsImmediately` (`result=="BecameFriends"`); `SendToFriend_ReturnsAlreadyFriends`; `DuplicateSend_ReturnsAlreadyPending`; `Remove_UnfriendsBothSides`; `AcceptOthersRequest_Returns404` (başkasına gelen isteği kabul edemez).
- [ ] **Step 2:** `dotnet test` → FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** `dotnet test` → PASS.
- [ ] **Step 5:** Commit `feat(api): friend requests and friendships`.

---

### Task 5: Oda çekirdeği (bellek içi)

**Files:**
- Create: `Rooms/Room.cs`, `Rooms/RoomManager.cs`, `Rooms/RoomCleanupService.cs`, `Rooms/RoomEndpoints.cs`, `Games/IGameModule.cs`; test `FunBox.Api.Tests/RoomManagerTests.cs`, `FunBox.Api.Tests/FakeGameModule.cs`

**Interfaces:**
- Produces:
  ```csharp
  public interface IGameModule { string Key { get; } IGameSession Start(Room room, JsonElement settings); }
  public interface IGameSession {
      object? ViewFor(Guid userId);                       // kişiye özel görünüm; null = gösterecek bir şey yok
      Task HandleAsync(Guid userId, string action, JsonElement payload);
      bool IsFinished { get; }
      void OnPlayerConnectionChanged(Guid userId, bool connected);
  }
  ```
  Oyun modülleri DI'da `IEnumerable<IGameModule>` olarak kaydedilir; bu planda gerçek modül yok, testte `FakeGameModule` (`Key="fake"`).
- Produces: `Room` — `string Code`, `IReadOnlyList<RoomPlayer> Players` (`RoomPlayer { UserDto User; DateTimeOffset JoinedAt; bool Connected; DateTimeOffset? DisconnectedAt }`), `Guid HostId`, `string? SelectedGame`, `IGameSession? Session`, `DateTimeOffset? EmptySince`, `SemaphoreSlim Gate` (tüm değişiklikler bunun altında), `RoomView ViewFor(Guid userId)`.
- Produces: `RoomManager` (singleton, `TimeProvider` alır):
  - `Room Create(UserDto host)` — benzersiz 8 haneli kod, host eklenir (bağlı değil; hub katılınca bağlanır).
  - `Room? Get(string code)`
  - `JoinResult Join(string code, UserDto user)` — `Ok | NotFound | Full` (20); zaten içerideyse `Ok` (yer korunur).
  - `void SetConnected(string code, Guid userId, bool connected)` — bağlantı kopunca `DisconnectedAt` set edilir.
  - `void Leave(string code, Guid userId)` — oyuncu silinir; host ise sahiplik devri.
  - `bool SelectGame(string code, Guid byUserId, string gameKey)` — yalnızca host, yalnızca lobide, bilinen anahtar.
  - `bool StartGame(string code, Guid byUserId, JsonElement settings)` / `void EndGame(string code)` (Phase → lobby, Session = null).
  - `IReadOnlyList<string> Sweep()` — süre kurallarını uygular, kapanan kodları döner: 2 dk'dır kopuk oyuncu → çıkarılır (host ise devir); bağlı kimse yoksa `EmptySince` set; `EmptySince` 5 dk'yı geçtiyse oda silinir.
  - `string? RoomOf(Guid userId)`
- Produces: `RoomCleanupService : BackgroundService` — 15 sn'de bir `Sweep()`; kapanan/değişen odalar için `RoomBroadcaster` (Task 6) çağrılır.
- Produces REST (auth): `POST /api/rooms` → `{code}` (kullanıcı başka odadaysa önce oradan `Leave`).

- [ ] **Step 1: Failing tests** (`RoomManagerTests`, `FakeTimeProvider` ile, DB gerekmez):
  - `Create_CodeIsEightDigits_AndUniqueAcross1000Rooms`
  - `Join_UnknownCode_NotFound`; `Join_21stPlayer_Full`
  - `HostLeaves_OwnershipGoesToEarliestJoinedConnected`
  - `Reconnect_WithinHold_KeepsSeatAndHost` (host kopar, 1:59 sonra `Sweep`, bağlanır → hâlâ host)
  - `Disconnected_After2Min_RemovedAndHostTransferred`
  - `EmptyRoom_ClosedAfter5Min_NotBefore` (4:59'da var, 5:00'te yok, kod `Get` ile null)
  - `SelectGame_NonHost_Rejected`; `SelectGame_UnknownKey_Rejected`; `StartGame_CreatesSession_PhasePlaying`; `EndGame_ReturnsToLobby_KeepsSelectedGame`
  - `JoinAnotherRoom_LeavesPrevious` (`RoomOf` yeni kodu döner, eski odada oyuncu yok)
- [ ] **Step 2:** `dotnet test --filter RoomManagerTests` → FAIL.
- [ ] **Step 3:** Uygula. Kod üretimi: `RandomNumberGenerator.GetInt32(10_000_000, 100_000_000)`, aktif kodlar `ConcurrentDictionary`'de; çakışırsa yeniden.
- [ ] **Step 4:** PASS.
- [ ] **Step 5:** Commit `feat(api): in-memory rooms with ownership, hold and cleanup`.

---

### Task 6: GameHub, çevrimiçi durumu, tek oturum, davetler

**Files:**
- Create: `Realtime/GameHub.cs`, `Realtime/PresenceTracker.cs`, `Realtime/RoomBroadcaster.cs`, `Realtime/SignalRFriendNotifier.cs`; test `FunBox.Api.Tests/HubTests.cs`

**Interfaces:**
- Consumes: `RoomManager`, `FriendService`, `IFriendNotifier`, `IPresenceReader` (Task 4–5).
- Produces: hub yolu `/hubs/game` (`[Authorize]`).
  - İstemci → sunucu: `JoinRoom(string code) : string` (`"ok" | "notFound" | "full"`), `LeaveRoom()`, `SelectGame(string key)`, `StartGame(JsonElement settings)`, `GameAction(string action, JsonElement payload)`, `Invite(Guid friendId) : string` (`"ok" | "notFriend" | "offline" | "notInRoom"`), `RespondInvite(Guid inviteId, bool accept) : string` (kabulde oda kodu ya da `"expired"`).
  - Sunucu → istemci: `RoomState(RoomView)`, `RoomClosed(string code)`, `Invited(InviteDto)`, `FriendStatus(Guid userId, string status)`, `FriendRequest(FriendRequestDto)`, `FriendsChanged()`, `Replaced()`.
- Produces: `PresenceTracker` (singleton) — `string? Register(Guid userId, string connectionId)` (eski bağlantı kimliğini döner), `bool Unregister(Guid userId, string connectionId)`, `IPresenceReader` uygulaması: bağlı değil → `"offline"`, odada → `"inRoom"`, aksi → `"online"`.
- Produces: `RoomBroadcaster.BroadcastAsync(Room room)` — odadaki her bağlı oyuncuya **kendi** `room.ViewFor(userId)` sonucunu `Clients.User(userId)` ile gönderir (oyun görünümleri kişiye özel; asla gruba tek görünüm gönderilmez).
- Davetler `ConcurrentDictionary<Guid, Invite>` içinde, 2 dk sonra geçersiz (TimeProvider).

- [ ] **Step 1: Failing tests** (`HubTests`, gerçek `HubConnection` + `ApiFactory.Server.CreateHandler()`):
  - `JoinRoom_BroadcastsStateToAll` (iki kullanıcı; ikisi de 2 oyunculu `RoomState` alır)
  - `SecondConnection_ReplacesFirst_KeepsSeat` (aynı kullanıcı ikinci bağlantı → ilk `Replaced` alır; oda oyuncu sayısı değişmez, `Connected==true`)
  - `Disconnect_MarksPlayerDisconnected_InState`
  - `FriendStatus_PushedToFriends_OnConnectAndJoin` (`"online"` sonra `"inRoom"`)
  - `Invite_NonFriend_Rejected`; `Invite_Friend_ReceivesInvited_AndAcceptJoins`; `Invite_Expired_After2Min` (`FakeTimeProvider.Advance` → `RespondInvite` `"expired"`)
  - `FriendRequest_PushedToTarget_WhenOnline`
  - `GameAction_RoutedToSession_AndPerUserViewsSent` (`FakeGameModule` her kullanıcıya `{"me": userId}` döndürür; her istemcinin aldığı `Game` kendi kimliğini içerir)
- [ ] **Step 2:** FAIL.
- [ ] **Step 3:** Uygula; `OnDisconnectedAsync` → `Unregister` + `SetConnected(false)` + yayın + arkadaşlara durum. `IFriendNotifier`'ı `SignalRFriendNotifier` ile değiştir. `RoomCleanupService` Sweep sonrası değişen odaları yayınlar, kapananlar için `RoomClosed`.
- [ ] **Step 4:** PASS (tüm test paketi).
- [ ] **Step 5:** Commit `feat(api): game hub with presence, single session and invites`.

---

### Task 7: Frontend iskeleti, tema, auth sayfaları

**Files:**
- Create: `web/` (Vite react-ts şablonu), `DESIGN.md`, `web/src/index.css` (Tailwind v4 `@theme` token'ları), `web/src/ui/{Button,Card,Input,Avatar,Toast,ServerWaking}.tsx`, `web/src/lib/{api.ts,auth.tsx,types.ts}`, `web/src/pages/{Login,Register}.tsx`, `web/src/App.tsx`, `web/vercel.json`
- Test: `web/src/lib/api.test.ts`, `web/src/pages/Register.test.tsx`

**Interfaces:**
- Consumes: Task 2 REST.
- Produces: `api.ts` — `apiFetch<T>(path: string, init?: RequestInit): Promise<T>` (`VITE_API_URL` tabanı, `Authorization` başlığı, hata gövdesindeki `error`'u `ApiError(status, message)` olarak fırlatır, 401'de oturumu kapatır); `waitForServer(): Promise<void>` (`/health` 200 olana kadar 2 sn arayla dener).
- Produces: `auth.tsx` — `AuthProvider`, `useAuth(): { user: UserDto | null; token: string | null; login(u,p); register(u,p); logout(); setUser(u: UserDto) }`; token `localStorage['funbox.token']`.
- Produces: `ui/Avatar.tsx` — `<Avatar user={UserDto} size={number} />`: upload → `<img>`, preset → `assets/avatars` SVG, none → baş harf + `Tag`'ten türetilen sabit palet rengi.
- Produces: `DESIGN.md` — spec §12 değerleriyle (renkler, fontlar, gölge `4px 4px 0 #2a2118`/vurgu, kenar yarıçapları, boşluk ölçeği, dokunma alanı ≥ 48px, hareket süreleri, `prefers-reduced-motion`). `index.css` `@theme` bu token'ları birebir taşır.

- [ ] **Step 1:** Vite + React + TS kur, Tailwind v4 (`@tailwindcss/vite`), react-router, Vitest + Testing Library + jsdom; Fraunces ve Inter'i `@fontsource` paketleriyle ekle.
- [ ] **Step 2: Failing tests:** `apiFetch_ThrowsApiErrorWithServerMessage` (fetch mock 409 `{error:"Bu kullanıcı adı alınmış"}` → `ApiError.message` aynı); `Register_ShowsTakenMessage_WhenUsernameUnavailable` (availability mock `available:false` → "Bu kullanıcı adı alınmış" görünür, gönder butonu pasif); `Register_PasswordMismatch_ShowsError` ("Şifreler eşleşmiyor").
- [ ] **Step 3:** `npm test` → FAIL.
- [ ] **Step 4:** `DESIGN.md`'yi yaz (frontend-design / impeccable skill'lerinin rehberliğinde), token'lar, UI bileşenleri, sayfalar. Kayıt formu: kullanıcı adı alanında 400 ms gecikmeli uygunluk kontrolü; kural ipucu "3–20 karakter, harf, rakam ve _". Giriş yaptıktan sonra `/`'a yönlendir; korumalı rotalar oturum yoksa `/giris`'e. Uygulama açılışında `waitForServer` sürerken `<ServerWaking />` ("Masa hazırlanıyor…"). `vercel.json`: tüm yolları `index.html`'e rewrite.
- [ ] **Step 5:** `npm test` → PASS; `npm run build` hatasız.
- [ ] **Step 6:** Commit `feat(web): scaffold, Oyun Masası theme and auth pages`.

---

### Task 8: Ana sayfa ve profil (avatar seçici + yükleme)

**Files:**
- Create: `web/src/pages/{Home,Profile}.tsx`, `web/src/lib/image.ts`, `web/src/assets/avatars/a01.svg`…`a24.svg`, `web/src/assets/avatars/index.ts`
- Test: `web/src/lib/image.test.ts`, `web/src/pages/Profile.test.tsx`

**Interfaces:**
- Consumes: Task 3 REST, `useAuth().setUser`.
- Produces: `image.ts` — `centerSquareCrop(w: number, h: number): {sx:number; sy:number; size:number}`; `toAvatarWebp(file: File): Promise<Blob>` (canvas, 256×256, `image/webp`, kalite 0.85'ten başlayıp ≤ 300 KB olana kadar 0.1 azaltır).
- Produces: `avatars/index.ts` — `export const AVATAR_KEYS: string[]` (`a01`…`a24`), `export function avatarSrc(key: string): string`.
- Home: "Oda oluştur" (`POST /api/rooms` → `/oda/:code`), "Koda katıl" (8 hane doğrulaması, yalnızca rakam, `inputmode="numeric"`), profil ve arkadaşlar bağlantıları, kendi `ad#tag`'i (dokununca kopyalar).

- [ ] **Step 1: Failing tests:** `centerSquareCrop(400,300)` → `{sx:50, sy:0, size:300}`; `centerSquareCrop(300,500)` → `{sx:0, sy:100, size:300}`; `Profile_PickPreset_CallsApiAndUpdatesAvatar`; `Profile_Remove_ResetsToInitials`.
- [ ] **Step 2:** FAIL.
- [ ] **Step 3:** Uygula. 24 avatar: özgün, düz çizgisel SVG'ler (Oyun Masası paleti, ör. oyun taşları, zar yüzleri, kâğıt figürler, meyveler, hayvan siluetleri), her biri 96×96 viewBox, < 3 KB. Profil: büyük avatar, "Fotoğraf yükle" (`accept="image/*"`, mobilde kamera/galeri), avatar ızgarası, "Kaldır"; yükleme sırasında ilerleme durumu, hata toast'u.
- [ ] **Step 4:** PASS; `npm run build`.
- [ ] **Step 5:** Commit `feat(web): home, profile and avatars`.

---

### Task 9: Arkadaşlar, oda lobisi ve davetler (anlık)

**Files:**
- Create: `web/src/lib/realtime.tsx`, `web/src/pages/{Friends,Room}.tsx`, `web/src/ui/{InviteToast,PlayerSheet}.tsx`
- Test: `web/src/pages/Room.test.tsx`, `web/src/pages/Friends.test.tsx`

**Interfaces:**
- Consumes: Task 4 REST, Task 6 hub sözleşmesi.
- Produces: `realtime.tsx` — `RealtimeProvider` (oturum varken tek `HubConnection`, `withAutomaticReconnect`, `accessTokenFactory`), `useRealtime(): { status: 'connecting'|'connected'|'reconnecting'|'replaced'; room: RoomView | null; invites: InviteDto[]; friendStatus: Record<string,string>; invoke<T>(method: string, ...args: unknown[]): Promise<T> }`. `Replaced` gelince bağlantıyı yeniden kurmaz, "Başka bir cihazdan bağlandın" ekranı + "Burada devam et" butonu (yeniden bağlanır).
- Produces: `PlayerSheet` — oyuncuya dokununca alt sayfa: avatar, `ad#tag`, arkadaşlık durumuna göre "Arkadaş ekle" / "İstek gönderildi" / "Arkadaşsınız".
- Room sayfası (`/oda/:code`): girişte `JoinRoom`; `notFound` → "Oda bulunamadı" + ana sayfa; `full` → "Oda dolu". Oyuncu listesi (avatar, ad, sahip rozeti, kopuk olan soluk). Oda kodu büyük, dokununca kopyalanır + paylaş (`navigator.share` varsa). Oyun seçici (host: Tabu/Tombala kartları, şimdilik "Yakında" etiketli ve başlatılamaz; diğerleri seçimi görür). "Davet et" → çevrimiçi arkadaş listesi. "Odadan çık".
- Friends sayfası: arkadaşlar (durum noktası: çevrimiçi yeşil, odada kırmızı, çevrimdışı gri), gelen istekler (kabul/ret), giden istekler, "ad#ID ile ekle" formu (`ali#4821` tek alanda; sonuç mesajları: "İstek gönderildi", "Artık arkadaşsınız", "Zaten arkadaşsınız", "İstek zaten bekliyor", "Kullanıcı bulunamadı", "Kendini ekleyemezsin").
- InviteToast: her sayfada görünür, "ali seni odaya çağırıyor" + "Katıl" / "Yoksay", 2 dk geri sayım.

- [ ] **Step 1: Failing tests:** `Room_RendersPlayersFromRoomState_HostBadge` (sahte `useRealtime` ile); `Room_NotFound_ShowsMessage`; `Friends_AddByNameTag_ParsesAndPosts` (`"ali#4821"` → POST gövdesi `{username:"ali", tag:4821}`); `Friends_AddByNameTag_InvalidFormat_ShowsError` (`"ali"` → "Ad#ID biçiminde yaz, ör. ali#4821").
- [ ] **Step 2:** FAIL.
- [ ] **Step 3:** Uygula.
- [ ] **Step 4:** PASS; `npm run build`.
- [ ] **Step 5: Elle uçtan uca doğrulama:** `dotnet run` (yerel Postgres: `docker run -e POSTGRES_PASSWORD=pg -p 5432:5432 postgres:17`) + `npm run dev`; iki tarayıcı profiliyle: kayıt → arkadaş ekle/kabul → oda kur → davet → diğer profil davetten katıl → oyuncu listesinde ikisi de görünür → biri sekmeyi kapatır → soluk görünür → geri açınca normale döner. `run` skill'i ile ekran görüntüsü al.
- [ ] **Step 6:** Commit `feat(web): friends, room lobby and realtime invites`.

---

### Task 10: Dağıtım (Render + Vercel + Supabase + UptimeRobot)

**Files:**
- Create: `api/Dockerfile`, `api/.dockerignore`, `render.yaml`, `docs/deploy.md`

**Interfaces:**
- Ortam değişkenleri (Render): `ConnectionStrings__Default` (Supabase **Session pooler** URI'sinden Npgsql bağlantı dizesi, `SSL Mode=Require`), `Jwt__Key` (Render `generateValue`), `Supabase__Url`, `Supabase__ServiceKey`, `Cors__Origins` (Vercel URL'i), `ASPNETCORE_URLS=http://0.0.0.0:${PORT}` yerine Program.cs `PORT` ortam değişkenini okur.
- Vercel: kök `web/`, `VITE_API_URL` = Render URL'i.

- [ ] **Step 1:** Çok aşamalı Dockerfile (`mcr.microsoft.com/dotnet/sdk:10.0` → `aspnet:10.0`), `render.yaml` (free plan, `healthCheckPath: /health`, docker runtime, `rootDir: api`).
- [ ] **Step 2:** Doğrula: `docker build -t funbox-api api` başarılı; `docker run -e PORT=8080 -e ConnectionStrings__Default=... -p 8080:8080 funbox-api` + `curl localhost:8080/health` → `{"status":"ok"}`.
- [ ] **Step 3:** `docs/deploy.md` — Türkçe, adım adım: Supabase projesi + `avatars` herkese açık bucket + pooler bağlantı dizesi; Render'a GitHub'dan blueprint ile kurulum; Vercel'e `web/` kökü ve `VITE_API_URL`; Render URL'ini `Cors__Origins`'e yazma; UptimeRobot'ta `https://<render>/health` için 10 dk aralıklı HTTP monitörü (spec §3) (Render'ı uyanık, Supabase'i aktif tutar).
- [ ] **Step 4:** Kullanıcıyla birlikte canlı kurulum (hesap adımları kullanıcıda); canlıda Task 9 Step 5 senaryosunu telefonla tekrarla.
- [ ] **Step 5:** Commit `chore: docker, render blueprint and deploy guide`.

---

## Sonraki planlar

- **Plan 2 — Tombala** (`IGameModule` key `"tombala"`): kart üretimi, çekiliş, işaretleme doğrulaması, aşama/kilit durum makinesi, arayüz. Plan 1 bittikten sonra yazılır.
- **Plan 3 — Tabu** (`"tabu"`): takımlar, anlatım akışı, kişiye özel kart görünümü, `SeenCards`, ~2000 kartlık havuz.
