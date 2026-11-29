Denek - karakter animasyonlari v2 (her kare ayri PNG, kesmeye gerek yok)

Karakter modeli degismedi: ayni pikseller ve renkler. v2'de sadece durus duzeltildi ve iki olum animasyonu eklendi.

Kare boyutu: 32x46 (1x), 4x klasorunde 128x184. Ayak noktasi (pivot): x=14, y=44 (sol ustten).
Unity: Filter Mode = Point, Compression = None, Pivot = Custom (0.4375, 0.0435). Karakter saga bakar; sola icin flipX.
Istisna: 08_olum_diken kareleri 64x46 (karakter yere yigilinca sigsin diye). Pivot x=38, y=44 -> Custom (0.59375, 0.0435).

v2'DE DEGISENLER
- 06_itme (tum kareler), 05_dash (hazirlik, atilma_a, atilma_b ve iz_efekti), 03_ziplama (kalkis, inis):
  Kalca artik govdenin onunde degil. Bas ve omuzlar one, kalca geriye alindi, ayaklar yerinde.
  Ayak kayma mesafeleri (yurume/itme dongusu) degismedi.
- 06_itme: Eller her karede x=26'da (eskiden 24). Kutuyu ellerin ucuna, sprite icinde x=26'ya degecek sekilde koy.
- 05_dash/4_fren degismedi (frenlerken geriye yaslanmasi dogru).

01_bekleme    4 kare  ~2,5 kare/sn
02_yurume     8 kare  ~12 kare/sn (yarim dongude ayak 21,43 px; baslangic mesafeleri 0 / 6,07 / 8,22 / 15,26)
03_ziplama    kalkis, havada yukselis, dusus, inis
04_olum_asit  2 kare dongu ~8 kare/sn
05_dash       1_hazirlik (1-2 kare) -> 2_atilma_a / 3_atilma_b (donusumlu, ~16 kare/sn) -> 4_fren (2-3 kare)
              iz_efekti: son 3 konuma, saydamlik ~%45, %25, %12
06_itme       0_kutuya_yaslan (2-3 kare) -> 01..08 dongu ~10 kare/sn
              (yarim dongude ayak 9,28 px; baslangic mesafeleri 0 / 3,62 / 4,56 / 6,86)

YENI
07_olum_lazer  7 kare, ~11 kare/sn, loop kapali
               1 beyaz flas, 2 lazer renginde kizarma, 3 komurlesme, 4-6 kivilcimlarla kul olup dagilma, 7 yerde kul
               Son karede karakter yok olur: animasyon bitince respawn'a gec.
08_olum_diken  6 kare, ~9 kare/sn, loop kapali (64x46, pivot x=38)
               1 beyaz flas, 2 dikenden sekme, 3 cokme, 4 sirtustu dusme, 5 yatma, 6 hareketsiz (son karede bekle)

Her klasorde onizleme.gif var.
