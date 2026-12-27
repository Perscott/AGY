# Seven Embers — Oyun Tasarım Dokümanı

**Tarih:** 2026-12-27  
**Platformlar:** Mobil (Android / iOS — Yatay / Landscape) ve PC (Windows / macOS)  
**Motor ve Üretim Yöntemi:** Unity (3D URP, C#) — Vibe Coding (kod yazmadan Inspector/veri odaklı yönetim)  
**Seçilen Mimari Yaklaşım:** Yaklaşım A — Veri Odaklı (`ScriptableObject`) + Dikey Dilim (Vertical Slice: 1. Günah Öfke)

---

## 1. Amaç ve Neden

*Seven Embers (Yedi Ocak)*, karanlık fantezi atmosferini *Sekiro* tarzı saf beceriye dayalı **deflect (zamanlamalı savuşturma)** dövüşü, **4 yönlü kaydırma (swipe) ile tehlikeli saldırı okuma**, **faz küreli çok fazlı boss savaşları** ve **20 aşamalı roguelite sefer haritası** ile birleştiren bir 3D aksiyon oyunudur.

**Neden bu oyun yapılıyor?**
- Mobilde *Ronin: The Last Samurai* gibi oyunlar deflect dövüşünün sevildiğini kanıtladı; ancak oyuncular ağır grind, enerji sistemi, ödeme duvarı ve sığlaşan 2 tuşlu dövüşten şikâyetçi.
- Bu proje, bu açığı **tamamen animasyon okumaya dayalı, derin, adil ve hikâye odaklı** bir 3D aksiyon deneyimiyle kapatmayı hedefler.
- Her düşmanın ve her Günah Boss'unun kendine özgü hareket seti, hikâyesine uygun 3D karakter tasarımı ve çoklu fazları vardır.

---

## 2. Hedefler, Kapsam Dışı ve Başarısızlık Kriterleri

### Hedefler
- **Saf Beceri Odaklı Deflect Hissi:** Normal saldırılarda zamanlama halkası/göstergesi olmadan, düşmanın 3D gövde ve silah animasyonunu okuyarak deflect yapma; net vuruş duraksaması (hitstop), metalik ses ve duruş (posture) kırma.
- **4 Yönlü Kaçınma (Swipe Okuma):** Bloklanamaz/tehlikeli saldırıların türüne göre doğru yöne kaçma (`↑` Zıpla / `↓` Geri Kaç / `←→` Yana Kaç) ve normal saldırılarda duruş hasarı vermeyen esnek kaçınma seçeneği.
- **Dengeli Çoklu Düşman Çatışması:** Çoklu düşman odalarında kaotik üst üste yığılma olmadan, koordineli destek saldırılarıyla ani deflect zincirleri kurabilme.
- **Sekiro Tarzı Faz Küreli Boss'lar:** Duruşu %100 kırıp İnfaz (Deathblow) yapınca boss'un mevcut fazının anında kapanması ve yeni fazın açılması.
- **Kalıcı Günah Güçleri + Sol/Sağ Günah Yeteneği:** Öldürülen her Günah Boss'undan kalıcı ve üst üste biriken pasif güç + yavaş dolan ve Sol+Sağ basılı tutmayla tetiklenen aktif Günah Yeteneği kazanımı (ilk Günah öldürülene kadar kilitli).
- **20 Aşamalı Sefer Haritası + Savaş İçi İyileşme:** 7 Ölümcül Günah'ın her biri için 20 aşamalı seçimli harita (10. aşama Mini-Boss, 20. aşama çok fazlı Günah Boss'u) ve sınırlı haklı savaş içi **Ocak Matarası**.
- **Vibe Coding Dostu Unity Mimarisi:** Yeni saldırı, yeni faz, yeni düşman veya yeni 3D model eklerken C# kodu değiştirmeden `ScriptableObject` ve Unity Humanoid Rig üzerinden yönetilebilme; Android APK + PC çıktısına hazır yapı.

### Kapsam Dışı (Non-Goals)
- **Ruh Ateşi hasar çarpanı / tek vuruşta boss eritme mekaniği YOK** (boss'ları fazla kolaylaştırdığı için çıkarıldı).
- **Normal saldırılarda daralan deflect zamanlama halkası YOK** (oyuncu animasyonu okumalıdır).
- **İlk Günah öldürülmeden başlangıç özel yeteneği YOK** (1. Günah ilk kez saf beceriyle geçilir).
- **Enerji sistemi, gacha/sandık grind'ı veya Pay-to-Win monetizasyon YOK.**
- **Açık dünya keşfi, serbest joystick hareketi, serbest kamera kontrolü veya çok oyunculu mod YOK.**
- **İlk aşamada 7 Günah'ın tamamını aynı anda üretmek YOK** — ilk üretim hedefi **1. Günah (Öfke)** tam dikey dilimidir; kalan 6 Günah aynı veri odaklı mimari üzerine eklenir.

### Başarısızlık Kriterleri (Anti-Goals)
- Dokunmatik ekranda gecikme veya yanlış tetikleme (özellikle Deflect basışı, 4 yönlü Swipe ve Sol+Sağ Basılı Tutma çakışmaları).
- Çoklu düşman odalarında 2–3 düşmanın aynı karede kaçınılmaz şekilde üst üste vurması.
- Düşmanların ve boss'ların ucuz, birbirinin kopyası 2–3 saldırı kalıbını tekrarlaması.
- Sonraki bir Günah bölümünde ölünce, daha önce öldürülmüş Günah'lardan kazanılan kalıcı güçlerin kaybolması veya zayıflaması.
- Arayüz butonlarının geniş yatay arenadaki 3D animasyon okunabilirliğini kapatması.

---

## 3. Kısıtlar ve Çıktı Akışı

- **Geliştirme Modeli:** Tek kişi + Vibe Coding (kullanıcı manuel C# kodu yazmaz; tüm kodlar ve Unity Editor kurulum yardımcıları ajan tarafından temiz, modüler ve Inspector'dan düzenlenebilir olarak üretilir).
- **Motor:** Unity 6 LTS / 2022.3 LTS (3D URP — Universal Render Pipeline), yeni Unity Input System paketi.
- **Platform ve Ekran Yönü:** Mobil (Android APK / iOS) ve PC (Windows / macOS), **Yatay (Landscape)** birincil görünüm.
- **APK Üretim Akışı:** Proje doğrudan `Perscott/AGY` GitHub reposuna tam Unity projesi olarak yazılır. Kullanıcı PC'deki ücretsiz Unity Hub (+ Android Build Support) üzerinden projeyi açıp doğrudan `.apk` alır; ayrıca isteğe bağlı olarak GitHub Actions (`game-ci/unity-builder`) ile otomatik APK derleme iş akışı eklenebilir.
- **Görsel/Model Boru Hattı *(Mimari Karar)*:** Orta segment telefonda sabit 60 FPS için **stilize low/mid-poly 3D + güçlü kenar ışığı (rim light) ve kılıç izleri** kullanılır. Tüm karakterler standart **Unity Humanoid Rig (`Avatar`)** üzerine kurulur; Faz 1'de Unity Editor kurulum scripti ile hemen oynanabilir stilize placeholder rig/animasyonlar otomatik üretilir, sonradan Mixamo veya hikâyeye özel Blender 3D modelleri tek tıkla değiştirildiğinde kod bozulmaz.

---

## 4. Değerlendirilen Yaklaşımlar

### Yaklaşım A — Veri Odaklı (`ScriptableObject`) + Dikey Dilim (Vertical Slice) *(Seçilen)*
- Tüm saldırı hareketleri (`AttackMoveData`), düşman/boss profilleri (`EnemyProfile`, `BossPhaseData`), 20 aşamalık harita kuralları (`SinChapterData`), sefer içi yadigârlar (`RelicData`) ve kalıcı Günah Mühürleri (`SinPowerData`) Unity'de `ScriptableObject` veri kartları olarak tasarlanır.
- Önce **1. Günah (Öfke)** baştan sona tamamlanır (çekirdek dövüş + 20 aşamalık harita + 4 özgün düşman + 10. aşama mini boss + 20. aşama 2 fazlı boss + kalıcı Öfke Mührü ve Aktif Yeteneği).
- **Takaslar:** İlk mimariyi (durum makinesi, dokunmatik yönlendirici, saldırı jetonu koordinatörü, harita üreteci) temiz kurmak biraz daha özen ister; karşılığında vibe coding sırasında kodu kırmadan yeni boss/faz/model eklemeyi ve mobilde 60 FPS almayı garanti eder.

### Yaklaşım B — Hazır Asset Store Aksiyon Framework'ü (*TopDown Engine* / *Animancer*) *(Elendi)*
- Üçüncü parti dev framework'lerin iç kuralları vibe coding sırasında özel deflect/4-yönlü swipe/faz kurallarıyla çakışır ve ek lisans maliyeti doğurur.

### Yaklaşım C — Önce 7 Günah'ın Tamamını Greybox Kodlayıp Sonra Görselleştirme *(Elendi)*
- Dövüş hissi oturmadan 7 boss'u birden yapmak düzeltme maliyetini 7 kat artırır ve görselsiz uzun geliştirme motivasyonu düşürür.

---

## 5. Oynanış, Kamera ve Dövüş Tasarımı

### 5.1 Kamera ve Konumsal Alan Modeli
- **Yatay (Landscape) 3/4 Kilitli Arena Kamerası** (*Ronin: The Last Samurai* tarzı). Serbest kamera döndürme yoktur; Kusursuz Deflect, Duruş Kırma, İnfaz ve Günah Yeteneği anlarında kısa kamera yakınlaşması, sarsıntı ve 40–90 ms vuruş duraksaması (hitstop) uygulanır.
- **Konumlanma Modeli *(Mimari Karar)*:** Serbest joystick hareketi yerine *Ronin* tarzı **slot/mesafe şeritli düello konumlanması** kullanılır. Saldırı ve kaçınmalar (geri kaçma, yana süzülme, zıplama) kinematik hamlelerle çalışır; ilerideki boss'ların mesafe/alan mekanikleri (Açgözlülük kancası, Oburluk alev zemini vb.) için arenada mantıksal mesafe şeritleri baştan desteklenir.

### 5.2 Çoklu Düşman Koordinasyonu (1–19. Aşamalar)
- Çoklu düşman odalarında birden fazla düşman aktif çemberde bulunur; ancak **kaotik şekilde hepsi aynı anda oyuncunun üstüne koşmaz.**
- **`CombatDirector` (Saldırı Jetonu Koordinatörü):**
  - Arenada 1 ana düello rakibi oyuncunun tam karşısında yer alır; 1 yardımcı düşman ise belirli aralıklarla **destek/ani saldırı jetonu** alarak saldırıya katılabilir.
  - İki farklı düşmanın vuruş anları arasında **asgari ritim aralığı** (ör. ≥ 0.45 sn) zorunlu tutulur; böylece oyuncu arka arkaya keskin deflect zincirleri atabilir ve hiçbir zaman aynı karede iki imkânsız darbe yemez.
  - Otomatik hedefleme: Oyuncu deflect yaptığında veya saldırdığında karakter en yakın aktif tehdit/hedefe otomatik döner (ekstra hedef değiştirme tuşu gerekmez).

### 5.3 Kontrol Şeması ve Dokunmatik Sözleşmesi (Mobil + PC)

| Eylem | Mobil (Yatay Dokunmatik) | PC (Klavye / Fare) | Davranış |
|---|---|---|---|
| **Deflect / Blok** | Ekranın **sol yarısına dokun / basılı tut** | `Space` / `J` / Sağ Tık | **Touch-Down anında (0 ms gecikme)** deflect penceresini açar. Dar pencerede **Kusursuz Deflect** (hasar yok, düşmana ağır duruş hasarı, metalik çınlama). Sol yarıyı basılı tutmak **normal Blok** hâlini korur (düşük can/duruş bedeli). |
| **Saldırı / İnfaz** | Ekranın **sağ yarısına dokun** | `K` / `F` / Sol Tık | Hızlı/zincir kılıç saldırısı. Düşman duruşu %100 dolup çöktüğünde **Mühür Kırma İnfazı (Deathblow)** yapar. |
| **Yukarı Kaçınma (Zıpla)** | **Yukarı Kaydır (`↑`)** | `W` / `↑` | **Yerden Süpürme (Sweep)** saldırısının üstünden atlar; havada tekrar saldırıya basılırsa kafaya inip ekstra duruş hasarı verir. |
| **Geri Kaçınma** | **Aşağı Kaydır (`↓`)** | `S` / `↓` | **Ağır Ezici / Alan (Heavy Slam)** saldırısından geriye sıyrılır. |
| **Yana Kaçınma** | **Sola veya Sağa Kaydır (`←` / `→`)** | `A` / `D` veya `←` / `→` | **Saplama / Delici (Thrust)** saldırısının yanından süzülerek kısa karşı saldırı açıklığı yakalar. |
| **Günah Yeteneği (Sin Art)** | **Sol + Sağ yarıya aynı anda basılı tut (~0.25 sn)** | `E` veya **Sol + Sağ Tık birlikte** | En az 1 Günah öldürüldükten sonra aktifleşir; yavaş dolan bar %100 olduğunda donatılmış Günah Yeteneğini tetikler. |
| **Savaş İçi İyileşme (Ocak Matarası)** | Alt-orta / üst-sol güvenli köşede **küçük Matara ikonu** | `R` / `Q` | Sınırlı haklı iyileşme (~0.7 sn içme animasyonu; yanlış anda kullanılırsa düşman cezalandırır). Sönük Ocak ve 10. aşama Mini-Boss sonrası dolar. |

- **Dokunmatik Çakışma Koruması *(Mimari Karar)*:**
  - Deflect ve Saldırı gecikme yapmamak için **Touch-Down** anında başlar; ancak ekranın **herhangi bir yerinden** başlayan parmak hareketi ilk ~100 ms içinde kaydırma eşiğini (ekran yüksekliğinin ~%6'sı) geçerse başlangıç karesi anında ilgili **4 Yönlü Swipe Kaçınmaya** iptal edilir.
  - **Sol + Sağ Basılı Tutma** yalnızca Günah Yeteneği kilidi açık ve barı %100 doluysa, iki el ~120 ms içinde eşzamanlı basılıp ~250 ms tutulduğunda tetiklenir (normal blok/saldırı başlangıcını temizce iptal edip özel yeteneğe geçer).
  - **Ocak Matarası** ikonu, sol/sağ görünmez dokunma alanlarının dışında küçük ve bilinçli bir dokunma bölgesine (en az 48×48 dp, üst/alt kenarda) konur; yanlışlıkla deflect sırasında basılmaz.

### 5.4 Saldırı Türleri, Esnek Kaçınma ve Okunabilirlik Kuralları
- **Normal Saldırılar (Deflect Edilebilir):** Zamanlama halkası **YOKTUR**. Oyuncu 3D omuz dönüşü, silah geri çekişi, silah parıltısı ve kılıç izini (weapon trail) okuyarak deflect yapar.
  - **Esnek Kaçınma Kuralı:** Oyuncu normal saldırılardan da 4 yönlü swipe ile kaçınabilir; ancak normal saldırıdan kaçınmak **düşmana 0 duruş hasarı verir** ve Günah Yeteneği barını doldurmaz. Bu sayede deflect her zaman çok daha hızlı ve ödüllendirici ana yol olarak kalır.
- **Tehlikeli / Bloklanamaz Saldırılar (Görsel + İşitsel İşaretli):** Deflect/blok edilemezler; yalnızca **eşleşen yönlü kaçınma** ile savuşturulurlar (yanlış yöne kaydırılırsa darbe alınır):
  1. **Yerden Süpürme (Sweep → `↑` Zıpla):** Düşman alçalır, zeminde yatay kızıl-turuncu enerji çizgisi belirir.
  2. **Saplama (Thrust → `←` / `→` Yana Kaç):** Silah düz geri çekilir, ileri doğru ince ve keskin kırmızı bir parıltı hattı uzar.
  3. **Ağır Ezici / Alan Saldırısı (Heavy Slam → `↓` Geri Kaç):** Silah yüksekte/gövdede enerji toplar, darbe bölgesinde zemin şok halkası belirir.

### 5.5 Duruş (Posture), Faz Küreleri ve İnfaz (Deathblow)
- **Boss Faz Küreleri (*Sekiro* Modeli):** Her Günah Boss'unun can barının yanında **Faz Küreleri** vardır (örn. 2 fazlı boss için 2 küre).
  - Boss'un duruşu %100'e ulaştığında boss diz çöker; oyuncu Saldırı'ya bastığında **Mühür Kırma İnfazı (Deathblow)** gerçekleşir ve **boss'un kalan canı ne olursa olsun o faz anında biter.**
  - İnfaz sonrası boss faz geçiş animasyonuyla (görsel/silah değişimi, yeni saldırı zincirleri) yeni fazına yeni can ve duruş barıyla başlar.
  - Boss'un canını azaltmak da anlamlıdır *(Mimari Karar)*: *Sekiro*'da olduğu gibi boss'un canı azaldıkça duruş toparlama hızı yavaşlar (%75, %50, %25 eşiklerinde); canı %0'a inerse de faz biter.
- **Oyuncu Duruşu *(Mimari Karar)*:** Erken bloklar ve alınan darbeler oyuncu duruşunu doldurur; %100 olursa ~0.8 sn **Denge Bozulması (Guard Break)** yaşanır. **Kusursuz Deflect hiçbir zaman oyuncunun dengesini kırmaz** (duruş %99'da kalır).

### 5.6 Günah Yeteneği (Sin Art) Barı ve Kilidi
- **İlk Günah Kilidi:** Henüz hiç Günah öldürülmediği için 1. Günah (Öfke) ilk kez oynanırken Sol+Sağ özel yetenek **kapalıdır.** Oyuncu ilk Günah Boss'unu saf deflect, kaçınma ve kılıç ustalığıyla yener.
- **Açılış ve Dolum:** İlk Günah öldürüldüğünde Günah Yeteneği barı kalıcı olarak açılır. Bar savaş içinde **yavaş dolar** (çok yavaş pasif zaman dolumu + Kusursuz Deflect ve Kusursuz Tehlikeli Kaçınma bonusu; normal saldırı spam'ı veya normal kaçınma doldurmaz). Hedef: Boss başına **1–2 taktiksel kullanım.**

---

## 6. Dünya, Hikâye ve 7 Günah Kadrosu

*Seven Embers (Yedi Ocak)* evreninde dünyayı aydınlatan Yedi Ocak, insanlığın Yedi Ölümcül Günahı tarafından söndürülüp gasp edilmiştir. Oyuncu, son sönmeyen kıvılcımı taşıyan isimsiz savaşçıdır.

- **Hikâye Anlatımı (Souls Tarzı):** Uzun diyalog ekranları yok. Açılışta kısa atmosferik giriş, her Günah kapısında **tek çarpıcı boss repliği** ve kazanılan kalıcı Günah Mühürlerinin altında 1–2 satırlık lore parçaları.
- **Ölümün Hikâyedeki Yeri:** Öldüğünde ateşin söner ve bulunduğun Günah'ın girişindeki İlk Ocak'ta tekrar uyanırsın; ama daha önce mühürlediğin Günah'ların külleri (kalıcı güçleri) seninle kalır.

### 7 Günah Boss Tasarımı (Hikâyeye Uygun Karakter + Çoklu Faz + Kalıcı Güç)

| Bölüm | Günah | Hikâye ve 3D Görsel Kimlik | Dövüş ve Faz Kimliği | Kalıcı Günah Gücü (Üst Üste Biriken Pasif + Seçilebilir Aktif Yetenek) |
|---|---|---|---|---|
| **1 *(Dikey Dilim)*** | **Öfke (Wrath)** | Zincirlerini koparmış, kor zırhlı, yanık maskeli devasa Kızıl Savaşçı; tek elde devasa çatlak kılıç (odachi). | **Faz 1 (Küre 1):** Disiplinli ama sert 2–4 vuruşlu kombolar + yerden ateş süpürmesi (`↑`). **Faz 2 (Küre 2):** Zırhı çatlar, zincirleri alev alır; hızlı öfke zincirleri + ağır zemin yaran darbe (`↓`). | **Pasif (Kalıcı):** Kusursuz deflect düşman duruşuna ekstra yanık baskısı verir. **Aktif (Sol+Sağ):** *Kızıl Patlama* — yakın menzilde ağır duruş kıran alevli karşı darbe. |
| **2** | **Tembellik (Sloth)** | Sırtında devasa taş çan/buhurdanlık taşıyan, ağır örtülü soluk mor Dev; yavaş ama ezici dev çekiç. | **Faz 1:** Gecikmeli/bekletmeli sahte savurmalar + ağır ezici darbeler (`↓`). **Faz 2:** Çanı çalarak arenada yavaşlatan kül dalgaları ve gecikmeli çift süpürme (`↑`) ekler. | **Pasif (Kalıcı):** Kusursuz tehlikeli kaçınma sonrası kısa odak yavaşlaması. **Aktif:** *Ağır Çan* — düşman saldırısını 1.5 sn ağırlaştıran şok dalgası. |
| **3** | **Açgözlülük (Greed)** | Altın zincirler ve çalıntı silahlarla kaplı kambur Hazine Muhafızı; kanca-mızrak ve ağırlık topuzu. | **Faz 1:** Uzun menzilli saplamalar (`←/→`) ve kanca çekişleri. **Faz 2:** Sırtındaki hazine sandığı açılır, çift silahlı ani ritim değişiklikleri başlar. | **Pasif (Kalıcı):** Harita odalarından daha yüksek kaliteli sefer içi yadigâr şansı. **Aktif:** *Zincir Kapanı* — düşmanı sersemletip açık yaratan çekiş. |
| **4** | **Kıskançlık (Envy)** | Kırık aynalardan zırh giymiş, yüzsüz ve çevik ikiz bıçaklı Gölge Düellocu. | **Faz 1:** Oyuncunun saldırılarını taklit eden hızlı karşı hamleler ve saplamalar (`←/→`). **Faz 2:** Ayna yansıması çağırır; gerçek ve gölge saldırılar koordineli ritimle arka arkaya gelir. | **Pasif (Kalıcı):** Yana kaçınma sonrası anlık ikili karşı kesik. **Aktif:** *Ayna Yankısı* — sonraki 3 saniyede yaptığın her vuruşu gölgen tekrarlar. |
| **5** | **Oburluk (Gluttony)** | Midesi kor ateşiyle parlayan, dev et satırlı ve çeneli zırhlı İnfazcı. | **Faz 1:** Geniş açılı ağır kesikler ve ileri atılan kapma/ezme (`↓`). **Faz 2:** Arenayı daraltan alevli zemin akıntısı ve süpürme + ezme kombinasyonları. | **Pasif (Kalıcı):** İnfaz (Deathblow) yaptığında can yenilenmesi. **Aktif:** *Kül Yutumu* — kısa süreli hasar emip cana çeviren darbe. |
| **6** | **Şehvet / Arzu (Lust)** | İpek kurdeleler ve ince zarif rapier (meç) kullanan, maskeli Zarif İllüzyonist. | **Faz 1:** Zarif ama aldatıcı ince saplama zincirleri (`←/→`) ve sahte hamleler (feint). **Faz 2:** Kurdelelerle alçak süpürme (`↑`) + seri rapier komboları. | **Pasif (Kalıcı):** Arka arkaya kusursuz deflect serisinde saldırı hızı artışı. **Aktif:** *İpek Fırtınası* — hızla öne süzülüp çoklu delici kesik. |
| **7** | **Kibir (Pride)** | Altın kanatlı, kusursuz parlak zırhlı ve çift kutsal kılıçlı Düşmüş Serafim. | **Faz 1:** Normal saldırıları azaltan kutsal zırh (deflect ve yönlü kaçınma odaklı). **Faz 2:** Kanatlar açılır, önceki 6 Günah'ın tüm okuma türlerini (`Deflect`, `↑`, `↓`, `←/→`) harmanlayan final sınavı. | **Pasif (Kalıcı):** Kusursuz deflect sonrası ilave duruş kırma darbesi. **Aktif:** *Altın Yargı* — düşmanın kalkanını/zırhını delen göksel kesik. |

---

## 7. 20 Aşamalı Harita, Yadigârlar ve İlerleme

### 7.1 Her Günah İçin 20 Aşamalı Sefer Haritası
Her Günah bölümü, başlangıç ocağından Günah Boss'unun tahtına giden **20 aşamalık dallanan düğüm haritasından** oluşur:
- **Aşama 1–9:** O Günah'a özgü 3–4 farklı normal düşman arketipi (ör. 1. Günah Öfke için: *Kızıl Kılıççı* [temel deflect], *Kor Mızrakçı* [saplama → `←/→`], *Orakçı* [yerden süpürme → `↑`], *Kül Balta* [ağır darbe → `↓`]).
- **Dallanan Seçimli Duraklar:** Belirli aşamalarda oyuncu 2 yol arasında seçim yapar:
  - *Savaş Odası:* Düşman grubu + sefer içi yadigâr seçimi (3 seçenekten 1'i).
  - *Sönük Ocak (Dinlenme):* Can yenileme + Ocak Matarası doldurma **veya** mevcut bir sefer içi yadigârı yükseltme (Seviye 1 → 2 → 3).
  - *Elit Sınav:* Tek güçlü elit düşman + nadir yadigâr ödülü.
- **Aşama 10 — Mini-Boss:** Kendi özel hareket setine sahip ara boss; yenildiğinde nadir yadigâr + tam can ve Matara dolumu verir.
- **Aşama 11–19:** Koordineli çoklu düşman kombinasyonları ve sertleştirilmiş elit odalar.
- **Aşama 20 — Çok Fazlı Günah Boss'u:** 2+ faz küreli, hikâyeye özel 3D tasarımlı ana boss.

### 7.2 Sefer İçi Yadigârlar (`RelicData`) *(Mimari Karar — Faz 1'e Dahil)*
- Faz 1 Dikey Dilim'de **8 adet** sefer içi yadigâr bulunur (ölünce sıfırlanır, Sönük Ocak'ta Seviye 1 → 3 yükseltilebilir).
- Örnekler: *Çelik Bileme* (Kusursuz deflect duruş hasarı +%15/%25/%35), *Geniş Matara* (Maks. Matara hakkı +1 ve iyileşme +%20), *Kül Adımı* (Yönlü kaçınma sonrası ilk saldırı +%30 hasar), *Sarsılmaz Duruş* (Oyuncu maks. duruşu +%25), *Demir İrade* (Blok can kaybı -%35), *İnfaz Alevi* (İnfaz sonrası +15 can).

### 7.3 Ölüm ve Kalıcılık Kuralı
- **Bölüm İçi Ölüm:** Bir Günah'ın 1–20 arasındaki herhangi bir aşamasında ölünce **o Günah'ın 1. aşamasına** dönülür ve o seferdeki geçici yadigârlar sıfırlanır.
- **Kalıcı Günah Etkileri:** Bir Günah Boss'u (Aşama 20) öldürüldüğünde, o Günah'ın **Pasif Mührü** ve **Aktif Günah Yeteneği** yerel kayıt dosyasına işlenir.
  - **Pasifler:** Öldürülen tüm Günah'ların pasif etkileri **kalıcı olarak üst üste birikir ve hep aktif kalır.**
  - **Aktif Yetenek:** `Hub_Sanctuary` ekranında açılmış Günah Yeteneklerinden **1 tanesi** Sol+Sağ basılı tutma slotuna takılır.
  - Sonraki bölümlerde ölünmesi daha önce öldürülmüş Günah'ların kalıcı pasiflerini veya açık aktif yeteneklerini **asla etkilemez.**

---

## 8. Unity Teknik Mimarisi (Yaklaşım A)

### 8.1 Proje Klasör Yapısı (`Perscott/AGY`)
```text
Assets/
  _Project/
    Art/
      Characters/        # Humanoid Rig'li oyuncu, düşman ve boss 3D modelleri
      Environments/      # Günah temalı arena modülleri ve ışık profilleri
      VFX/               # Deflect kıvılcımları, tehlike sinyalleri, kılıç izleri
    Audio/               # Deflect çınlaması, blok, swipe, matara, faz geçişi sesleri
    Data/                # ScriptableObject varlıkları (Inspector'dan düzenlenir)
      Moves/             # AttackMoveData (her saldırının kuralları + zamanlama)
      Enemies/           # EnemyProfile & BossPhaseData (faz küreleri ve hareket havuzu)
      Chapters/          # SinChapterData (20 aşamalı harita tanımları)
      SinPowers/         # Kalıcı Günah Mühürleri ve Aktif Yetenekler
      Relics/            # RelicData (sefer içi yükseltilebilir yadigârlar)
    Editor/              # Vibe coding otomasyonu: Tek tıkla sahne/prefab/data kurucu
    Prefabs/             # Oyuncu, düşman/boss taban prefab'ları, UI
    Scenes/
      Bootstrap.unity    # Kayıt yükleme ve servis başlatma
      Hub_Sanctuary.unity# 7 Günah kapısı, pasif mühür özeti ve aktif yetenek seçimi
      Map_Expedition.unity # 20 aşamalı seçimli harita görünümü
      Arena_Combat.unity # Kilitli 3/4 yatay dövüş arenası
    Scripts/
      Core/              # GameState, SaveSystem, HitstopController, AudioManager, CombatModifierPipeline
      Input/             # CombatInputRouter (Touch-Down Deflect, 4-Yön Swipe, Dual-Hold, Matara, PC)
      Combat/            # FighterController, StateMachine, DeflectResolver, PostureSystem, SinArtGauge, HealingFlask
      AI/                # CombatDirector (saldırı jetonu), EnemyBrain, BossPhaseController, TelegraphVisualController
      Map/               # ExpeditionMapGenerator, StageNodeData, RunState
      UI/                # CombatHUD, MapUI, RelicPickerUI, SanctuaryUI
```

### 8.2 Çekirdek Veri Kartları (`ScriptableObject`)
- **`AttackMoveData`:** `moveName`, `animationTrigger`, `attackCategory` (`Normal`, `Sweep_Jump`, `Thrust_Sidestep`, `Heavy_Backstep`), `damage`, `postureDamage`, `windupDuration`, `deflectWindowStartNorm`, `impactTimeNorm`, `deflectWindowDuration`, `telegraphVfxPrefab`, `hitstopDuration`, `sfxClip`.
- **`EnemyProfile` & `BossPhaseData`:** `displayName`, `loreQuote`, `characterPrefab`, `phases[]` (her faz için ayrı `phaseMaxHp`, `phaseMaxPosture`, `phaseTransitionAnim`, `allowedMoves[]`, `comboChains[]`, `aggressionRate`).
- **`SinChapterData`:** `sinId`, `chapterName`, `arenaThemePrefab`, `normalEnemies[]`, `miniBossProfile`, `mainBossProfile`, `rewardSinPower`.
- **`SinPowerData`:** `sinId`, `powerName`, `loreText`, `passiveModifierId`, `passiveValue`, `activeArtName`, `activeArtMoveData`, `gaugeCost`.
- **`RelicData`:** `relicId`, `displayName`, `description`, `rarity`, `modifierType`, `tierValues[3]` (Seviye 1/2/3 değerleri).

### 8.3 Animasyon ve Zamanlama Senkronizasyonu *(Mimari Karar)*
- Normal saldırılarda zamanlama halkası olmayacağı için görsel temas ile deflect penceresi birebir örtüşmelidir.
- **Hibrit Zamanlama Sistemi:** Her saldırı, Unity **Animation Events** (`OnTelegraphStart`, `OnDeflectWindowOpen`, `OnAttackImpact`) ile çalışır; **aynı zamanda** `AttackMoveData` üzerindeki normalize zaman noktaları (`0.0–1.0`) yedek/fallback olarak desteklenir. Böylece Mixamo FBX klipleri sonradan sürükle-bırak değiştirildiğinde importer event'leri silinse bile saldırı zamanlaması bozulmadan çalışmaya devam eder ve istenirse tek tıkla Editor aracından animasyon klibine tekrar yazılır.

### 8.4 Modüler Etki Hattı (`CombatModifierPipeline`) *(Mimari Karar)*
- Kalıcı olarak üst üste biriken 7 Günah pasifi ve sefer içi 8+ yadigârın çakışmadan birlikte çalışabilmesi için dövüş olaylarına (`OnPerfectDeflect`, `OnPerfectDodge`, `OnDeathblow`, `OnBlock`, `OnStageReward`) abone olan bileştirilebilir bir modifikatör hattı ilk günden kurulur.

### 8.5 Dikey Dilim (Faz 1) Kapsamı
İlk tam çalışır Unity sürümü (Android APK + PC derlenebilir) şunları eksiksiz içerir:
1. Yatay 3/4 kilitli kamera + Touch-Down 0 ms Deflect / Blok / 4 Yönlü Swipe / Matara / Sol+Sağ Günah Yeteneği + PC kontrolleri.
2. `CombatDirector` saldırı jetonlu dengeli çoklu düşman sistemi + Sekiro tarzı Faz Küreleri ve İnfaz.
3. **1. Günah: Öfke (Wrath)** için 20 aşamalı dallanan harita: 4 özgün düşman tipi, Sönük Ocak dinlenme/yükseltme durakları, 8 sefer içi yadigâr, 10. aşama Mini-Boss, 20. aşama 2 fazlı Öfke Boss'u.
4. Yerel JSON kayıt sistemi: Öfke yenilince kalıcı **Öfke Mührü (Pasif)** + **Kızıl Patlama (Sol+Sağ Aktif Yetenek)** açılır, `Hub_Sanctuary` üzerinden donatılır ve sonraki tüm ölüm/bölümlerde korunur.
5. Unity Editor tek-tık kurulum aracı (`Seven Embers → Setup Project & Scenes`) + stilize Humanoid placeholder modeller/animasyonlar (Mixamo ve özel Blender modellerine sürükle-bırak geçişe hazır).

---

## 9. Yapımcıya (Builder) Bırakılan Detaylar

- C# assembly definitions (`.asmdef`), namespace adlandırması ve dahili olay (C# event) düzeni.
- Başlangıç denge sayıları: deflect penceresi (ms), swipe piksel/yüzde eşiği, kamera FOV/mesafe, can/duruş değerleri, matara içme süresi ve Günah Yeteneği bar dolum hızı (tümü Inspector/ScriptableObject üzerinden canlı ayarlanabilir).
- Nesne havuzlama (VFX/partikül pooling), AudioMixer yönlendirmesi ve kayıt JSON sürümleme şeması.
