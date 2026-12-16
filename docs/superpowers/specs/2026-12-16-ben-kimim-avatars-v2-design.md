# Ben Kimim: avatar havuzu 2. sürüm

Ben Kimim tasarımındaki (`2026-12-16-ben-kimim-design.md`) §4 "Dengeli çekim" ve §11 "Avatarlar" bölümlerinin yerine geçer. Oyunun geri kalanı değişmez.

## Neden

Oyunculardan gelen iki geri bildirim *(kullanıcı)*:
- **Şapkalı az:** Şapkalıysan kim olduğunu bulmak çok kolaylaşıyor.
- **Birbirine benzeyen çok kişi var:** Doğru kişiyi seçmek şansa kalıyor.

İlk havuzun ölçümü bunları doğruluyor:
- Şapka 64 kişiden 23'ünde var; sakal 14, bıyık 13, küpe 25 kişide. Tahta çekimi bir özelliğin %30'a kadar düşmesine izin veriyordu. "Evet" cevabı tahtanın %70'ini bir anda eliyordu.
- 24 çift kişi, sorulabilen özelliklerin yalnız birinde farklıydı (örneğin Can ile Gizem yalnız cinsiyette). 140 çift de yalnız ikisinde farklıydı.
- Kök neden: Havuz, ayırt edilebilirlik ölçülerek değil, sıra numarasından türeyen formüllerle dağıtılmıştı.

**Amaç:** Her kişi diğerlerinden açıkça ayırt edilebilsin. Her soru tahtayı yaklaşık ikiye bölsün.

**Kapsam dışı:** Çizim tarzı. Onaylanan görünüm, yani kalın mürekkep çizgisi ve düz renkler, aynı kalır.

## Yaklaşımlar

1. **Aynı çizim tarzı, baştan tasarlanmış havuz.** *(kullanıcı seçti)* Sorun çizimde değil dağılımda olduğu için çözüm de orada.
2. Hazır bir avatar kütüphanesi. Görünüm değişir, lisansı ayrıca kontrol etmek gerekir, dengeli dağılım tablosunu yine bizim kurmamız gerekir.
3. Yapay zekâ ile üretilmiş gerçekçi yüzler. Belirli özellikleri garanti etmek zor, her yüzü tek tek kontrol etmek gerekir ve dosyalar büyük olur.

## Sorulabilir özellikler

Tahtadaki kartlar 44–57 piksel genişliğinde. Bu yüzden yalnız o boyutta bir bakışta seçilen özellikler kullanılır.

| Özellik | Değerler | Havuzda dağılım |
|---|---|---|
| Cinsiyet | kadın / erkek | 32 / 32 |
| Saç rengi | siyah, kahve, sarı, kızıl, beyaz | 13 / 13 / 13 / 13 / 12 |
| Saç şekli | kısa, uzun, kıvırcık, topuz | 16'şar *(benim kararım: iki cinsiyette de)* |
| Gözlük | var / yok | 32 / 32 |
| Şapka | var / yok | 32 / 32 |
| Küpe | var / yok | 32 / 32, iki cinsiyette de *(kullanıcı onayladı)* |
| Sakal ya da bıyık | var / yok | Yalnız erkeklerde, 16 / 16 |
| Tişört rengi | kırmızı, yeşil, mavi, hardal | 16'şar *(kullanıcı)* |
| Atkı | var / yok | 32 / 32 *(kullanıcı)* |
| Çizgili tişört | çizgili / düz | 32 / 32 *(kullanıcı)* |
| Kravat | var / yok | 32 / 32, iki cinsiyette de *(kullanıcı)* |

**Kaldırılanlar** *(kullanıcı)*:
- **Yaşlı/genç** kaldırıldı. Beyaz saç bir saç rengi olarak kalır.
- **Kel** kaldırıldı. Her kişinin bir saç rengi olur.

**Sorulmayan ama dağıtılanlar** *(benim kararım)*:
- **Ten:** 5 ton, 12–13'er kişi.
- **Şapka türü:** bere, kasket ya da fötr. Şapkalar yalnız nötr renklerde (kahve, siyah, zeytin) olur, tişört renkleriyle karışmaz.

**Çizim kuralları** *(benim kararım)*:
- Şapka saçı örtmez: perçem ve yanlar görünür, saç rengi okunur. Topuz ile şapka aynı kişide olmaz, çünkü topuz şapkanın altında kaybolur.
- Atkı her zaman aynı renk (mürdüm) ve saçaklıdır, tişört rengiyle karışmaz. Boyunda dolanır, ucu göğse sarkar.
- Çizgiler tişörtün üstünde açık renkli yatay şeritlerdir. Atkının altında kalan kısımda da görünür.
- Kravat uzun bir kravattır (papyon değil, çünkü atkı yakayı örter). Göğsün ortasından iner, atkının sarkan ucu yanında kalır. Rengi her zaman krem ve kenarı mürekkep çizgilidir; dört tişört renginde de seçilir.
- Tişört renkleri birbirinden açıklık bakımından da ayrılır: hardal açık, mavi orta, kırmızı orta-koyu, yeşil koyu. Böylece renk körlüğünde de ayırt edilebilirler.
- Kadın ve erkek yüzleri, kirpik ve dudak çizgisiyle bugünkü gibi ayrılır.

## Kurallar

**Havuz** *(benim kararım)*:
- Her iki kişi, yukarıdaki 11 sorulabilir özellikten **en az 4'ünde** farklıdır *(kullanıcı)*.
- Her özelliğin dağılımı tablodaki gibi tamdır.
- Havuz, sabit bir tohumla çalışan bir arama programıyla kurulur: aynı girdiden hep aynı 64 kişi çıkar.
- Testler yukarıdaki dağılımı ve en az 4 farkı doğrular.
- **Neden kravat da var:** Kravatsız 10 özellikle en az 4 fark kurulamıyor. Aynı cinsiyetteki 32 kişinin kendi aralarında yalnız 8 özellikte (kadınlarda sakal yok) en az 4 fark tutturması gerekiyor. Bunun için en çok seçenekli üç özelliği örtünce kalan 5 evet/hayır özelliğinin 32 birleşiminin her birinin tam bir kez kullanılması gerekiyor; dağılım kurallarıyla bu tutmuyor. Arama denemeleri de bunu doğruladı. Kravatla kurulabiliyor: iki ayrı denemede hemen bulundu.

**Tahta çekimi** *(benim kararım)*:
- Cinsiyet, gözlük, şapka, küpe, atkı, çizgili tişört ve kravat, tahtanın %40–60'ında bulunur.
- Sakal ya da bıyık, tahtadaki erkeklerin %40–60'ında bulunur.
- Her saç rengi en az 3, her saç şekli en az 3, her tişört rengi en az 4 kişide bulunur.
- Tahtadaki iki kişi en az 4 özellikte farklıdır. Bu, havuz kuralından kendiliğinden gelir.
- Tutmazsa tahta yeniden çekilir. Belli sayıda denemede tutmazsa en az kuralı bozan tahta kullanılır; oyun asla takılmaz.

**Adlar:** Bugünkü 32 kadın ve 32 erkek adı kalır. Avatar kimlikleri b01–b64 olarak kalır, yalnız arkalarındaki kişiler değişir.

## Onay adımı

Bugünkü gibi:
- 64 kişinin hepsi önce tek bir inceleme sayfasında gösterilir. Sayfada özelliklere göre süzme düğmeleri bulunur.
- Kullanıcı onaylamadan oyuna konmaz.

## Değişecek yerler

- Avatar üretim programı: `web/scripts/ben-kimim-avatars/`.
  - Çizim parçaları: atkı, çizgili tişört, şapkanın altından görünen saç ve dört tişört rengi.
  - Havuzu kuran arama.
- Üretilen dosyalar:
  - SVG'ler ve `catalog.json`.
  - Sunucudaki `BenKimimCatalog.g.cs` (yeni alanlarla).
- Sunucudaki tahta çekimi kuralları: `BenKimimAvatars.cs`.
- Testler:
  - Web'deki `catalog.test.ts`.
  - Sunucudaki `BenKimimAvatarsTests.cs`.

Oyun ekranı ve oyun akışı değişmez.
