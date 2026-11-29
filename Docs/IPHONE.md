# Erlik'in Masası'nı iPhone'a kurmak (Mac olmadan)

Windows'ta Unity iPhone için bir Xcode projesi üretebilir; onu uygulamaya (.ipa) çevirmek Mac'teki Xcode'u
gerektirir. Bu yüzden:

1. **Xcode projesi bu bilgisayarda** üretilir (Unity'de iOS Build Support modülü kurulu).
2. Proje sıkıştırılıp GitHub'daki `ios-xcode` dalına parça parça gönderilir.
3. **GitHub'ın Mac sunucusu** projeyi imzasız derleyip `ErlikMasasi.ipa` üretir (Unity lisansı gerekmez).
4. Bilgisayardaki yükleyici (Sideloadly, AltStore vb.) .ipa'yı **kendi Apple hesabınla** imzalayıp kabloyla kurar.

Uygulama hiçbir mağazada yayınlanmaz.

## Her yeni sürümde

1. Unity'de menüden **Erlik > iPhone Xcode projesi üret** (çıktı: `Builds/iOS`, git dışında).
2. PowerShell'de proje klasöründe:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tools/push-ios-xcode.ps1
   ```

   Bu, `ios-xcode` dalını tek commit olarak yeniden yazar ve GitHub'da derlemeyi kendiliğinden başlatır.
3. GitHub'da *Actions > iPhone (.ipa)* çalışmasının bitmesini bekle (yaklaşık 10-20 dakika).
4. Çalışmanın sayfasındaki *Artifacts* bölümünden **ErlikMasasi-ipa**'yı indir, zip'ten çıkar.

## Telefona kurmak

1. iPhone'u kabloyla bilgisayara bağla, yükleyiciyi aç.
2. `ErlikMasasi.ipa`'yı yükleyiciye sürükle, Apple ID'ni gir, başlat.
3. iPhone'da ilk kez:
   - *Ayarlar > Gizlilik ve Güvenlik > Geliştirici Modu*'nu aç (telefon yeniden başlar).
   - *Ayarlar > Genel > VPN ve Aygıt Yönetimi*'nde Apple ID'ne güven.

Ücretsiz Apple ID ile imzalanan uygulama **7 gün** çalışır; sonra yükleyiciyle yeniden kur (kayıtların silinmez).

## Notlar

- Depo herkese açıksa `ios-xcode` dalındaki derlenmiş oyun da herkese açıktır. Özel yapmak için:
  *Settings > General > Danger Zone > Change visibility*. Özel depolarda Mac sunucu dakikaları sınırlıdır
  (ücretsiz planda ayda yaklaşık 200 Mac dakikası; bir derleme 10-20 dakika).
- Oyun telefonda yalnızca yatay açılır ve çentiğe göre güvenli alana yerleşir. Haritada bir düğüme ilk dokunuş
  bilgisini gösterir, ikinci dokunuş oraya gider.
