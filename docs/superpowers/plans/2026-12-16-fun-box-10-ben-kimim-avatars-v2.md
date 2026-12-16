# Ben Kimim: avatar havuzu 2. sürüm — uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 64 avatarı, her iki kişi en az 4 görünür özellikte farklı ve her özellik dengeli dağılmış olacak şekilde yeniden üretmek. Tahta çekimini daha sıkı dengeye göre yeniden yazmak.

**Architecture:**
- Havuz, `web/scripts/ben-kimim-avatars/` altındaki üretici programda tohumlu bir aramayla (benzetilmiş tavlama) kurulur.
- Aynı program SVG'leri, `catalog.json` dosyasını ve sunucunun `BenKimimCatalog.g.cs` dosyasını yazar.
- Sunucu tahtayı rastgele çeker, sonra kişi değiş tokuşlarıyla kurallara uydurur.
- Oyun ekranı değişmez.

**Tech Stack:** Node (üretici betik), Vitest (web testleri), C# / xUnit (sunucu).

**Spec:** `docs/superpowers/specs/2026-12-16-ben-kimim-avatars-v2-design.md`

## Global Constraints

- **Sorulabilir 11 özellik ve havuzdaki dağılımları:**

  | Özellik | Dağılım |
  |---|---|
  | Cinsiyet | k 32 / e 32 |
  | Saç rengi | siyah 13, kahve 13, sarı 13, kızıl 13, beyaz 12 |
  | Saç şekli | kısa, uzun, kıvırcık, topuz: 16'şar |
  | Gözlük | 32/32 |
  | Şapka | 32/32 |
  | Küpe | 32/32 |
  | Sakal ya da bıyık | yalnız erkeklerde, 16/16 |
  | Tişört rengi | kırmızı, yeşil, mavi, hardal: 16'şar |
  | Atkı | 32/32 |
  | Çizgili tişört | 32/32 |
  | Kravat | 32/32 |

- **Havuz kuralları:**
  - Her iki kişi bu 11 özellikten en az 4'ünde farklıdır.
  - Topuz ile şapka aynı kişide olmaz.
  - Sakal ya da bıyık kadında olmaz.
- **Sorulmayan dağılımlar:**
  - Ten: 5 ton, 12–13'er.
  - Şapka türü: bere, kasket, fötr. Yalnız nötr renkler.
  - Atkı her zaman mürdüm ve saçaklı.
  - Kravat krem renkli, kenarı mürekkep çizgili.
- **Tahta çekimi:**
  - Cinsiyet, gözlük, şapka, küpe, atkı, çizgili ve kravat, tahtanın %40–60'ında.
  - Sakal ya da bıyık, tahtadaki erkeklerin %40–60'ında.
  - Saç rengi ≥3, saç şekli ≥3, tişört rengi ≥4.
  - Asla takılmaz.
- **Kimlikler ve adlar:** Kimlikler b01–b64 kalır, kadın ve erkek sırayla dizilir (b01 kadın). Mevcut 32 kadın ve 32 erkek adı kalır.
- **Kaldırılanlar:** yaşlı/genç ve kel.
- **Onay kapısı:** 64 avatar inceleme sayfasında kullanıcıya gösterilir, onaylanmadan main'e girmez.
- **Kod kuralları:** Prettier çalıştırılmaz. Commit'lere Claude imzası eklenmez. Oyunlar birbirinden bağımsız kalır.

## Review Focus

1. **Özellikler küçük kartta seçilemiyor.** Testte 4 fark olan iki kişi tahtada (44–57 px) aynı görünebilir; örneğin kahve ve siyah saç, kırmızı ve kahve tişört. Bunun karşılığı Task 2'deki tahta boyutu satırı ve kullanıcı onayı.
2. **Şapkalı kişide saç rengi okunmuyor.** Karşılığı Task 2'deki "şapkalılar" süzgeci ve kullanıcı onayı.
3. **Atkı, kravat ve çizgi aynı kişide karışıyor.** Karşılığı Task 2'deki "üçü birden" süzgeci ve kullanıcı onayı.
4. **32 kişilik tahtada denge tutmuyor, ya da çekim yavaşlıyor.** Karşılığı Task 3'teki `Draw_IsBalanced` ve `Draw_IsFast` testleri.
5. **Sunucu ile web kataloğu birbirinden farklı.** Karşılığı Task 3'te C# kataloğunun JSON ile alan alan karşılaştırılması.

---

### Task 1: Havuz araması ve katalog

**Files:**
- Modify: `web/scripts/ben-kimim-avatars/catalog.mjs` (tamamen yeniden)
- Modify: `web/src/games/ben-kimim/avatars/catalog.test.ts`
- Generated: `web/src/games/ben-kimim/avatars/catalog.json` (Task 2'nin `build.mjs` çalıştırmasıyla; bu görevde geçici olarak `node -e` ile yazılır)

**Interfaces — Produces:** `catalog.mjs` şunları dışa açar:
- `PEOPLE: Person[]`
- `distance(a, b): number` (11 özellikte farklı olanların sayısı)
- `lookOf(p, i): { face: 0|1|2, hat: 'bere'|'kasket'|'fotr', glasses: boolean }` (yuvarlak ya da köşeli çerçeve)
- `Person` şu alanlardan oluşur:

  | Alan | Tür ya da değerler |
  |---|---|
  | id | string |
  | name | string |
  | gender | 'k' / 'e' |
  | hair | 'kisa' / 'uzun' / 'kivircik' / 'topuz' |
  | hairColor | 'siyah' / 'kahve' / 'sari' / 'kizil' / 'beyaz' |
  | glasses | boolean |
  | hat | boolean |
  | earrings | boolean |
  | facialHair | 'sakal' / 'biyik' / null |
  | shirt | 'kirmizi' / 'yesil' / 'mavi' / 'hardal' |
  | scarf | boolean |
  | stripes | boolean |
  | tie | boolean |
  | skin | 0–4 |

- [ ] **Step 1: Failing tests** — `catalog.test.ts` içinde yeni dağılımlar:
  - `has 64 avatars with unique ids b01..b64 and unique names`: kalır.
  - `half are women, alternating`: 32/32; çift indeksliler kadın.
  - `exact trait counts`: Global Constraints tablosundaki her sayı.
  - `every pair differs in at least four asked traits`: bütün çiftlerde `distance >= 4`. Uzaklığı test kendisi hesaplar.
  - `no bun under a hat, no facial hair on women`.
  - `skin tones spread`: her ton 12–13.
  - `every avatar has its svg`: kalır.
  - `C# catalog matches`: Task 3'te alan alan karşılaştırmaya genişler; şimdilik yalnız id ve ad.
- [ ] **Step 2:** Run `npx vitest run src/games/ben-kimim/avatars` → FAIL (eski katalogda yaş ve kel var).
- [ ] **Step 3:** `catalog.mjs` yazılır:
  - Tohumlu PRNG (mulberry32, sabit tohum).
  - Her özellik sütunu tam sayılarla doldurulur ve karıştırılır.
  - Benzetilmiş tavlama, bir sütunda iki kişinin değerlerini değiş tokuş eder. Sakal sütununda değiş tokuş yalnız erkekler arasında yapılır.
  - Maliyet: Σ max(0, 4 − uzaklık) + topuz-şapka cezası.
  - Uzaklık matrisi değiş tokuşla birlikte artımlı güncellenir. Bu, scratchpad'deki `search.mjs` + kravat sürümüdür; iki tohumda 0 maliyete ulaştı.
  - Maliyet 0 değilse sıradaki tohuma geçer ve tohumu yazar.
  - Sakal ya da bıyık türü, sakallıların yarısına sakal, yarısına bıyık olarak dağıtılır. Tür uzaklığa girmez.
  - Ten `i % 5`.
  - Adlar: kadın ve erkek ad listeleri mevcut sırayla verilir.
  - `catalog.json` yazdırılır.
- [ ] **Step 4:** Run the same tests → PASS ("every avatar has its svg" eski SVG'lerle geçer; kimlikler aynı).
- [ ] **Step 5:** Commit yok. Task 2 ile birlikte onaydan sonra commit edilir.

### Task 2: Çizim parçaları, SVG'ler, inceleme sayfası ve kullanıcı onayı

**Files:**
- Modify: `web/scripts/ben-kimim-avatars/parts.mjs`
- Modify: `web/scripts/ben-kimim-avatars/build.mjs`
- Generated:
  - `web/src/games/ben-kimim/avatars/b01..b64.svg`
  - `catalog.json`
  - `api/FunBox.Api/Games/BenKimim/BenKimimCatalog.g.cs`

**Interfaces:**
- Consumes: Task 1'in `PEOPLE` ve `lookOf`.
- Produces: `portrait(person, look): string` (SVG).

- [ ] **Step 1:** `parts.mjs` değişiklikleri:
  - `CLOTH` dört renk olur: kirmizi `#b8432f`, yesil `#1f5c45`, mavi `#4f8fc0`, hardal `#e0b04a`. Açıklıkları belirgin farklıdır.
  - `stripes`: tişörtün üstünde 3 açık yatay şerit, tişörte kırpılmış.
  - `scarf`: boyunda mürdüm (`#6d3b5e`) dolanan kalın bant, sol göğse sarkan saçaklı uç.
  - `tie`: göğsün ortasından inen krem (`#fffaf0`) uzun kravat, mürekkep kenarlı, atkının ucuyla çakışmaz.
  - `hat`: renk nötr (kahve, siyah, zeytin). Saç perçemi ve yanları şapkanın altından görünür.
  - Yaşlı kırışıklıkları ve kel parçası silinir.
- [ ] **Step 2:** `build.mjs`:
  - C# kaydı `BkAvatar(Id, Name, Gender, Hair, HairColor, Glasses, Hat, Earrings, FacialHair, Shirt, Scarf, Stripes, Tie, Skin)` ve `HasFacialHair => FacialHair is not null` yazılır.
  - İnceleme sayfasında her özellik için süzme düğmeleri ve "üçü birden (atkı + kravat + çizgi)" düğmesi olur.
  - Her avatar iki boyutta gösterilir: büyük ve **tahta boyutunda (48 px)**.
- [ ] **Step 3:** `node web/scripts/ben-kimim-avatars/build.mjs --review <scratch>/review.html` → 64 SVG, `catalog.json` ve `.g.cs` yazılır.
- [ ] **Step 4:** Playwright ile inceleme sayfasının ekran görüntüleri 75 px ve 48 px boyutunda alınır ve gözle bakılır: saç rengi şapkanın altından okunuyor mu, tişört renkleri ayrılıyor mu, atkı, kravat ve çizgi karışıyor mu. Sorun varsa parça düzeltilip yeniden üretilir.
- [ ] **Step 5:** `npx vitest run src/games/ben-kimim/avatars` → PASS.
- [ ] **Step 6:** İnceleme sayfası özel bir artifact olarak yayınlanır, bağlantı kullanıcıya verilir. **Kullanıcının onayı beklenir.** İstenen değişiklikler yapılır ve sayfa yeniden yayınlanır.
- [ ] **Step 7: Commit** (onaydan sonra): `feat: ben kimim avatars v2` — `catalog.mjs`, `parts.mjs`, `build.mjs`, SVG'ler, `catalog.json`, `catalog.test.ts`, `BenKimimCatalog.g.cs`.

### Task 3: Sunucuda dengeli çekim

**Files:**
- Modify: `api/FunBox.Api/Games/BenKimim/BenKimimAvatars.cs`
- Modify: `api/FunBox.Api.Tests/BenKimimAvatarsTests.cs`
- Modify: `web/src/games/ben-kimim/avatars/catalog.test.ts` (C# karşılaştırması)

**Interfaces:**
- Consumes: Task 2'nin `BkAvatar` kaydı.
- Produces: `Violations(IReadOnlyList<BkAvatar>) : int` ve `Draw(int players, Func<int,int> random)`. İmzalar aynı kalır, oturum değişmez.

- [ ] **Step 1: Failing tests:**
  - `Catalog_EveryPairDiffersInFour`: C# tarafında da 11 özellikle uzaklık ≥ 4.
  - `Draw_IsBalanced` (2..8 oyuncu × 200 tohum): her çekim 0 ihlal.
  - `Draw_IsFast`: 1000 çekim 2 saniyenin altında.
  - `Violations_CountsBrokenRules`: yeni kurallarla, elle kurulmuş bir tahta. Örnek: 24 kişinin hepsi gözlüklüyse en az 1 ihlal; her şey dengeliyse 0.
  - `Draw_BoardFromCatalog_HeadsDistinctOnBoard` ve `Draw_NeverStuck`: kalır.
  - Web'deki `C# catalog matches` testi her satırda bütün alanları JSON ile karşılaştırır.
- [ ] **Step 2:** `dotnet test --filter BenKimimAvatars` → FAIL (eski kurallar yaş kullanıyor; yeni kurallar yok).
- [ ] **Step 3:** `BenKimimAvatars.cs`:
  - `YesNo` listesi: cinsiyet, gözlük, şapka, küpe, atkı, çizgi, kravat. Kural %40–60 (`c*10 < n*4 || c*10 > n*6` ihlal).
  - Sakal kuralı tahtadaki erkekler üzerinden.
  - Saç rengi ≥3, saç şekli ≥3, tişört rengi ≥4.
  - `Draw`: karıştırılmış havuzdan ilk `size` kişi alınır. Sonra en çok `Attempts` (400) adım boyunca rastgele bir tahta üyesi rastgele bir dışarıdakiyle değiş tokuş edilir. İhlal artmıyorsa kabul edilir, 0'da durulur. En iyi tahta karıştırılarak döner.
- [ ] **Step 4:** `dotnet test api/FunBox.Api.Tests` → tüm proje PASS; `npx vitest run src/games/ben-kimim` → PASS.
- [ ] **Step 5: Commit** `feat(api): ben kimim draw for avatars v2`.

### Task 4: Uçtan uca bakış ve birleştirme

- [ ] Yerelde API ve vite çalıştırılır. Scratchpad'deki `stand.mjs` 2 ve 7 oyuncuyla çalıştırılır:
  - Ekran görüntülerinde tahtadaki kişiler ayırt edilebiliyor mu?
  - Konsol hatası yok, stand kaydırmıyor.
- [ ] Web'de tüm kontroller (`npx tsc -b`, `npm run lint`, `npx vitest run`, `npm run build`) ve `dotnet test` temiz.
- [ ] Kullanıcıya özet verilir. Main'e birleştirmek ve göndermek için onayı istenir.
