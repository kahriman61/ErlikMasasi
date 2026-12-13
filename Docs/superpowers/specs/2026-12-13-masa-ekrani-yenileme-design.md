# Masa ekranı yenileme (kısa tasarım)

**Neden:** Masa ekranı düz siyah kutular, cart portre zeminleri ve hareketsiz bir sahne yüzünden kötü duruyor; oyuncu "Erlik'in yeraltında, onun masasında oturuyorum" hissini almalı. Kodla sentezlenen sesler oyuncak gibi.

**Hedefler**
- Kat beyi masanın karşısında: üst ortada, tahtın önünde, kızıl güneş başının üstünde hale gibi.
- Siyah kutular yerine yarı saydam, kemik/tamga süslü 9-dilim çerçeveler (kodla çizilir, paletten çıkılmaz).
- Zarlar keçenin ortasında; tur puanı altın renkte zarların altında.
- Arka efektler: mum/mangal ışığı titrer, güneş nabız atar, duman ve toz süzülür.
- Ön efektler: kenar karartması, yükselen kor kıvılcımları, batınca sarsıntı + kızıl flaş, sıcak zarda altın kıvılcım, Erlik hilesinde kızıl dalga, sıra kimdeyse portresinin parıltısı.
- Sesler: CC0 paketlerden gerçek kayıtlar (ayrı adım, indirmeden önce liste onaylanır).

**Hedef dışı:** Harita ve modal ekranlarının yeniden tasarımı; yeni AI görselleri (SpriteCook yetkisiz, Aseprite kurulu değil).

**Kısıtlar:** 480x270 sanal piksel, tam sayı konumlar, Art Bible paleti; iPhone'da düğmeler parmak boyunda; Core mantığına dokunulmaz.

**Yaklaşımlar**
1. *Kodla çizilen çerçeve + uGUI parçacıkları (seçilen):* mevcut PixelArt/PixelUi düzenine uyar, yeni varlık gerektirmez, piksel keskinliği korunur.
2. Unity ParticleSystem + URP 2D ışıklar: daha zengin ama ScreenSpaceOverlay kanvasla karışmaz, piksel ızgarasını bozar.
3. AI ile yeni çerçeve/arka plan görselleri: daha süslü olabilir ama şu an üretim araçları bağlı değil.

**Yapı:** `Pixel/MasaFx.cs` (arka + ön katman, flaş, patlama API'si), `PixelArt.BoneFrame/Vignette`, `MasaController.BuildUi` yeni düzen ve olay kancaları.
