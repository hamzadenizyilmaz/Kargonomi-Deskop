# Hata kodları

## API anahtarı

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-AUTH-001 | API anahtarı tanımlanmadı. | İlk kurulum yapılmadı veya anahtar kaldırıldı. | - | Anahtarı Ayarlar ekranından tanımlayın. |
| KGD-AUTH-002 | API anahtarı geçersiz. | Anahtar yanlış, iptal edilmiş veya süresi dolmuş. | 401 | Kargonomi panelinden geçerli anahtar alın. |
| KGD-AUTH-003 | Erişim reddedildi. | Hesabın bu işlem için yetkisi yok. | 403 | Hesap yetkilerini kontrol edin. |
| KGD-AUTH-004 | API anahtarı kaydedilemedi. | Disk dolu, izin yok ya da Windows profili sorunlu. | - | Disk alanını ve kullanıcı profilini kontrol edin. |
| KGD-AUTH-005 | Kayıtlı API anahtarı okunamadı. | Dosya bozuk veya başka bir Windows hesabına ait. | - | Anahtarı yeniden tanımlayın. |

## Ağ

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-NET-001 | İnternet bağlantısı yok. | Kablo, Wi-Fi veya VPN bağlantısı kesik. | - | Ağ bağlantısını kontrol edin. |
| KGD-NET-002 | Bağlantı kurulamadı. | DNS sorunu, güvenlik duvarı veya sunucuya erişilememesi. | - | DNS ve güvenlik duvarını kontrol edin. |
| KGD-NET-003 | İstek zaman aşımına uğradı. | Yavaş bağlantı veya geç yanıt veren sunucu. | 408 | Zaman aşımını Ayarlar ekranından artırın. |
| KGD-NET-004 | Güvenli bağlantı kurulamadı. | Geçersiz sertifika, araya giren cihaz veya yanlış sistem saati. | - | Sistem saatini ve ağ geçidini kontrol edin. |
| KGD-NET-005 | Proxy bağlantısı kurulamadı. | Proxy kapalı veya kimlik doğrulaması istiyor. | 407 | Windows proxy ayarlarını kontrol edin. |

## Kargonomi API

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-API-001 | API isteği başarısız. | İstek biçimi veya kayıt durumu API tarafından kabul edilmedi. | 400, 405, 409, 413, 415 | Tanılama kaydındaki durum kodunu inceleyin. |
| KGD-API-002 | Geçersiz API yanıtı. | API sözleşmesi değişti veya araya bir ağ geçidi girdi. | 200, 201, 204, 3xx | API belgelerindeki değişiklikleri kontrol edin. |
| KGD-API-003 | İstek sınırı aşıldı. | Kısa sürede çok fazla istek. | 429 | Retry-After süresi kadar bekleyin. |
| KGD-API-004 | Servis geçici olarak kullanılamıyor. | Sunucu arızası veya bakım. | 500, 502, 503, 504 | Servis durumunu kontrol edin. |
| KGD-API-005 | İşlem sonucu doğrulanamadı. | Zaman aşımı, bağlantı kopması veya 5xx yanıtı. | 2xx, 5xx | Kaydın durumunu API'den sorgulayın. |
| KGD-API-006 | Kayıt bulunamadı. | Kayıt silinmiş veya kimlik yanlış. | 404 | Listeyi yenileyin. |
| KGD-API-007 | API bilgileri kabul etmedi. | Alanlardan biri API doğrulamasını geçemedi. | 422 | Alan hatalarını düzeltin. |

## Form

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-VAL-001 | Zorunlu alanları doldurun. | Eksik form girişi. | - | Eksik alanları doldurun. |
| KGD-VAL-002 | Telefon numarası geçersiz. | 10 haneli değil veya harf içeriyor. | - | 5551234567 biçiminde girin. |
| KGD-VAL-003 | E-posta adresi geçersiz. | Eksik @ veya alan adı, ya da 255 karakterden uzun. | - | Adresi düzeltin. |
| KGD-VAL-004 | Adres bilgileri geçersiz. | 10 karakterden kısa veya 512 karakterden uzun. | - | Adresi düzeltin. |
| KGD-VAL-005 | İlçe bilgisi geçersiz. | İl değiştirildi veya kimlik değiştirildi. | - | İl ve ilçeyi yeniden seçin. |
| KGD-VAL-006 | Paket bilgileri geçersiz. | Paket yok ya da desi sıfır. | - | Paketleri düzeltin. |
| KGD-VAL-007 | Vergi numarası geçersiz. | Vergi no 10, TC no 11 haneli olmalı. | - | Numarayı düzeltin. |
| KGD-VAL-008 | Ad bilgisi geçersiz. | Soyad eksik veya ad 5 karakterden kısa. | - | Ad ve soyadı birlikte girin. |
| KGD-VAL-009 | Girilen bilgiler geçersiz. | Bir alan izin verilen sınırın dışında. | - | İşaretli alanı düzeltin. |

## Gönderi

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-SHP-001 | Gönderiler yüklenemedi. | Ağ, yetki veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-SHP-002 | Gönderi oluşturulamadı. | Doğrulama, ağ veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-SHP-003 | Gönderi güncellenemedi. | Doğrulama, ağ veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-SHP-004 | Gönderi iptal edilemedi. | Durum uygun değil veya servis hatası. | Tümü | Gönderi durumunu kontrol edin. |
| KGD-SHP-005 | Gönderi silinemedi. | Durum uygun değil veya servis hatası. | Tümü | Gönderi durumunu kontrol edin. |
| KGD-SHP-006 | Gönderi bulunamadı. | Kayıt silinmiş veya numara yanlış. | 404 | Gönderi numarasını kontrol edin. |
| KGD-SHP-007 | Gönderi işlemi devam ediyor. | Çift tıklama veya eşzamanlı işlem. | - | Süren işlemin bitmesini bekleyin. |
| KGD-SHP-008 | Gönderi durumu bu işleme uygun değil. | Gönderi kargoya verilmiş veya kapanmış. | - | Güncel durumu kontrol edin. |

## Fiyat

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-PRC-001 | Fiyat bilgileri alınamadı. | Ağ veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-PRC-002 | Geçerli fiyat bulunamadı. | Bölge kapsam dışı ya da teklif kalkmış. | - | Fiyatları yenileyin. |
| KGD-PRC-003 | Kargo firması seçilemedi. | Bakiye, durum veya servis hatası. | Tümü | Bakiye ve gönderi durumunu kontrol edin. |
| KGD-PRC-004 | Fiyat bilgisi değişti. | Kargo firması fiyatı güncelledi. | - | Yeni fiyatı kontrol edip yeniden onaylayın. |

## Barkod

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-BAR-001 | Barkod alınamadı. | Barkod henüz hazır değil veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-BAR-002 | Barkod dosyası geçersiz. | Bozuk, boş, çok büyük veya PDF olmayan içerik. | 200 | Barkodu yeniden alın. |

## Yazdırma

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-PRT-001 | Yazıcı bulunamadı. | Yazıcı kaldırılmış veya adı değişmiş. | - | Başka bir yazıcı seçin. |
| KGD-PRT-002 | Yazdırma başlatılamadı. | Sürücü veya kuyruk hatası. | - | Yazıcı kuyruğunu kontrol edin. |
| KGD-PRT-003 | Yazdırma iptal edildi. | Kullanıcı isteği. | - | Gerekirse yeniden yazdırın. |
| KGD-PRT-004 | Yazıcıya erişilemedi. | Yetki yok, yazıcı çevrimdışı ya da hizmet durmuş. | - | Yazdırma Biriktiricisi hizmetini kontrol edin. |

## Depo

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-WHS-001 | Depolar yüklenemedi. | Ağ veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-WHS-002 | Depo oluşturulamadı. | Doğrulama veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |

## İl ve ilçe

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-LOC-001 | İller yüklenemedi. | Ağ veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-LOC-002 | İlçeler yüklenemedi. | Ağ veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |

## Webhook

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-WHK-001 | Webhook listesi alınamadı. | Ağ veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-WHK-002 | Webhook oluşturulamadı. | Doğrulama veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-WHK-003 | Webhook güncellenemedi. | Doğrulama veya servis hatası. | Tümü | Ekrandaki ayrıntıya bakın. |
| KGD-WHK-004 | Webhook silinemedi. | Kayıt yok veya servis hatası. | Tümü | Listeyi yenileyin. |
| KGD-WHK-005 | Webhook adresi geçersiz. | Hatalı giriş. | - | Herkese açık https adresi girin. |

## Bakiye

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-BAL-001 | Bakiye alınamadı. | Ağ, yetki veya sözleşme hatası. | Tümü | Ekrandaki ayrıntıya bakın. |

## Yerel veri

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-DB-001 | Yerel veriye erişilemedi. | Dosya kilitli, izin yok ya da disk hatası. | - | Dosya izinlerini kontrol edin. |
| KGD-DB-002 | Veriler kaydedilemedi. | Disk dolu veya dosya salt okunur. | - | Disk alanını kontrol edin. |
| KGD-DB-003 | Veri güncellemesi başarısız. | Disk dolu veya dosya daha yeni bir sürüme ait. | - | Yedeği geri yükleyin veya uygulamayı güncelleyin. |
| KGD-DB-004 | Yerel veri bozuk, yedeklendi. | Ani kapanma veya disk hatası. | - | corrupt uzantılı yedeği inceleyin. |

## Güvenlik

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-SEC-001 | Güvenlik doğrulaması başarısız. | Beklenmeyen sayfa veya çerçeve. | - | Uygulamayı yeniden kurun. |
| KGD-SEC-002 | İşlem engellendi. | Değiştirilmiş arayüz isteği. | - | Tanılama kaydını inceleyin. |

## Ayarlar

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-CFG-001 | Yapılandırma yüklenemedi. | Ani kapanma veya elle düzenleme. | - | Yedeklenen ayar dosyasını inceleyin. |
| KGD-CFG-002 | Ayarlar kaydedilemedi. | Sınır dışı değer, disk veya izin hatası. | - | Değerleri ve disk alanını kontrol edin. |

## Arayüz

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-UI-001 | Ekran yüklenemedi. | Beklenmeyen veri veya kod hatası. | - | Ekranı yeniden yükleyin. |
| KGD-UI-002 | Arayüz yeniden başlatıldı. | Bellek yetersizliği veya WebView2 hatası. | - | WebView2 sürümünü güncelleyin. |

## Uygulama içi iletişim

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-IPC-001 | Uygulama iletişimi başarısız. | İşlem zaman aşımı veya köprü kapalı. | - | Uygulamayı yeniden başlatın. |
| KGD-IPC-002 | Geçersiz uygulama isteği. | Sürüm uyuşmazlığı veya değiştirilmiş mesaj. | - | Uygulamayı yeniden başlatın. |

## Sistem

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-SYS-001 | Uygulama başlatılamadı. | Bozuk kurulum veya erişilemeyen kullanıcı klasörü. | - | Uygulamayı onarın. |
| KGD-SYS-002 | Sistem kaynağına erişilemedi. | Kaynak başka bir uygulama tarafından kullanılıyor. | - | Tekrar deneyin. |
| KGD-SYS-003 | İşlem iptal edildi. | Kullanıcı isteği. | - | - |

## Güncelleme

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-UPD-001 | Güncelleme kontrolü başarısız. | Ağ hatası veya yayın bulunmaması. | Tümü | Yayın sayfasını kontrol edin. |
| KGD-UPD-002 | Güncelleme indirilemedi. | Ağ hatası veya disk dolu. | Tümü | Bağlantıyı ve disk alanını kontrol edin. |
| KGD-UPD-003 | Güncelleme doğrulanamadı. | Değiştirilmiş paket ya da imza anahtarı tanımsız. | - | Paketi resmî yayın sayfasından alın. |
| KGD-UPD-004 | Güncelleme kurulamadı. | İzin yok veya güvenlik yazılımı engelledi. | - | Kurulum dosyasını elle çalıştırın. |

## Kurulum

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-INS-001 | Kurulum tamamlanamadı. | Bağlantı yok, imza geçersiz veya kurulum iptal edildi. | - | Kurulum günlüğünü inceleyin. |
| KGD-INS-002 | Gerekli bileşen bulunamadı. | Bileşen kaldırılmış veya kurulum atlanmış. | - | WebView2 Runtime kurun. |

## Dosya

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-FILE-001 | Dosya kaydedilemedi. | İzin yok, disk dolu veya dosya açık. | - | Başka bir konum seçin. |
| KGD-FILE-002 | Dosya okunamadı. | Dosya kilitli veya izin yok. | - | Uygulamayı yeniden başlatın. |

## Dışa aktarma

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-EXP-001 | Dışa aktarma başarısız. | Dosya yazma hatası veya veri alınamaması. | Tümü | Ekrandaki ayrıntıya bakın. |

## Önbellek

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-CACHE-001 | Önbellek kullanılamadı. | Yerel veri hatası. | - | Önbelleği temizleyin. |

## Diğer

| Kod | Mesaj | Neden | HTTP | Çözüm |
|---|---|---|---|---|
| KGD-UNK-001 | Beklenmeyen bir hata oluştu. | Kod hatası veya öngörülmeyen ortam durumu. | - | Tanılama raporunu inceleyin. |
