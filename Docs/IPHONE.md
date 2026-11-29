# Erlik'in Masası'nı iPhone'a kurmak (Mac olmadan)

Windows'ta Unity iPhone için yalnızca bir Xcode projesi üretebilir; onu uygulamaya (.ipa) çevirmek Mac'teki
Xcode'u gerektirir. Bu yüzden derleme GitHub'ın ücretsiz sunucularında yapılır, kurulumu ise bilgisayardaki
yükleyici (Sideloadly, AltStore vb.) kendi Apple hesabınla yapar. Uygulama hiçbir yerde yayınlanmaz.

## Bir kerelik hazırlık

1. **GitHub deposu.** github.com'da bir hesap aç ve yeni, **özel (private)** bir depo oluştur (README eklemeden).
   Projeyi bu depoya gönder (`git remote add origin <adres>` ve `git push -u origin main`).
2. **Unity lisansı için sırlar.** Deponun *Settings > Secrets and variables > Actions* sayfasında üç sır ekle:
   - `UNITY_EMAIL`: Unity hesabının e-postası
   - `UNITY_PASSWORD`: Unity hesabının şifresi
   - `UNITY_LICENSE`: `C:\ProgramData\Unity\Unity_lic.ulf` dosyasının **tüm içeriği** (Not Defteri ile aç, kopyala)

   Bu dosya yoksa: Unity Hub'ı aç, *Ayarlar (dişli) > Licenses > Add > Get a free personal license* ile kişisel
   lisansı ekle; dosya genelde o zaman oluşur. Yeni lisans sistemi bazen yalnızca
   `%LOCALAPPDATA%\Unity\licenses\UnityEntitlementLicense.xml` yazar; o dosya bilgisayara bağlıdır ve sunucuda çalışmaz.
   `.ulf` hiç oluşmazsa B planı: Xcode projesi bu bilgisayarda üretilir (Unity'ye iOS modülü kurulur), GitHub'daki Mac
   sunucusu yalnızca .ipa'ya çevirir.

   Bu bilgileri yalnızca sen, GitHub'ın sır alanına girersin; başka bir yere yazma.

## Her derlemede

1. Depoda *Actions > iPhone (.ipa) > Run workflow* düğmesine bas.
2. İki iş sırayla çalışır (toplam yaklaşık 20-30 dakika): Unity → Xcode projesi, sonra Xcode → .ipa.
3. Bitince çalışmanın sayfasındaki *Artifacts* bölümünden **ErlikMasasi-ipa** dosyasını indir ve zip'ten çıkar.

## Telefona kurmak

1. iPhone'u kabloyla bilgisayara bağla, yükleyiciyi (ör. Sideloadly) aç.
2. `ErlikMasasi.ipa` dosyasını yükleyiciye sürükle, Apple ID'ni gir, *Start*.
3. iPhone'da:
   - *Ayarlar > Gizlilik ve Güvenlik > Geliştirici Modu*'nu aç (ilk kez, telefon yeniden başlar).
   - *Ayarlar > Genel > VPN ve Aygıt Yönetimi*'nde Apple ID'ne güven.

Ücretsiz Apple ID ile imzalanan uygulama **7 gün** çalışır; sonra yükleyiciyle yeniden kur (kayıtların silinmez).

## Notlar

- GitHub'da özel depolarda Mac sunucusu dakikaları sınırlıdır (ücretsiz planda ayda yaklaşık 200 Mac dakikası); bir derleme
  10-15 Mac dakikası tutar.
- Oyun telefonda yalnızca yatay açılır, çentiğe göre güvenli alana yerleşir. Haritada bir düğüme ilk dokunuş bilgisini
  gösterir, ikinci dokunuş oraya gider.
