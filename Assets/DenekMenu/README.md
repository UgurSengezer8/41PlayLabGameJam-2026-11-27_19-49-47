# Denek: Timeline — Ana Menü + Ayarlar

Timeline editörü tarzında ana menü ve "Proje Ayarları" ekranı. Kendi kendine yeten tek bir sahnedir: kamera, ses, yazılar ve paralaks arka planı kod kendisi kurar, sahnede elle bir şey düzenlemek gerekmez.

## Kurulum (2 dakika)

1. `DenekMenu.unitypackage` dosyasını Unity'ye sürükleyin (ya da `Assets > Import Package > Custom Package`). Zip'i kullanıyorsanız içindeki `Assets/DenekMenu` klasörünü projenin `Assets` klasörüne kopyalayın.
2. Unity derlemeyi bitirince kurulum kendiliğinden bir kez çalışır:
   - `Assets/DenekMenu/AnaMenu.unity` sahnesi oluşturulur ve açılır,
   - sahne Build Settings'te **ilk sıraya** eklenir (oyun ana menüden başlar),
   - dokular piksel sanatı ayarlarıyla (Point, sıkıştırmasız) yeniden içe aktarılır.
   Kendiliğinden çalışmazsa üst menüden: **Denek Menü > Sahneyi Kur**.
3. Sahnedeki `AnaMenu` nesnesini seçin, `MenuController` bileşeninde:
   - **Game Scene**: Yeni Deney / Devam Et'in açacağı oyun sahnesinin adı (Build Settings'te olmalı). Varsayılan `DenekTutorial`.
   - **First Level**: Yeni Deney'in oyuna ileteceği ilk bölüm kimliği. Varsayılan `Denek/level_tutorial_hd`.
4. Oyun sahnenizde herhangi bir nesneye **MenuyeDon** bileşenini ekleyin: Esc'ye basınca ana menüye döner ve menüdeki ayarları sahne açılırken uygular (ayrıntı: OYUNA_BAGLAMA.md).
5. Play'e basın.

Gereken: Unity 2021.3 veya üstü (Unity 6 ile denendi). Yeni Input System da eski Input Manager da çalışır; URP / Built-in fark etmez.

## Menü

| Klip | Ne yapar |
|---|---|
| YENİ DENEY | Oyun sahnesini ilk bölümle açar |
| DEVAM ET | Son oynanan bölümle açar (kayıt yoksa sönük ve seçilemez) |
| AYARLAR | Proje Ayarları penceresini açar |
| ÇIKIŞ | Oyundan çıkar (Editor'de Play'i durdurur) |

Kontroller: yön tuşları / WASD seçer, Enter veya Space çalıştırır, fare ile üzerine gelip tıklanır, sağ alttaki RENDER düğmesi seçili klibi çalıştırır.

WebGL (itch.io) build'inde tarayıcı oyunu kapatamadığı için ÇIKIŞ sönük ve seçilemez olur.

## Ekranlar ve Esc

| Nerede | Esc / Geri ne yapar |
|---|---|
| Ana menü | — (menünün kendisi) |
| Proje Ayarları | Değişiklikleri geri alır ve ana menüye döner (✕ düğmesi de aynı) |
| Oyun sahnesi (MenuyeDon ekliyse) | Ekran kararır, ana menüye döner |

## Sesler

Menü kendi seslerini çalar: ortam döngüsü, butonlarda tık (seçme), gezinme tıkı (seçim değişince), geri sesi (ayarlardan çıkınca), Render başlangıç sesi (oyunu başlatınca). Ses ayarlarındaki sürgüler değiştikçe o kanalın sesi örnek olarak çalar. Buton sesleri **Efektler** seviyesine uyar.

## Ayarlar

| Sekme | Ayar | PlayerPrefs anahtarı |
|---|---|---|
| SES | Ana ses (0-10) — `AudioListener.volume`'a doğrudan uygulanır | `dn.master` |
| | Efektler, Ortam sesleri, Adım sesleri (0-10) | `dn.sfx`, `dn.amb`, `dn.steps` |
| | Sesler zamanla dursun | `dn.pauseAudio` |
| GÖRÜNTÜ | Pencere: tam ekran / pencere — doğrudan uygulanır (Editor'de değil, build'de) | `dn.full` |
| | Arayüz ölçeği: otomatik / 1x / 2x / 3x | `dn.scale` |
| | Dikey senkron — doğrudan uygulanır | `dn.vsync` |
| | Kenar ışığı, Sis ve toz | `dn.rim`, `dn.fog` |
| OYUN | İpucu ekranları, Panel başlangıçta açık/kapalı | `dn.hints`, `dn.panel` |
| | İlerlemeyi sıfırla (iki kez basınca Devam Et kaydını siler) | `dn.lastLevel` |
| KONTROLLER | Oyunun tuşlarının listesi (bilgi) | — |

Ayarlar sırasında: yukarı/aşağı satır, sol/sağ değeri değiştirir, Q/E (veya Tab) sekme. **Uygula (Enter)** kaydeder, **Geri (Esc)** girişteki değerlere döner, **Varsayılan** ilk değerlere getirir. Fare ile de her şey tıklanabilir.

Ana ses, tam ekran ve dikey senkron menü tarafından hemen uygulanır. Diğerleri oyunun okuması için saklanır: **OYUNA_BAGLAMA.md**.

## Dosyalar

```
Assets/DenekMenu/
  AnaMenu.unity              (kurulumda oluşur)
  Scripts/MenuController.cs  menü + ayarlar ekranı (sahnedeki tek bileşen)
  Scripts/MenuCanvas.cs      480x270 piksel tuvali ve piksel yazı tipi
  Scripts/MenuSettings.cs    ayarlar ve ilerleme (PlayerPrefs)
  Scripts/MenuInput.cs       klavye/fare (iki giriş sistemiyle de)
  Scripts/MenuyeDon.cs       oyun sahnesine eklenir: Esc ile menüye dönüş + ayarları uygulama
  Editor/MenuSetup.cs        otomatik kurulum + doku ayarları
  Resources/DenekMenu/       arka plan katmanları, yazı tipi, sesler
```

Menü 480x270 doğal çözünürlükte çizilir ve ekrana tam sayı katıyla büyütülür (1080p'de 4x), yazılar hep keskin kalır. Monitördeki paralaks katmanları ekran pikselinde kaydığı için yavaş hareket de akıcıdır.
