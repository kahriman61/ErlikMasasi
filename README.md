# Erlik'in Masası

Joker sistemli, Türk mitolojisi temalı roguelike zar oyunu. Bir kam, Erlik Han'ın dokuz katlı yeraltına iner, her katın beyini zarda yener ve en dipte Erlik'le son masaya oturur.

> Not: Hikâye brifinde geçen "tavla" ifadeleri yanlışlıkla karışmıştır; oyunun tavla ile ilgisi yoktur.

- Unity 6000.3.10f1 · URP 2D
- Hikâye ve tasarım: `Erlik'in Masası · Hikâye ve Gidişat Brifi` (Sürüm 1)

## Kod yapısı

Oyun mantığı saf C#'tır (`ErlikMasasi.Core`, Unity'ye bağımlı değil). Görsel katman bu API'yi kullanır.

## Masa: bas-kalk

6 zar atılır, puanlı zarlardan en az biri kenara ayrılır; kalanlar yeniden atılır ya da puan basılır. Puansız atış = batma, tur puanı gider. 6 zarın hepsi puan yaparsa 6 zar yeniden atılır. Kat beyine karşı hedef puana önce ulaşan kazanır.

Puanlar: tek 1 = 100, tek 5 = 50, üçlü = yüz × 100 (1'ler 1000), dörtlü ×2, beşli ×4, altılı ×8, kent 1500, üç çift 1500, iki üçlü 2500.

| Klasör | İçerik |
|---|---|
| `Assets/Scripts/Core/Zar` | Bas-kalk puanlaması, masa (maç) akışı, bot, 9 kat beyi + Erlik'in hileleri |
| `Assets/Scripts/Core/Story` | Karma (Ak ↔ Kara), bayraklar, yakınlık, şart/etki, diyalog, sonlar, olaylar |
| `Assets/Scripts/Core/Map` | Dallanan kat haritası üretimi (karmaya duyarlı) ve gezinme |
| `Assets/Scripts/Core/Run` | Bir run'ın durumu: kat, can, Kut, Joker slotları, ölüm ve meta |
| `Assets/Scripts/Core/Content` | Brifteki içerik: kat beyleri, 4 konuşma, 6 son |
| `Assets/Tests/EditMode` | Puanlama, hileler, hikâye, harita ve sonlar için testler |

## Testler

```
unity test . --mode EditMode
```
