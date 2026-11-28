# Harita Mekanikleri — 32x32 sürümü

Bütün kareler **32x32**. Pixel art ölçeklenmedi (bozulmasın diye); küçük parçalar 32x32 karenin içine yerleştirildi, karakterden uzun olanlar iki kareye bölündü.

## Unity
- Texture Type: Sprite, **Pixels Per Unit: 32**, Filter Mode: **Point**, Compression: **None**
- `_sheet.png` dosyaları: Sprite Mode **Multiple** → Slice → **Grid By Cell Size 32x32**
- Zemine oturanlarda pivot **Bottom Center**; artık hepsi karenin altına hizalı olduğu için grid'e direkt oturur.

## Nasıl yerleşti
| Asset | Eski boyut | 32x32 hali |
|---|---|---|
| fan_spin, spike, pressure_plate | 32x18 / 32x10 | Karenin altına oturur |
| fan_wind_tile | 32x32 | Aynı |
| box, box_on_plate | 24x24 | Karenin altında, ortada |
| laser_pad_top / bottom | 32x10 | Üst plaka karenin üstünde, alt plaka altında |
| camera | 32x20 | Karenin üstünde (tavana/duvara asılı) |
| laser_gate, laser_beam, door, portal_A/B, direction_wall | 32x64 / 32x44 / 24x56 / 32x56 / 20x56 | **2 kare**: `_ust` ve `_alt`. Sheet'lerde üst satır üst kareler, alt satır alt kareler. Işın, kapıdaki yerinde duracak şekilde konumlandı. |
| hareketli platform | 8x8 parçalar, 40x8 | `platform_sol/orta/sag` (uzun platform için yan yana) ve `platform_tek` (tek kare platform); her biri normal/hover/drag. Yüzey karenin üst kenarında. |
| camera_cone / _alert | 128x72 | 128x96'ya kondu, **12 kare** (4 sütun x 3 satır, ad: `_satır_sütun`). Koninin tepesi satır 1, sütun 0'da (kameranın lensine gelir). |

Kare sayıları ve animasyon hızları eski pakettekiyle aynı: fan 16 fps, portal 8 fps, lazer titreme 10 fps, kamera led 2 fps.
Ayrıntılı liste: `icerik.json`.
