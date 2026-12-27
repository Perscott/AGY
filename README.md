# Seven Embers — Bölüm I: Öfke (Wrath) Unity Projesi

*Seven Embers (Yedi Ocak)*, saf beceriye dayalı **deflect**, **4 yönlü kaydırma (swipe) kaçınma**, **Sekiro tarzı faz küreli boss'lar**, **20 aşamalı dallanan sefer haritası** ve **öldürülen Günah'lardan kazanılan kalıcı güçler** üzerine kurulu yatay (Landscape) 3D aksiyon oyunudur.

Bu sürüm **1. Günah: Öfke (Wrath)** dikey dilimini (Vertical Slice) eksiksiz içerir:
- **20 Aşamalı Öfke Sefer Haritası:** Seçimli dallar, Sönük Ocak dinlenme/yadigâr yükseltme durakları, Elit Sınavlar, **10. Aşama Mini-Boss (*Demir Gardiyan*)**, **20. Aşama 2 Fazlı Günah Boss'u (*Öfke — Zincir Kıran Kızıl Oni*)**.
- **7 Hikâye-Uyumlu Stilize 3D Karakter Prefab'ı:** Oyuncu (*Kor Savaşçı*), 4 özgün Öfke düşmanı (*Kızıl Kılıççı*, *Kor Mızrakçı*, *Kül Orakçısı*, *Kül Baltacı*), *Demir Gardiyan* ve *Kızıl Oni*.
- **8 Sefer İçi Yükseltilebilir Yadigâr** + **Kalıcı Öfke Mührü (Pasif) ve Kızıl Patlama (Sol+Sağ Aktif Yetenek)**.

---

## Unity'de Açma ve Android APK Alma (Kod Yazmadan)

1. Bilgisayarında **Unity Hub** üzerinden **Unity 6 LTS (`6000.0.32f1` veya üstü)** kurulumunu yaparken **Android Build Support (SDK/NDK/OpenJDK)** modülünü seç.
2. Bu repoyu (`Perscott/AGY`) bilgisayarına indirip Unity Hub'da **Add project from disk** ile aç.
3. Unity açıldığında üst menüden şu komuta tıkla:
   - **`Seven Embers → 1. Build Wrath Vertical Slice (Assets, Characters & Scenes)`**
   - Bu tek tıkla 4 sahneyi (`Bootstrap`, `Hub_Sanctuary`, `Map_Expedition`, `Arena_Combat`), tüm `ScriptableObject` saldırı/düşman/yadigâr kartlarını ve 3D karakter prefab'larını otomatik oluşturur.
4. Test etmek için `Bootstrap` sahnesinde **Play** tuşuna bas!
5. Telefonuna APK almak için üst menüden:
   - **`Seven Embers → 3. Build Android APK`** seçeneğine tıkla.
   - Çıktı `Builds/Android/SevenEmbers_Wrath.apk` klasöründe hazır olur; telefona atıp kurabilirsin.

## Kontroller

| Eylem | Mobil (Yatay) | PC (Klavye / Fare) |
|---|---|---|
| **Deflect / Blok** | Sol yarı ekrana dokun / basılı tut | `Space` / `J` / Sağ Tık |
| **Saldırı / İnfaz** | Sağ yarı ekrana dokun | `K` / `F` |
| **4 Yönlü Kaçınma** | Ekranın herhangi bir yerinden `↑` / `↓` / `←` / `→` kaydır | `W` / `S` / `A` / `D` veya Yön Tuşları |
| **Ocak Matarası (İyileşme)** | Alt ortadaki Matara butonu | `R` / `Q` |
| **Günah Yeteneği (Öfke yenilince açılır)** | Sol + Sağ yarıya aynı anda ~0.25 sn basılı tut | `E` veya Sol + Sağ Tık |

## 3D Model Değiştirme (Mixamo / Blender)
`Assets/_Project/Prefabs/Characters/` altındaki her karakter prefab'ının içinde **`ModelRoot`** adında ayrı bir görsel düğüm vardır. Kendi Mixamo veya Blender Humanoid 3D modelini `ModelRoot` içine sürükleyip eski placeholder parçalarını gizlediğinde hiçbir C# kodu bozulmadan çalışmaya devam eder.

## Çekirdek Mantık Testleri (Geliştirici / CI)
```bash
dotnet run --project Tests/SevenEmbers.Core.Tests
dotnet build Tests/SevenEmbers.UnityCompileCheck
```
