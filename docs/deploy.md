# Fun Box'ı yayına alma

Üç ücretsiz servis kullanılıyor:

| Parça | Servis | Ne yapar |
|---|---|---|
| Veritabanı ve profil fotoğrafları | Supabase | Kullanıcılar, arkadaşlıklar, fotoğraflar |
| Sunucu (API) | Render | Odalar, oyunlar, anlık bağlantı |
| Site | Vercel | Telefonda açılan sayfalar |

Ayrıca **UptimeRobot** sunucunun ve veritabanının uykuya dalmasını engeller.

Kurulum sırası önemli: önce Supabase, sonra Render, sonra Vercel, en son da Render'a Vercel adresini yazma.

Başlamadan önce projenin GitHub'da olması gerekiyor. Render ve Vercel kodu oradan çeker.

---

## 1. Supabase

1. [supabase.com](https://supabase.com) üzerinden yeni bir proje aç. Bölge olarak **Frankfurt (eu-central-1)** seç, Türkiye'ye en yakını o. Veritabanı şifresini bir yere not et.
2. **Bağlantı bilgisi:** Üstteki **Connect** butonuna bas ve **Session pooler** satırını bul. Render IPv4 kullandığı için doğrudan bağlantı (Direct connection) çalışmaz, mutlaka pooler'ı kullan. Oradaki bilgileri şu biçime çevir:

   ```
   Host=aws-0-eu-central-1.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.PROJE_KODU;Password=VERITABANI_SIFRESI;SSL Mode=Require
   ```

   `Host`, `Username` ve `Password` değerlerini Supabase'in sana gösterdikleriyle değiştir. Bu satır **ConnectionStrings__Default** olacak.
3. **Fotoğraf deposu:** Soldaki menüden **Storage → New bucket** yolunu izle. Adı tam olarak `avatars` olsun ve **Public bucket** seçeneğini aç.
4. **Anahtarlar:** **Project Settings → API Keys** sayfasına git.
   - **Project URL** (`https://xxxx.supabase.co`) değeri **Supabase__Url** olacak.
   - **service_role** (gizli) anahtarı **Supabase__ServiceKey** olacak. "Legacy API keys" sekmesindeki `service_role` anahtarı en sorunsuz seçenek. Bu anahtar gizli: sadece Render'a yaz, siteye ya da GitHub'a asla koyma.

Tabloları elle açmana gerek yok. Sunucu ilk açılışta tabloları kendisi kurar.

## 2. Render (sunucu)

1. [render.com](https://render.com) üzerinden **New → Blueprint** seç ve GitHub reposunu bağla. Render, repodaki `render.yaml` dosyasını okuyup `funbox-api` servisini ücretsiz planda hazırlar.
2. Senden dört değer isteyecek:
   - `ConnectionStrings__Default`: 1. bölümün 2. adımındaki satır
   - `Supabase__Url`: Project URL
   - `Supabase__ServiceKey`: service_role anahtarı
   - `Cors__Origins`: şimdilik `http://localhost:5173` yaz, 4. adımda değiştireceğiz.

   `Jwt__Key` değerini Render kendisi üretir.
3. Kurulum bitince servis adresini not et, örneğin `https://funbox-api.onrender.com`. Tarayıcıda `https://funbox-api.onrender.com/health` adresini aç. `{"status":"ok"}` görüyorsan sunucu veritabanına bağlanmış demektir.

## 3. Vercel (site)

1. [vercel.com](https://vercel.com) üzerinden **Add New → Project** seç ve aynı repoyu içe aktar.
2. **Root Directory** olarak `web` seç. Framework kendiliğinden **Vite** olarak gelir.
3. **Environment Variables** bölümüne şunu ekle:
   - `VITE_API_URL` = Render adresi, örneğin `https://funbox-api.onrender.com`. Sonuna `/` koyma.
4. **Deploy** butonuna bas ve site adresini not et, örneğin `https://funbox.vercel.app`.

## 4. Sunucuya site adresini tanıt

Render'da **funbox-api → Environment** sayfasına git ve `Cors__Origins` değerini Vercel adresiyle değiştir, örneğin `https://funbox.vercel.app`. Birden fazla adres yazacaksan virgülle ayır. Kaydettiğinde Render servisi yeniden başlatır.

Bu adımı atlarsan site açılır ama giriş yaparken "Sunucuya ulaşılamadı" der.

## 5. UptimeRobot (uyumasın)

Render'ın ücretsiz sunucusu 15 dakika boyunca istek almazsa uyur ve uyandığında açılması yaklaşık bir dakika sürer. Supabase ise 7 gün hiç kullanılmazsa projeyi duraklatır.

1. [uptimerobot.com](https://uptimerobot.com) üzerinden ücretsiz hesap aç.
2. **New monitor** seç: tür **HTTP(s)**, adres `https://funbox-api.onrender.com/health`, aralık **10 dakika**.

`/health` her çağrıldığında veritabanına da küçük bir sorgu atar. Böylece tek monitör hem Render'ı hem Supabase'i uyanık tutar.

## Kontrol listesi

- [ ] `.../health` adresi `{"status":"ok"}` döndürüyor
- [ ] Sitede kayıt olunabiliyor
- [ ] İki telefonla: arkadaş ekle, oda kur, davet et, davetle katıl
- [ ] Profil fotoğrafı yüklenebiliyor (Supabase Storage'da `avatars` klasörünün içinde görünüyor)
- [ ] Giriş denemesi sınırı kişiye göre işliyor: bir telefonda (mobil veri) 11 kez yanlış şifre gir; o telefon "çok fazla deneme" hatası alırken
      Wi-Fi'deki başka bir cihaz hâlâ giriş yapabilmeli. İkisi birden engelleniyorsa sunucu herkesi tek bir adresten görüyor demektir;
      `Program.cs` içindeki `ForwardLimit` ayarına bakılmalı (sınır şu an Render'ın önündeki tek vekil sunucuya göre ayarlı).

---

## Yerel geliştirme

İhtiyaçlar: .NET 10 SDK, Node 24 ve Docker.

```bash
# Veritabanı
docker run -d --name funbox-pg -e POSTGRES_PASSWORD=pg -e POSTGRES_DB=funbox -p 5434:5432 postgres:17-alpine

# API (http://localhost:5080)
cd api/FunBox.Api
ASPNETCORE_URLS=http://localhost:5080 \
ConnectionStrings__Default="Host=localhost;Port=5434;Database=funbox;Username=postgres;Password=pg" \
Jwt__Key="yerel-gelistirme-anahtari-en-az-32-karakter" \
Cors__Origins="http://localhost:5173" \
dotnet run --no-launch-profile

# Site (http://localhost:5173)
cd web && npm install && npm run dev
```

Testler: `dotnet test api` (Docker açık olmalı) ve `npm --prefix web test`.

Yerelde profil fotoğrafı yüklemek Supabase ayarları olmadan çalışmaz. Hazır avatarlar ve diğer her şey çalışır.
