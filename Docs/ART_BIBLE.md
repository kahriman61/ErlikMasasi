# Erlik'in Masası · Art Bible

**Stil:** 16-bit pixel art, 480x270 sanal piksel, tam sayı ölçekle büyür, filtreleme yok (point). Karanlık yeraltı salonu; ışık yalnızca mumlardan ve Erlik'in kızıl güneşinden gelir. Türk-Altay şaman motifleri (tamgalar, davul, kemik).

**Palet:** Aşağıdaki 16 renk dışına çıkılmaz. UI ve kod renkleri `Assets/Scripts/Game/UI/Theme.cs` ile aynıdır.

| Rol | Hex | Kullanım |
|---|---|---|
| Gece | `#0d0b0a` | En koyu gölge, dış çerçeve |
| Duman | `#141110` | Ekran zemini |
| Taş koyu | `#1b1716` | Panel |
| Taş | `#353029` | Panel kenarı, çizgiler |
| Demir | `#5f574f` | Metal, pasif öğe |
| Kül | `#a39a8e` | İkincil yazı |
| Kemik | `#efebe3` | Zar yüzü, ana yazı |
| Mürekkep | `#1d1817` | Zar noktası, kontur |
| Keçe | `#2a1a19` | Masa örtüsü |
| Kan | `#a3192a` | Erlik, tehlike, boss vurgusu |
| Kor | `#e85a66` | Ana vurgu, AT düğmesi |
| Kızıl güneş | `#e0505c` | Işık kaynağı, parıltı |
| Altın | `#c9b98d` | Kut (para), ödül |
| Ülgen turkuazı | `#3fb8a0` | Kam, Ak, BAS düğmesi |
| Turkuaz koyu | `#1f7f6d` | Turkuaz gölgesi |
| Yosun | `#232a20` | Bataklık, doğa |

**Kurallar**
- Kontur: karakterlerde 1 piksel `#0d0b0a`; zarlarda `#1d1817`.
- Işık sol üstten; mum ışığı sıcak (kor/altın), gölgeler soğuk (taş/duman).
- Kam her zaman turkuaz, Erlik ve oğulları kan/kor tonlarında.
- AI üretimleri bu paletle (`colors`) istenir; zarlar ve yazı kodla çizilir.
