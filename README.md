# Erlik'in Masası

Tavla ve Joker sistemli, Türk mitolojisi temalı roguelike zar oyunu. Bir kam, Erlik Han'ın dokuz katlı yeraltına iner, her katın beyini tavlada yener ve en dipte Erlik'le son masaya oturur.

- Unity 6000.3.10f1 · URP 2D
- Hikâye ve tasarım: `Erlik'in Masası · Hikâye ve Gidişat Brifi` (Sürüm 1)

## Kod yapısı

Oyun mantığı saf C#'tır (`ErlikMasasi.Core`, Unity'ye bağımlı değil). Görsel katman bu API'yi kullanır.

| Klasör | İçerik |
|---|---|
| `Assets/Scripts/Core/Tavla` | Tahta, yasal hamle üretimi, maç akışı, bot, 9 kat beyi + Erlik'in hileleri |
| `Assets/Scripts/Core/Story` | Karma (Ak ↔ Kara), bayraklar, yakınlık, şart/etki, diyalog, sonlar, olaylar |
| `Assets/Scripts/Core/Map` | Dallanan kat haritası üretimi (karmaya duyarlı) ve gezinme |
| `Assets/Scripts/Core/Run` | Bir run'ın durumu: kat, can, Kut, Joker slotları, ölüm ve meta |
| `Assets/Scripts/Core/Content` | Brifteki içerik: kat beyleri, 4 konuşma, 6 son |
| `Assets/Tests/EditMode` | Kurallar, hileler, harita ve sonlar için testler |

## Testler

```
unity test . --mode EditMode
```
