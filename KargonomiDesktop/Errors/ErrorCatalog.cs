using System.Collections.Frozen;
using Microsoft.Extensions.Logging;

namespace KargonomiDesktop.Errors;

public static class ErrorCatalog
{
    public static IReadOnlyList<ErrorDefinition> All { get; } =
    [
        new(ErrorCodes.ApiKeyMissing, "API anahtarı tanımlanmadı.", "API anahtarını tanımlayın.", Level: LogLevel.Information),
        new(ErrorCodes.ApiKeyInvalid, "API anahtarı geçersiz.", "API anahtarını değiştirin."),
        new(ErrorCodes.AccessDenied, "Erişim reddedildi.", "Hesap yetkinizi kontrol edin."),
        new(ErrorCodes.ApiKeyStoreFailed, "API anahtarı kaydedilemedi.", "Tekrar deneyin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.ApiKeyUnreadable, "Kayıtlı API anahtarı okunamadı.", "API anahtarını yeniden girin.", Level: LogLevel.Error),
        new(ErrorCodes.NoInternet, "İnternet bağlantısı yok.", "Bağlantınızı kontrol edin.", Retryable: true),
        new(ErrorCodes.ConnectionFailed, "Bağlantı kurulamadı.", "Bağlantınızı kontrol edip tekrar deneyin.", Retryable: true),
        new(ErrorCodes.RequestTimeout, "İstek zaman aşımına uğradı.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.SecureConnectionFailed, "Güvenli bağlantı kurulamadı.", "Sistem saatini ve ağınızı kontrol edin.", Level: LogLevel.Error),
        new(ErrorCodes.ProxyFailed, "Proxy bağlantısı kurulamadı.", "Proxy ayarlarını kontrol edin.", Retryable: true),
        new(ErrorCodes.ApiFailed, "API isteği başarısız.", "Bilgileri kontrol edin.", Level: LogLevel.Error),
        new(ErrorCodes.ApiInvalidResponse, "Geçersiz API yanıtı.", "Tekrar deneyin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.ApiRateLimited, "İstek sınırı aşıldı.", "Bir süre sonra tekrar deneyin.", Retryable: true),
        new(ErrorCodes.ApiUnavailable, "Servis geçici olarak kullanılamıyor.", "Bir süre sonra tekrar deneyin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.ApiOutcomeUnknown, "İşlem sonucu doğrulanamadı.", "Tekrar göndermeden önce sonucu kontrol edin.", Level: LogLevel.Error),
        new(ErrorCodes.ApiNotFound, "Kayıt bulunamadı.", "Listeyi yenileyin."),
        new(ErrorCodes.ApiRejected, "API bilgileri kabul etmedi.", "İşaretli alanları düzeltin."),
        new(ErrorCodes.RequiredFields, "Zorunlu alanları doldurun.", "İşaretli alanları doldurun.", Level: LogLevel.Information),
        new(ErrorCodes.InvalidPhone, "Telefon numarası geçersiz.", "10 haneli numara girin.", Level: LogLevel.Information),
        new(ErrorCodes.InvalidEmail, "E-posta adresi geçersiz.", "E-posta adresini düzeltin.", Level: LogLevel.Information),
        new(ErrorCodes.InvalidAddress, "Adres bilgileri geçersiz.", "Adresi kontrol edin.", Level: LogLevel.Information),
        new(ErrorCodes.InvalidCity, "İlçe bilgisi geçersiz.", "İl ve ilçeyi yeniden seçin."),
        new(ErrorCodes.InvalidPackages, "Paket bilgileri geçersiz.", "Paket ve desi değerlerini kontrol edin.", Level: LogLevel.Information),
        new(ErrorCodes.InvalidTaxNumber, "Vergi numarası geçersiz.", "10 veya 11 hane girin.", Level: LogLevel.Information),
        new(ErrorCodes.InvalidName, "Ad bilgisi geçersiz.", "Ad ve soyadı kontrol edin.", Level: LogLevel.Information),
        new(ErrorCodes.InvalidInput, "Girilen bilgiler geçersiz.", "İşaretli alanı düzeltin.", Level: LogLevel.Information),
        new(ErrorCodes.ShipmentsLoadFailed, "Gönderiler yüklenemedi.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.ShipmentCreateFailed, "Gönderi oluşturulamadı.", "Bilgileri kontrol edin."),
        new(ErrorCodes.ShipmentUpdateFailed, "Gönderi güncellenemedi.", "Bilgileri kontrol edin."),
        new(ErrorCodes.ShipmentCancelFailed, "Gönderi iptal edilemedi.", "Gönderi durumunu kontrol edin."),
        new(ErrorCodes.ShipmentDeleteFailed, "Gönderi silinemedi.", "Gönderi durumunu kontrol edin."),
        new(ErrorCodes.ShipmentNotFound, "Gönderi bulunamadı.", "Gönderi numarasını kontrol edin."),
        new(ErrorCodes.ShipmentBusy, "Gönderi işlemi devam ediyor.", "İşlemin bitmesini bekleyin.", Level: LogLevel.Information),
        new(ErrorCodes.ShipmentStatusNotAllowed, "Gönderi durumu bu işleme uygun değil.", "Gönderi durumunu kontrol edin."),
        new(ErrorCodes.PricesFailed, "Fiyat bilgileri alınamadı.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.NoValidPrice, "Geçerli fiyat bulunamadı.", "Başka bir kargo firması seçin."),
        new(ErrorCodes.CarrierSelectFailed, "Kargo firması seçilemedi.", "Gönderi durumunu kontrol edin."),
        new(ErrorCodes.PriceChanged, "Fiyat bilgisi değişti.", "Yeni fiyatı kontrol edin.", Level: LogLevel.Information),
        new(ErrorCodes.BarcodeFailed, "Barkod alınamadı.", "Bir süre sonra tekrar deneyin.", Retryable: true),
        new(ErrorCodes.BarcodeInvalid, "Barkod dosyası geçersiz.", "Barkodu yeniden alın.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.PrinterNotFound, "Yazıcı bulunamadı.", "Yazıcı seçin."),
        new(ErrorCodes.PrintStartFailed, "Yazdırma başlatılamadı.", "Yazıcıyı kontrol edin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.PrintCancelled, "Yazdırma iptal edildi.", "Gerekirse yeniden yazdırın.", Level: LogLevel.Information, Retryable: true),
        new(ErrorCodes.PrinterAccessFailed, "Yazıcıya erişilemedi.", "Yazıcı bağlantısını kontrol edin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.WarehousesFailed, "Depolar yüklenemedi.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.WarehouseCreateFailed, "Depo oluşturulamadı.", "Bilgileri kontrol edin."),
        new(ErrorCodes.StatesFailed, "İller yüklenemedi.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.CitiesFailed, "İlçeler yüklenemedi.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.WebhooksFailed, "Webhook listesi alınamadı.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.WebhookCreateFailed, "Webhook oluşturulamadı.", "Bilgileri kontrol edin."),
        new(ErrorCodes.WebhookUpdateFailed, "Webhook güncellenemedi.", "Bilgileri kontrol edin."),
        new(ErrorCodes.WebhookDeleteFailed, "Webhook silinemedi.", "Listeyi yenileyin."),
        new(ErrorCodes.InvalidWebhookUrl, "Webhook adresi geçersiz.", "Herkese açık bir https adresi girin."),
        new(ErrorCodes.CreditFailed, "Bakiye alınamadı.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.DatabaseUnavailable, "Yerel veriye erişilemedi.", "Uygulamayı yeniden başlatın.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.DatabaseWriteFailed, "Veriler kaydedilemedi.", "Disk alanını kontrol edin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.DatabaseMigrationFailed, "Veri güncellemesi başarısız.", "Uygulamayı güncelleyin.", Level: LogLevel.Critical),
        new(ErrorCodes.DatabaseCorrupted, "Yerel veri bozuk, yedeklendi.", "Bekleyen gönderileri kontrol edin.", Level: LogLevel.Error),
        new(ErrorCodes.SecurityCheckFailed, "Güvenlik doğrulaması başarısız.", "Uygulamayı yeniden başlatın.", Level: LogLevel.Error),
        new(ErrorCodes.OperationBlocked, "İşlem engellendi.", "İşlemi arayüzden yeniden başlatın.", Level: LogLevel.Error),
        new(ErrorCodes.ConfigLoadFailed, "Yapılandırma yüklenemedi.", "Ayarları kontrol edin."),
        new(ErrorCodes.ConfigSaveFailed, "Ayarlar kaydedilemedi.", "Değerleri kontrol edin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.UiFailed, "Ekran yüklenemedi.", "Tekrar deneyin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.ViewCrashed, "Arayüz yeniden başlatıldı.", "Son işlemi kontrol edin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.BridgeFailed, "Uygulama iletişimi başarısız.", "Tekrar deneyin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.BridgeInvalidRequest, "Geçersiz uygulama isteği.", "Uygulamayı yeniden başlatın.", Level: LogLevel.Error),
        new(ErrorCodes.StartupFailed, "Uygulama başlatılamadı.", "Uygulamayı yeniden kurun.", Level: LogLevel.Critical),
        new(ErrorCodes.SystemResourceFailed, "Sistem kaynağına erişilemedi.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.OperationCancelled, "İşlem iptal edildi.", "Gerekirse yeniden başlatın.", Level: LogLevel.Information, Retryable: true),
        new(ErrorCodes.UpdateCheckFailed, "Güncelleme kontrolü başarısız.", "Daha sonra tekrar deneyin.", Level: LogLevel.Information, Retryable: true),
        new(ErrorCodes.UpdateDownloadFailed, "Güncelleme indirilemedi.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.UpdateVerifyFailed, "Güncelleme doğrulanamadı.", "Güncellemeyi yayın sayfasından alın.", Level: LogLevel.Error),
        new(ErrorCodes.UpdateInstallFailed, "Güncelleme kurulamadı.", "Tekrar deneyin.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.SetupFailed, "Kurulum tamamlanamadı.", "Kurulumu yeniden çalıştırın.", Level: LogLevel.Error, Retryable: true),
        new(ErrorCodes.ComponentMissing, "Gerekli bileşen bulunamadı.", "Kurulumu yeniden çalıştırın.", Level: LogLevel.Critical),
        new(ErrorCodes.FileSaveFailed, "Dosya kaydedilemedi.", "Başka bir konum seçin.", Retryable: true),
        new(ErrorCodes.FileReadFailed, "Dosya okunamadı.", "Tekrar deneyin.", Retryable: true),
        new(ErrorCodes.ExportFailed, "Dışa aktarma başarısız.", "Başka bir konum seçin.", Retryable: true),
        new(ErrorCodes.CacheFailed, "Önbellek kullanılamadı.", "İşlem gerekmez.", Retryable: true),
        new(ErrorCodes.Unexpected, "Beklenmeyen bir hata oluştu.", "Tanılama raporu oluşturun.", Level: LogLevel.Error),
    ];

    private static readonly FrozenDictionary<string, ErrorDefinition> ByCode =
        All.ToFrozenDictionary(definition => definition.Code, StringComparer.Ordinal);

    public static ErrorDefinition Get(string code) =>
        ByCode.TryGetValue(code, out var definition)
            ? definition
            : throw new ArgumentException($"Katalogda olmayan hata kodu: {code}", nameof(code));

    public static bool Contains(string? code) => code is not null && ByCode.ContainsKey(code);
}
