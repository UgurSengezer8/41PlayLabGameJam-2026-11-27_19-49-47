# Denek: Timeline — Ses dosyaları ve oyunda nasıl kullanıldıkları

Bu dosya, sesleri başka bir projeye / başka bir sohbette yerleştirmek için gereken her şeyi anlatır.
Tüm dosyalar: **WAV, 44.1 kHz, mono, 16 bit**. Unity'de `Resources/Denek/sfx/` altında durur ve
`Resources.Load<AudioClip>("Denek/sfx/<ad>")` ile yüklenir (uzantı yazılmaz).

Hiçbir ses 3D değildir (`spatialBlend = 0`). Yakın/uzak hissi ses seviyesi ve stereo pan ile verilir.

---

## 1. Ses kanalları (Ayarlar > SES)

Oyuncunun ayarladığı her kanal 0–10 arası bir değerdir, `Vol(v) = v / 10` ile 0–1'e çevrilir.
Bir sesin çalınma seviyesi = **temel seviye × kanal seviyesi**. Ana ses ayrıca `AudioListener.volume`'a uygulanır, yani her şeyi birden kısar.

| Kanal | Ayar anahtarı (PlayerPrefs) | Varsayılan | Hangi sesler |
|---|---|---|---|
| Ana ses | `dn.master` | 8 | hepsi (`AudioListener.volume`) |
| Efektler | `dn.sfx` | 7 | hücre, render, kapı, başarı, asit, hata, menü tıkları |
| Ortam sesleri | `dn.amb` | 5 | ortam döngüsü, lamba vızıltısı, tank kabarcıkları |
| Adım sesleri | `dn.steps` | 7 | adımlar, zıplama, iniş |

---

## 2. Oyun içi sesler (`oyun/`)

| Dosya | Süre | Ne zaman çalar | Temel seviye | Kanal | Pitch oynaması | Not |
|---|---|---|---|---|---|---|
| `ortam_lab_loop.wav` | 12.0 sn | sürekli (döngü) | **0.045** | Ortam | — | kesintisiz döngü, havalandırma + ince elektrik vızıltısı |
| `lamba_vizilti.wav` | 3.9 sn | sürekli (döngü) | **0.09** × yakınlık | Ortam | — | dünyada x = 680 px'te; 300 px'ten uzakta susar, pan var |
| `tank_kabarcik.wav` | 5.2 sn | sürekli (döngü) | **0.11** × (0.1 + 0.9 × yakınlık) | Ortam | — | tanklar x = 534, 565, 930 px; en yakınına göre, 220 px menzil, pan var |
| `adim_1..6.wav` | 0.55 sn | karakter yürürken **her 16 px'te bir** | **0.12** × rastgele(0.85–1.0) | Adım | ±%5 | 6 varyasyondan rastgele seçilir, aynısı art arda çalmaz. Metal zemine basma sesi |
| `zipla.wav` | 0.55 sn | ayak yerden kesildiği an (yukarı hız varken) | **0.12** | Adım | ±%4 | |
| `inis.wav` | 0.55 sn | havadan yere değdiği an | **0.06** | Adım | ±%4 | |
| `hucre_topla.wav` | 1.73 sn | enerji hücresi toplanınca | **0.04** | Efektler | ±%2 | yumuşak enerji emilimi + iki notalı tını |
| `render_baslat.wav` | 0.98 sn | Render'a **baştan** basılınca (kaldığı yerden devamda çalmaz) | **0.14** | Efektler | — | röle tıkı, motor sesi yok |
| `kapi_acilis.wav` | 2.63 sn | çıkışa ulaşınca (kazanma) | **0.34** | Efektler | — | hemen çalar |
| `basari.wav` | 3.78 sn | kazanınca | **0.17** | Efektler | — | kapı sesinden **1.4 sn sonra** çalar |
| `asit.wav` | 3.04 sn | asite düşünce | **0.35** | Efektler | — | hemen çalar |
| `hata_guc_kesildi.wav` | 1.97 sn | her ölümde (asit, lazer, ısı, donma, düşme) | **0.25** | Efektler | — | asit ölümünde **0.5 sn**, diğerlerinde **0.05 sn** gecikmeyle |

**Yakınlık formülü** (lamba ve tank için):
```
yakinlik(d, menzil) = k * k,   k = clamp01(1 - d / menzil)     // d = |kaynakX - karakterX|
pan(kaynakX, karakterX) = clamp((kaynakX - karakterX) / 480, -1, 1) * 0.6
```

### Adım zamanlaması
Yürüme hızı 64 px/sn, adım aralığı 16 px → saniyede 4 adım. Ses, ayağın yere değdiği kareden ~25 ms **önce**
tetiklenir (ses gecikmesini telafi etmek için mesafeye 1.6 px eklenir):
```
adimNo = floor((karakterX - baslangicX + 1.6) / 16)     // değiştiği her an bir adım sesi
```
Düşük gecikme için `AudioSettings` DSP buffer 256'ya indirilir.

### Zaman durunca
Oyun bir "Render" mantığıyla çalışır: zaman akmadığında `AudioListener.pause = true` olur ve bütün sesler
olduğu yerde donar, Render'a basınca kaldığı yerden sürer (ayar: **Sesler zamanla dursun**, `dn.pauseAudio`).
Sonuç sesleri (kapı, başarı, asit, hata) `ignoreListenerPause = true` olan ayrı bir AudioSource'tan çalar,
çünkü bunlar zaman kendiliğinden durduğunda duyulmalıdır. Yeni bir Render başlarken (baştan) önceki tek seferlik
sesler ve gecikmeli sonuç sesleri durdurulur.

### Ses kaynakları (AudioSource) düzeni
- 3 döngü kaynağı: ortam, lamba, tank (`loop = true`, sesleri her kare ayarlanır)
- 1 tek seferlik kaynak: adım, zıplama, iniş, hücre, render (`PlayOneShot`, pitch her çalışta ayarlanır)
- 1 sonuç kaynağı: kapı, asit (`ignoreListenerPause`)
- 1 gecikmeli kaynak: başarı, hata (`PlayDelayed`, `ignoreListenerPause`)

---

## 3. Menü sesleri (`menu/` + oyundan ortak olanlar)

| Dosya | Süre | Ne zaman çalar | Temel seviye | Kanal |
|---|---|---|---|---|
| `ui_tikla.wav` | 0.12 sn | bir butona basınca (Yeni Deney, Devam Et, Ayarlar, Çıkış, Uygula, Varsayılan, ayar değiştirme, fare tıkı) | **0.11** | Efektler |
| `ui_gezin.wav` | 0.06 sn | seçim değişince (ok tuşları / fare üzerine gelince, sekme ya da satır değişince) | **0.13** | Efektler |
| `ui_geri.wav` | 0.15 sn | Ayarlar'dan Esc / Geri / ✕ ile çıkınca | **0.09** | Efektler |
| `ortam_lab_loop.wav` | 12.0 sn | menüde sürekli (döngü) | **0.05** | Ortam |
| `render_baslat.wav` | 0.98 sn | Yeni Deney / Devam Et ile oyun başlarken | **0.14** | Efektler |
| `adim_1.wav` | 0.55 sn | Ayarlar'da "Adım sesleri" sürgüsü değişince (örnek) | **0.12** | Adım |
| `render_baslat.wav` | — | Ayarlar'da "Efektler" ya da "Ana ses" sürgüsü değişince (örnek) | **0.14** | Efektler |

Menüde aynı karede yalnızca **bir** arayüz sesi çalar (örneğin fareyle tıklanınca hem "tıkla" hem "gezin" çalmaz).
Sürgü örnek sesleri en fazla 0.12 saniyede bir çalar. Ses sürgülerinde ayrıca tık sesi çalmaz.

---

## 4. Örnek kod (Unity, C#)

```csharp
AudioClip L(string n) => Resources.Load<AudioClip>("Denek/sfx/" + n);
float Vol(int v) => Mathf.Clamp01(v / 10f);          // kanal 0..10 -> 0..1

// döngüler
lab.clip = L("ortam_lab_loop"); lab.loop = true; lab.Play();
lab.volume = 0.045f * Vol(ambience);

// adım (16 px'te bir)
var steps = new[] { L("adim_1"), L("adim_2"), L("adim_3"), L("adim_4"), L("adim_5"), L("adim_6") };
int i = Random.Range(0, steps.Length); if (i == lastStep) i = (i + 1) % steps.Length; lastStep = i;
oneShot.pitch = 1f + Random.Range(-0.05f, 0.05f);
oneShot.PlayOneShot(steps[i], 0.12f * Vol(stepsVol) * Random.Range(0.85f, 1f));

// kazanma
result.PlayOneShot(L("kapi_acilis"), 0.34f * Vol(sfx));
delayed.clip = L("basari"); delayed.volume = 0.17f * Vol(sfx); delayed.PlayDelayed(1.4f);

// ölüm (asit)
result.PlayOneShot(L("asit"), 0.35f * Vol(sfx));
delayed.clip = L("hata_guc_kesildi"); delayed.volume = 0.25f * Vol(sfx); delayed.PlayDelayed(0.5f);
```

## 5. Unity içe aktarma ayarları
Varsayılan ayarlar yeterli. Öneri: kısa sesler (adım, zıplama, iniş, ui_*) **Decompress On Load**,
döngüler ve uzun sesler (ortam, tank, lamba, başarı, asit) **Compressed In Memory**. "Force To Mono" gerekmez, hepsi zaten mono.
