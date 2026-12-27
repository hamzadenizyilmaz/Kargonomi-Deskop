<p align="center">
  <a href="https://www.bilhost.com/"><picture><source media="(prefers-color-scheme: dark)" srcset="KargonomiDesktop/Assets/readme/bilhost-koyu.svg"><img src="KargonomiDesktop/Assets/bilhost-logo.svg" alt="Bilhost" height="36"></picture></a>
  &nbsp;&nbsp;&nbsp;
  <a href="https://www.kargonomi.com.tr/"><picture><source media="(prefers-color-scheme: dark)" srcset="KargonomiDesktop/Assets/readme/kargonomi-koyu.png"><img src="KargonomiDesktop/Assets/kargonomi-logo.png" alt="Kargonomi" height="36"></picture></a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="KargonomiDesktop/Assets/readme/baslik-koyu.svg">
  <img src="KargonomiDesktop/Assets/readme/baslik-acik.svg" alt="Kargonomi Desktop: gönderi, fiyat, firma, barkod, takip" width="100%">
</picture>

<p align="center">
  <a href="https://github.com/hamzadenizyilmaz/Kargonomi-Deskop/releases/latest"><img src="https://img.shields.io/github/v/release/hamzadenizyilmaz/Kargonomi-Deskop?label=s%C3%BCr%C3%BCm&color=1d4ed8" alt="Son sürüm"></a>
  <a href="https://github.com/hamzadenizyilmaz/Kargonomi-Deskop/releases"><img src="https://img.shields.io/github/downloads/hamzadenizyilmaz/Kargonomi-Deskop/total?label=indirme&color=1d4ed8" alt="İndirme sayısı"></a>
  <img src="https://img.shields.io/badge/Windows-10%20ve%2011-1d4ed8" alt="Windows 10 ve 11">
  <img src="https://img.shields.io/badge/.NET-10-1d4ed8" alt=".NET 10">
  <a href="LICENSE"><img src="https://img.shields.io/badge/lisans-GPL--3.0-1d4ed8" alt="GPL-3.0"></a>
</p>

<p align="center">
  <a href="https://github.com/hamzadenizyilmaz/Kargonomi-Deskop/releases/latest"><b>İndir</b></a> |
  <a href="#kurulum">Kurulum</a> |
  <a href="#özellikler">Özellikler</a> |
  <a href="#ekranlar">Ekranlar</a> |
  <a href="#güvenlik">Güvenlik</a> |
  <a href="#sorun-giderme">Sorun giderme</a> |
  <a href="#derleme">Derleme</a>
</p>

Kargonomi hesabınızla çalışan Windows uygulaması. Gönderi açar, kargo firmalarının fiyatlarını yan yana gösterir, barkodu yazıcıya gönderir. Kargonomi API anahtarı gerekir.

Bağımsız bir projedir, Kargonomi'nin resmî ürünü değildir.

## Nasıl çalışır

<img src="KargonomiDesktop/Assets/readme/tanitim.gif" alt="Yeni gönderi açma, kargo firması seçme ve barkod yazdırma" width="100%">

Kayıttaki alıcı, firma ve fiyatlar örnektir.

## Kurulum

1. [Son sürüm](https://github.com/hamzadenizyilmaz/Kargonomi-Deskop/releases/latest) sayfasından `Kargonomi-Setup.exe` dosyasını indirip çalıştırın.
2. Uygulamada **API Anahtarı Tanımla** düğmesine basın.
3. Kargonomi panelinden aldığınız anahtarı yapıştırın.

| Gereksinim | Değer |
|---|---|
| İşletim sistemi | Windows 10 1809 veya üzeri, 64 bit |
| Yönetici yetkisi | Gerekmez |
| .NET | Paketin içinde gelir |
| WebView2 | Eksikse kurulum Microsoft'tan indirir |

Kurmadan kullanmak için `Kargonomi-Portable.zip` dosyasını açıp `Kargonomi.Desktop.exe` dosyasını çalıştırın. Bu pakette WebView2 bilgisayarda yüklü olmalıdır.

> [!WARNING]
> Kurulum dosyasında kod imzası yok, SmartScreen uyarı verebilir. Dosyayı yalnızca bu deponun sürüm sayfasından indirin ve özetini karşılaştırın:
>
> ```powershell
> Get-FileHash .\Kargonomi-Setup.exe -Algorithm SHA256
> ```
>
> Çıkan değer, aynı sayfadaki `SHA256SUMS.txt` içindekiyle aynı olmalıdır.

2.5.0 kullanıyorsanız onu ayrıca kaldırın. Eski ayarlar ve API anahtarı yeni sürüme geçmez.

## Özellikler

| Bölüm | Yapabildikleriniz |
|---|---|
| **Dashboard** | Gönderi sayıları, durum dağılımı, son gönderiler ve bakiye |
| **Gönderiler** | Numara, alıcı, takip veya sipariş numarasıyla arama; durum, firma, depo ve tarih filtresi; CSV ve Excel dışa aktarma |
| **Yeni Gönderi** | Depodan veya farklı göndericiden gönderi açma, birden fazla paket, otomatik taslak |
| **Fiyat Karşılaştırma** | Firmaları fiyata göre görme ve seçme. KDV dahil ve hariç teklifler ayrı değerlendirilir |
| **Barkod** | Önizleme, PDF kaydetme, tek seferde 50 gönderiye kadar yazdırma |
| **Depolar** | Listeleme, yeni depo ekleme, varsayılan depo seçme |
| **Lokasyonlar** | İl ve ilçeleri API numaralarıyla görme |
| **Webhook** | Ekleme, düzenleme ve silme |
| **Tanılama** | Son istekler, gecikme, hata kodları ve kişisel veri içermeyen rapor |
| **Ayarlar** | Açık ve koyu tema, zaman aşımı, yazıcı ve barkod tercihleri |

### Kısayollar

| Tuş | İşlem |
|---|---|
| `Ctrl` + `N` | Yeni gönderi |
| `Ctrl` + `F` | Gönderilerde ara |
| `F5` | Yenile |

### Aynı gönderi iki kez açılmaz

Bağlantı tam gönderi oluşturulurken koparsa kaydın açılıp açılmadığı belli olmaz. Uygulama bu durumda isteği kendiliğinden tekrarlamaz.

```mermaid
flowchart LR
    A[Gönderi Oluştur] --> B[İstek bilgisayara kaydedilir]
    B --> C{Yanıt geldi mi?}
    C -- Evet --> D[Gönderi açıldı]
    C -- Hayır --> E[Sonucu belirsiz olarak bekler]
    E -- Kontrol Et --> F[Kargonomi'deki kayıtlarla eşleştirilir]
    F -- Bulundu --> D
    F -- Bulunamadı --> G[Karar kullanıcıya bırakılır]
```

## Ekranlar

<table>
  <tr>
    <td width="50%"><img src="KargonomiDesktop/Assets/readme/dashboard.png" alt="Dashboard"><br><b>Dashboard</b></td>
    <td width="50%"><img src="KargonomiDesktop/Assets/readme/gonderiler.png" alt="Gönderiler"><br><b>Gönderiler</b></td>
  </tr>
  <tr>
    <td><img src="KargonomiDesktop/Assets/readme/ozet.png" alt="Gönderi özeti"><br><b>Gönderi özeti</b></td>
    <td><img src="KargonomiDesktop/Assets/readme/fiyat.png" alt="Fiyat karşılaştırma"><br><b>Fiyat karşılaştırma</b></td>
  </tr>
  <tr>
    <td><img src="KargonomiDesktop/Assets/readme/barkod.png" alt="Barkod"><br><b>Barkod</b></td>
    <td><img src="KargonomiDesktop/Assets/readme/koyu.png" alt="Koyu tema"><br><b>Koyu tema</b></td>
  </tr>
</table>

Ekranlardaki veriler örnektir.

## Güvenlik

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="KargonomiDesktop/Assets/readme/anahtar-koyu.svg">
  <img src="KargonomiDesktop/Assets/readme/anahtar-acik.svg" alt="API anahtarı C# tarafında kalır, arayüze gönderilmez" width="100%">
</picture>

- API anahtarı ayrı bir Windows penceresinde girilir ve Windows hesabınıza bağlı olarak (DPAPI) şifrelenir.
- Anahtar yalnızca `https://app.kargonomi.com.tr` adresine gider. Yönlendirmeler izlenmez.
- Taslaklar diskte şifreli durur.
- Uygulama bilgisayarda ağ portu açmaz.

Açık bildirmek için [SECURITY.md](SECURITY.md) dosyasına bakın.

<details>
<summary><b>Veriler nerede durur</b></summary>

<br>

| Konum | İçerik |
|---|---|
| `%LOCALAPPDATA%\Kargonomi Desktop\Data` | Ayarlar, şifreli API anahtarı, taslaklar, il ve ilçe önbelleği |
| `%LOCALAPPDATA%\Kargonomi Desktop\Logs` | Günlükler. 14 gün saklanır, süre Ayarlar'dan değişir |

Uygulamayı kaldırırken bu klasörün silinip silinmeyeceği sorulur.

</details>

## Sorun giderme

Hata ekranında `KGD-` ile başlayan bir kod görünür. En sık karşılaşılanlar:

| Kod | Anlamı | Çözüm |
|---|---|---|
| `KGD-AUTH-002` | API anahtarı geçersiz | Kargonomi panelinden yeni anahtar alın, **Ayarlar > Anahtarı Değiştir** ile girin |
| `KGD-NET-002` | Bağlantı kurulamadı | DNS, güvenlik duvarı ve proxy ayarlarını kontrol edin |
| `KGD-NET-003` | İstek zaman aşımına uğradı | Süreyi Ayarlar'dan artırın, en fazla 120 saniye |
| `KGD-API-005` | İşlem sonucu doğrulanamadı | Yeni gönderide üstteki uyarıdan **İncele > Kontrol Et** yolunu izleyin, gönderiyi yeniden açmayın |
| `KGD-SHP-008` | Gönderi durumu bu işleme uygun değil | Listeyi yenileyip gönderinin durumuna bakın |
| `KGD-PRT-001` | Yazıcı bulunamadı | Yazıcının Windows'ta kurulu ve açık olduğunu kontrol edin |

80 kodun tamamı [Erorr_Code.md](Erorr_Code.md) dosyasında.

Hata bildirirken **Tanılama** ekranındaki raporu ekleyin: [yeni kayıt aç](https://github.com/hamzadenizyilmaz/Kargonomi-Deskop/issues/new). API anahtarı veya müşteri bilgisi yazmayın.

## Derleme

.NET SDK 10.0.400, Node.js 22.12 ve PowerShell 7 veya üzeri gerekir.

```powershell
git clone https://github.com/hamzadenizyilmaz/Kargonomi-Deskop.git
cd Kargonomi-Deskop
dotnet run --project KargonomiDesktop
```

Visual Studio için `Kargonomi.Desktop.sln` dosyasını açın. İlk derleme npm paketlerini de kurar.

Kurulum dosyası ve taşınabilir paket:

```powershell
./KargonomiDesktop/Installer/build.ps1
```

Çıktılar `artifacts/release` klasörüne yazılır.

<details>
<summary><b>Klasörler</b></summary>

<br>

| Klasör | İçerik |
|---|---|
| `Api` | Kargonomi API istemcisi |
| `Bridge`, `DTOs` | C# ile React arasındaki mesajlar |
| `Services`, `Validation` | İş kuralları |
| `Models`, `Helpers`, `Errors` | Ortak türler |
| `Storage`, `Security`, `Logging` | SQLite, API anahtarı, günlük |
| `Printing`, `Updates` | Barkod yazdırma, güncelleme |
| `Shell`, `Hosting` | WPF penceresi ve başlangıç |
| `WebUI` | React arayüzü |
| `Installer` | Paketleme betiği ve Inno Setup dosyası |
| `Assets` | Simge, logolar ve bu sayfanın görselleri |

</details>

<details>
<summary><b>Kullanılan API uçları</b></summary>

<br>

| Yöntem | Uç |
|---|---|
| `GET` | `/user/credit` |
| `GET` `POST` | `/shipments` |
| `GET` `PUT` `PATCH` `DELETE` | `/shipments/{id}` |
| `POST` | `/shipments/cancel` |
| `GET` | `/shipments/{id}/barcode` |
| `GET` | `/shipment-price-comparison/{id}` |
| `POST` | `/confirm-shipping-price` |
| `GET` `POST` | `/warehouses` |
| `GET` | `/states` |
| `GET` | `/cities/{stateId}` |
| `GET` `POST` | `/webhooks` |
| `GET` `PUT` `DELETE` | `/webhooks/{id}` |

Okuma istekleri bağlantı hatasında en fazla üç kez denenir. Kayıt değiştiren istekler tekrarlanmaz.

[Kargonomi API belgeleri](https://www.kargonomi.com.tr/help/api-dokumantasyonu/kargonomi-api/)

</details>

<details>
<summary><b>Güncelleme paketini imzalama</b></summary>

<br>

Uygulama yeni sürümü her durumda bildirir. İçeriden kurulum, paket ECDSA P-256 anahtarıyla imzalandığında açılır. Anahtar dosyasının yolunu `KARGONOMI_UPDATE_KEY` değişkenine verip `build.ps1` betiğini çalıştırın. Anahtarı depoya koymayın.

</details>

<details>
<summary><b>Kod eklerken</b></summary>

<br>

- Yeni köprü işlemi: `Bridge/BridgeOperations.cs` ve `WebUI/app/lib/contracts.ts` birlikte değişir.
- Yeni hata kodu: `Errors`, `WebUI/app/lib/errors.ts` ve [Erorr_Code.md](Erorr_Code.md) dosyalarına eklenir.
- C# uyarıları hata sayılır. Arayüz için `npm run lint` ve `npm run typecheck` çalıştırın.

</details>

## Geliştiriciler

[Hamza Deniz Yılmaz](https://github.com/hamzadenizyilmaz) ve [Beyza Gül](https://github.com/beyzagul02). [Bilhost](https://www.bilhost.com/) destekler.

[Değişiklikler](CHANGELOG.md) | [Davranış kuralları](CODE_OF_CONDUCT.md) | [GPL-3.0 lisansı](LICENSE)
