# Menüyü oyuna bağlama

Menü kendi başına çalışır. Oyunun ayarları kullanması ve menüye geri dönebilmesi için oyun koduna şu birkaç satır eklenir. Hepsi `DenekMenuKit` ad alanındadır:

```csharp
using DenekMenuKit;
using UnityEngine.SceneManagement;
```

## 1. Oyun sahnesi açılırken

```csharp
void Awake()
{
    MenuSettings.Load();      // PlayerPrefs'ten okur (bir kez)
    MenuSettings.Apply();     // ana ses, tam ekran, dikey senkron

    // menüden seçilen bölüm: Yeni Deney -> First Level, Devam Et -> son bölüm. Boşsa oyun kendi varsayılanını açar.
    string level = MenuSettings.ConsumePendingLevel();
    if (string.IsNullOrEmpty(level)) level = "Denek/level_tutorial_hd";
    LoadLevel(level);
}
```

## 2. Bir bölüm yüklendiğinde (Devam Et için)

```csharp
MenuSettings.SetLastLevel(levelId);   // Devam Et bu bölümü açar
```

## 3. Ses kanalları

`MenuSettings.Vol(x)` 0-10 değerini 0-1'e çevirir. Ana ses `AudioListener.volume` ile zaten uygulanır; kanallar her sesin kendi seviyesiyle çarpılır:

```csharp
stepSource.PlayOneShot(stepClip, baseVolume * MenuSettings.Vol(MenuSettings.Steps));
jumpSource.PlayOneShot(jumpClip, baseVolume * MenuSettings.Vol(MenuSettings.Steps));
cellSource.PlayOneShot(cellClip, baseVolume * MenuSettings.Vol(MenuSettings.Sfx));
ambientLoop.volume = baseVolume * MenuSettings.Vol(MenuSettings.Ambience);

// zaman durunca sesler dursun mu
AudioListener.pause = !playing && MenuSettings.PauseAudio;
```

## 4. Görüntü ve oyun ayarları

```csharp
if (MenuSettings.Scale > 0) uiScale = MenuSettings.Scale;   // 0 = otomatik
rimLightRenderer.enabled = MenuSettings.RimLight;
fogRenderer.enabled = dustRenderer.enabled = MenuSettings.FogDust;
showHints = MenuSettings.Hints;
panelClosed = !MenuSettings.PanelOpen;
```

## 5. Menüye dönüş (Esc) — kod yazmadan

Oyun sahnesinde herhangi bir nesneye **MenuyeDon** bileşenini ekleyin. Bu kadar:
- Sahne açılırken `MenuSettings.Load()` ve `Apply()` kendiliğinden çağrılır (1. adımdaki iki satıra gerek kalmaz).
- Esc'ye basınca ekran kısaca kararır ve `AnaMenu` sahnesi açılır.

Oyununuzda Esc başka bir şey yapıyorsa (kendi duraklatma ekranınız gibi) bileşendeki **Esc Ile Don** kutusunu kapatın ve kendi "Ana Menü" butonunuzdan şunu çağırın:

```csharp
MenuyeDon.Git();   // timeScale ve ses duraklatmayı sıfırlar, menüyü açar
```

## 6. Yeni Deney mi, Devam Et mi?

```csharp
if (MenuSettings.FreshStart) { /* Yeni Deney: eski oturum verisini temizleyin */ }
```

## Denek: Timeline projesinin kendisine eklenirse

Projede zaten `Denek.DenekSettings` var ve **aynı PlayerPrefs anahtarlarını** kullanır (`dn.master`, `dn.sfx`, ...). Yani bu menüde değiştirilen ayarlar oyun tarafından hiçbir değişiklik yapmadan okunur. Sadece iki küçük şey bağlanır:

- `DenekGame.Awake` içinde bölüm seçimi: `DenekSettings.PendingLevel` yerine (ya da boşsa) `DenekMenuKit.MenuSettings.ConsumePendingLevel()` okunmalı.
- Esc ile dönüş sahnesi: `DenekSettings.MenuScene` değeri `"AnaMenu"` olmalı (ya da bu paketin sahnesi `DenekMenu` olarak yeniden adlandırılmalı).
