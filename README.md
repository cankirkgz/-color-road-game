# Huehop Atlas

Huehop Atlas 1.5.0, Unity 6.4 ile geliştirilmiş iki boyutlu bir hafıza ve rota oyunu. Ana sahneyi `Assets/Scenes/MainScene.unity` yolundan açıp Play'e basarak başlayabilirsin. Oyun çevrimdışı çalışır ve ilerlemeyi cihazda saklar.

Otomatik dil seçiminde oyun önce mobil şebekenin ülkesine, bu bilgi yoksa cihazın bölgesine bakar. Türkiye’de Türkçe, Rusya’da Rusça, Almanya’da Almanca, İspanya ve diğer İspanyolca konuşulan ülkelerde İspanyolca, diğer yerlerde İngilizce açılır. **Ayarlar** ekranında beş dilden birini seçebilir veya **Otomatik** seçeneğine dönebilirsin. Sürüm kodu 8 ve öncesinde otomatik ve elle yapılan seçimler aynı ayara yazıldığı için sürüm 9 ilk kez açıldığında dili yeniden belirler. Bundan sonra elle seçilen dil korunur.

## Oynanış

- Renkleri ve puan işlemlerini ezberle. Aynı renkteki karelerin köşesinde aynı şekil bulunur. Erken hazırsan **Draw now** ile çizime geç.
- Sol alttaki **START** karesinden başlayarak yatay veya dikey bir yol çiz. Sürükleyebilir veya komşu karelere tek tek dokunabilirsin. Son kareye dokunarak veya geri al düğmesiyle rotayı kısalt. Göz simgesine dokunursan tahta o turda bir kez 1,8 saniyeliğine açılır. Bu sırada süre işlemeye devam eder.
- **Confirm Route** ile küpü harekete geçir. Çizim süresi dolduğunda en az iki karelik rota varsa oyun onu yürütür. Turu kazanmak için başlangıç renginde en az 1 puanla bitir. Her altı bölümde bir ilerlemek için bölgenin yıldız hedefini de tamamla. Puanın rota boyunca sıfıra veya altına düşebilir. Bitişte puanın sıfır veya altındaysa yıldız ya da ödül alamazsın. Başlangıç rengindeki her normal kare kendi işleminden sonra puanı ikiye katlar.
- Duvarlar geçişi engeller. Dikenler 50 puan götürür. Fırlatıcılar ok yönündeki komşuya iter. Rota bir fırlatıcı üzerinde bitiyorsa gerçek bitiş iniş karesidir. Fırlatıcı, rotandaki daha ilerideki bir kareye kısayol yaparsa atlanan karelerin puan etkileri ve 50 ek puan inişten önce işlenir.
- Tur sonunda **Review route** ile hamleler arasında ileri ve geri git. Aritmetik işlemi ve o andaki puanı görebilirsin.

## Oyun modları ve ödüller

- **Levels** haritasında her sayfada 12 bölüm var. Her beşinci bölümde tüm güneşleri toplayarak kazanmak bir defaya mahsus 2 ek kristal verir. Güneşler bölüm geçişi için zorunlu değildir. Toplam puan her bölümün en yüksek puanını kullanır.
- **Daily Trail** her oyuncuya o gün aynı tahtayı verir. Kazanmak için tüm altın güneşlerden geçip başlangıç renginde en az 1 puanla bitir. Günün ilk zaferi 2 kristal, her yeni yıldız 1 kristal kazandırır. Üst üste günlerde kazanarak serini uzatabilirsin. Tekrar oynamak aynı ödülü ikinci kez vermez.
- **Quests** her gün 3 görev sunar. Bölümlerde ve günlük parkurda kazandığın turlar sayılır. Her tamamlanan görev otomatik olarak 2 kristal verir. Görevler ve günlük tahta UTC'ye göre gece yarısında yenilenir.
- **Practice** ile 4×4, 5×5, 6×6 veya 7×7 tahta seçebilirsin. Kareler açık kalır, süre sınırı yoktur ve rota puanı çizim sırasında değişir. Bu mod kayıtlı puanı, görevleri ve ödülleri etkilemez.
- **Cubes** albümünde 12 görünüm var. İlk küp ücretsizdir. Diğerleri 5, 10, 15, 25, 40, 60, 85, 115, 150, 190 ve 240 kristalde kalıcı olarak açılır. Görünüm seçmek kristal harcamaz. Bir tahtadaki her kristal ancak ilk başarılı toplamada bakiyeye eklenir.

## Bölümler ve yıldızlar

| Bölüm | Tahta | Ezber süresi | Çizim süresi |
| --- | --- | --- | --- |
| 1–16 | 4×4 | 8–10 sn | 20–25 sn |
| 17–48 | 5×5 | 10 sn | 27 sn |
| 49–84 | 6×6 | 12 sn | 34 sn |
| 85 ve sonrası | 7×7 | 14 sn | 41 sn |

Bölüm numarası ve kayıt tohumu tahtayı belirler. Tekrar denemelerde aynı tahta açılır. 7×7 boyutundan sonra yeni tahtalar üretilmeye devam eder. Üretici puan getiren en az bir geçerli rota ayırır ve tam aramayı hızlı tutmak için büyük tahtalarda bölgeleri sınırlı geçitlerle bağlar.

Çözücü, çizilebilir rotaları ve fırlatıcı inişlerini tarayarak her tahta için gerçek maksimum puanı hesaplar. Günlük parkurun güneşleri ve kristalleri tam puanlı bir rotaya yerleştirilir. İlk bölümde iki yıldız için maksimum puanın en az %12'si, üç yıldız için en az %25'i gerekir. Eşikler yukarı yuvarlanır. Örneğin maksimum puan 1.728 ise 20 puanla kazanan oyuncu bir yıldız alır. İki yıldız 208, üç yıldız 432 puandan başlar. Üç yıldız eşiği ilerleyen bölümlerde %64'e kadar yükselir. İlk sekiz bölümdeki kayıtlı yıldızlar bölüm rekoru üzerinden güncellenir.

### Bölge hedefleri

Her harita sayfası 12 bölümlük bir bölgedir. Bölümleri sırayla kazan. Altıncı ve on ikinci bölümün ardından o bölgedeki en iyi yıldızlarını toplarız. İkinci hedef ilk altı bölümün yıldızlarını da içerir. Yeni bölgeye geçtiğinde hedef için ayrı bir toplam başlar. Kazandığın yıldızlar ve altınlar sende kalır.

| Bölümler | İlk 6 bölümde gereken yıldız | 12 bölümün tamamında gereken yıldız |
| --- | ---: | ---: |
| 1–12 | 8 | 18 |
| 13–24 | 10 | 20 |
| 25–36 | 11 | 22 |
| 37 ve sonrası | 12 | 24 |

Örneğin 6. bölümü bitirdiğinde 7 yıldızın varsa 7. bölüm için 1 yıldız daha gerekir. **Bölüm seç** düğmesiyle haritaya dönüp sarı çerçeveli bölümlerden birini tekrar oyna. Bir yıldızlık sonucu iki yıldıza çıkarman yeterli. Yeni bölüm açıldığında sonuç ekranından doğrudan oraya geçebilirsin. Daha düşük sonuçlar rekorunu silmez ve aynı sonuç tekrar sayılmaz. Günlük rota, alıştırma, reklamlar ve satın alımlar bu hedefe yıldız eklemez. Güncelleme önceden açılmış bölümleri kilitlemez.

## Gardırop ve jetonlar

**Shop / Магазин** veya üstteki jeton sayacı gardırobu açar. 12 küp görünümü kristallerle açılmaya devam eder. Kıyafet, baş aksesuarı, evcil hayvan ve hayvan süsü ayrı ayrı seçilebilir. Bir parçayı seçerek ücretsiz deneyebilirsin. Jetonla alım veya son damga eşyayı otomatik takar. Görünümler puanı ve zorluğu değiştirmez.

| Kazanım | Jeton |
| --- | ---: |
| Başlangıç bakiyesi | 50 |
| İlk kez tamamlanan bölüm | 15 |
| Kalıcı en iyi dereceye eklenen yıldız | 5 |
| Tamamlanan günlük parkur | 15 |
| Kazanılan her kristal | 2 |

Bakiyeyi kayıtlı başarılardan ve toplam harcamadan hesaplıyoruz. Eski oyuncular geriye dönük jeton alır. Aynı bölümü iyileştirmeden tekrarlamak yeniden bölüm veya yıldız geliri sağlamaz. Görevler ve ödüllü videolarla ek kristaller kazanılabilir.

- Sekiz eşya 50–225 jetonla açılır. Başlangıç bakiyesi tavşana yeter.
- Papatya 1, kapüşonlu ve atkı 2, arı 3 damgayla da açılabilir. Tamamlanan her mağaza videosu seçilen eşyaya 1 damga verir. İlerleme saklanır. Günde toplam 3 damga alınabilir. Bu kota bölüm sonu ödüllerinden ayrıdır.
- Diğer sekiz eşya iki kalıcı Google Play setinde bulunur. **Starlight** yıldız pelerini, taç, ejderha ve hale içerir. **Woodland** yaprak pelerini, boynuz, tilki ve filiz içerir. Her parça ayrı takılabilir.
- Reklamsız abonelik boyunca banner ve geçiş reklamı yoktur. Video ödülleri ve damgalar aynı sınırlar içinde tek dokunuşla alınır. Setler ayrı satılır. Oyun abonelik gerektirmez.

## Android reklamları

Android derlemesi Google Mobile Ads 25.5.0 ve User Messaging Platform 4.0.0 kullanır. `Assets/Editor/RoadAdsBuild.cs` Unity'nin ürettiği Gradle projesine bağımlılıkları, manifest ayarlarını ve `Native/Android/HuehopAds.java` dosyasını ekler. Unity Editor ve Windows sürümleri reklam istemez.

İlk açılışta altı yaş aralığı eşit seçeneklerle sunulur. Android, yedeklenmeyen alanda yalnızca üç durumdan birini tutar (18 yaş altı, yetişkin veya atlandı). Eski sürüm küçüklerle soruyu atlayanları ayırt etmediğinden güncellemede bir kez daha sorulur. Atlayanlara reklam veya UMP formu gösterilmez. Yalnızca yetişkinler yeni satın alma yapabilir. Google Play önceki satın alımları geri yükleyebilir. **Junior / Малышам** modunda 3×3 tahtada şekil ve renk eşleştirilir. Süre, puan cezası ve reklam yoktur.

İlk menü karesi çizildikten sonra Play aboneliği kontrol edilir. Yaş seçen ve reklamsız kullanım hakkı bulunmayan oyuncularda UMP durumu güncellenir. Reklamlar kişiselleştirilmez, en yüksek içerik derecesi G olur. Reklam kimliği izinleri ve reklam SDK'sının otomatik başlangıç sağlayıcısı paket birleştirmesinde kaldırılır. İzin formu gerekirse yalnızca yetişkinlere ana menüde gösterilir. Ayarlarda **Privacy choices / Конфиденциальность** seçeneği UMP gerekli gördüğünde görünür. SDK yalnızca UMP reklam isteğine izin verdiğinde yükleme yapar. [Google'ın UMP kılavuzu](https://developers.google.com/admob/android/privacy/gdpr) izin mesajı kurulumu ve testini açıklar.

- **Banner** ana menünün altındadır. Sabit alan ve dokunulmayan bir boşluk ayrılır. Tur sırasında gizlenir. 18 yaş altında ayrıca bir ana bölüm veya günlük parkur ilk kez kazanıldığında sonuç ekranında tek banner gösterilebilir. Rota inceleme, tekrar, kayıp ve antrenman sonuçlarında görünmez.
- **18 yaş altında** UMP isteğinde `setTagForUnderAgeOfConsent(true)`, Mobile Ads başlatılmadan önce `AgeRestrictedTreatment.CHILD` ve `G` kullanılır. Tam ekran reklam ve ödüllü video yüklenmez. UMP kontrolü başarısızsa veya ek onay gerekiyorsa reklam istenmez. AdMob hesabında [Aileler için uygun reklam kaynaklarını](https://support.google.com/admob/answer/6223431?hl=en) ve içerik derecesini doğrula. Canlı yapılandırmada arabulucu ağlar ve özel etkinlikler kullanma.
- **Yetişkinlerde** aşağıdaki iki ek biçim kullanılabilir.
- **Tam ekran** yalnızca yeni bir ana bölüm kazanıldığında **Sonraki bölüm** düğmesiyle veya yeni açılan bölüme geçerken gösterilebilir. Yıldız eksiği nedeniyle haritaya dönüldüğünde veya bir bölüm tekrar oynandığında tam ekran reklam gösterilmez. Oturumun ilk gösterimi en az 3 yeni bölüm ve 90 saniye aktif oyun ister. Sonrakiler en az 3 bölüm ve 90 saniye ya da 2 bölüm ve 150 saniye ister. Son 10 aktif dakikada en çok 3 gösterim olur. Hazır reklam yoksa oyun beklemez ve sonradan bölümü kesmez. Menü, duraklatma, arka plan, eski bölümler, antrenman ve günlük parkur süreye dahil edilmez.
- **Ödüllü video** her ana bölümün veya o günün parkurunun ilk kazanımında hazırsa isteğe bağlı sunulur. İzlemeyi seçmek o geçişteki tam ekran reklamı iptal eder. Yalnızca SDK'nın ödül onayıyla 3 kristal ve bir sonraki süreli tahtaya 5 saniye eklenir. Günlük sınır UTC gününe göre 3 ödüldür. Kullanılmayan bonus kayıtta saklanır. Antrenman hakkı tüketmez. Yıldızlar ve rekorlar değişmez.

### Reklam sıklığının kontrolü

Aşağıdaki hesap 600 saniye aktif oyun, sürekli yeni bölüm kazanımı, hazır reklamlar ve video seçilmemesi varsayımıyla `RoadAdTests` sonuçlarını gösterir. Sabit sıra önce 3, sonra 2 bölüm aralıklarını tekrarlar.

| Bir bölüm | Sabit sırada fırsat | Yeni kuralla gösterim yapılan bölümler |
| --- | ---: | --- |
| 20 sn | 12 | 5, 10, 15 |
| 35 sn | 6 | 3, 6, 9 |
| 80 sn | 2 | 3, 5, 7 |

Gerçek gelir reklam talebine, oyuncu davranışına ve ülkeye bağlıdır. [Google'ın bölgesel politikası](https://support.google.com/publisherpolicies/answer/15766875) Rusya'da AdMob ağı üzerinden gösterimlerin durdurulduğunu belirtir. İlk yayında oturum başına gösterimi, ertesi gün geri dönüşü, video tamamlama oranını ve günlük aktif oyuncu başına geliri birlikte izle.

### Test ve canlı derleme

Varsayılan yapılandırma [Google'ın örnek reklam kimliklerini](https://developers.google.com/admob/android/test-ads) kullanır ve gelir üretmez. Testte gerçek reklamlara tıklama. Canlı sürüm için AdMob'da aynı Android uygulamasına ait üç reklam birimini oluştur. Gizlilik ve mesajlaşma ayarlarını, hedef kitle beyanını ve mağazadaki veri güvenliği bilgilerini uygulamanın gerçek kullanımına göre kontrol et.

Unity'yi başlatan işlemin ortamında şu değişkenleri tanımla. Teste dönmek için `HUEHOP_ADMOB_LIVE` değerini kaldır veya `0` yap. Canlı modda eksik, yinelenen, başka yayıncıya ait ya da Google test kimliği olan birimler derlemeyi durdurur.

| Değişken | Değer |
| --- | --- |
| `HUEHOP_ADMOB_LIVE` | `1` |
| `HUEHOP_ADMOB_APP` | `ca-app-pub-…~…` biçiminde uygulama kimliği |
| `HUEHOP_ADMOB_BANNER` | `ca-app-pub-…/…` biçiminde banner birimi |
| `HUEHOP_ADMOB_INTERSTITIAL` | Tam ekran geçiş birimi |
| `HUEHOP_ADMOB_REWARDED` | Ödüllü video birimi |

Derleme günlüğünde `Huehop AdMob build TEST` veya `Huehop AdMob build LIVE` görünür. Kimlikler üretilen Android projesine yazılır. Reklamları denemek için Google Play hizmetleri ve internet bağlantısı olan bir Android cihaz kullan. İzin verilmemesi, bağlantı kaybı veya reklam bulunamaması durumunda bölüm geçişini de sına.

## Google Play ve ödeme

Android paket kimliği `com.cankirkgz.renkyolu`, sürüm 1.5.0, kod 7. Uygulama [Google Play Billing](https://developer.android.com/google/play/billing/integrate) 9.2.1 ile doğrudan Play ödeme ekranını açar. Ürünler Play Console'da etkinleştirilir. Uygulama fiyatı Google Play'den alır. Fiyat gelene kadar satın alma düğmesi kapalıdır.

| Ürün kimliği | Tür | Yapılandırma |
| --- | --- | --- |
| `huehop_no_ads` | İsteğe bağlı aylık abonelik | `monthly` temel planı, aylık otomatik yenileme, Türkiye hedef fiyatı ₺59,00. Tek fiyat dönemi, deneme ve taksit yok. |
| `huehop_starlight` | Kalıcı tek seferlik ürün | Starlight seti, standart satın alma seçeneği |
| `huehop_woodland` | Kalıcı tek seferlik ürün | Woodland seti, standart satın alma seçeneği |

İki setin fiyatı yayıncı tarafından belirlenecek. Aboneliğin [yenileme ve iptal bilgileri](https://support.google.com/googleplay/android-developer/answer/9900533?hl=en) teklif ekranındadır. **Settings → Ad-free pass** içinden satın alımları yenilemek veya etkin aboneliği Google Play'de yönetmek mümkün. Yerel ilerleme farklı cihazlar arasında eşitlenmez. [Rusya'da Play ödemeleri askıda](https://support.google.com/googleplay/android-developer/answer/11950272?hl=en). Rusça arayüz diğer ülkelerde de seçilebilir.

- Android tarafında `Native/Android/HuehopBilling.java` açılışta, uygulamaya dönüşte ve elle geri yüklemede Play envanterini sorgular. Yalnızca bilinen ürün, uygulama kimliği, boş olmayan işlem belirteci, satın alınmış durum ve geçerli RSA imzasıyla hak açar ve Play'e onay gönderir. Bekleyen ya da askıdaki işlem hak vermez. Başarılı bir sorguda artık bulunmayan hak kapanır.
- Ücretli haklar kayıt dosyasından okunmaz. Çevrimdışı açılışta ücretli görünümün etkinleşmesi Play doğrulamasına kadar bekleyebilir. Bağlantı hatası mevcut oturumun haklarını silmez. Aboneliği doğrulayamayan üretim sürümü oyuncuya reklam göstermez.
- Bu sürüm cihazda doğrulama yapar. Google, işlem belirteci doğrulaması ve onayını [güvenilir bir sunucuya taşımayı](https://developer.android.com/google/play/billing/security) önerir. Sunucu ve gerçek zamanlı geliştirici bildirimleri henüz kurulmadı. Uygulama kapalıyken tamamlanan işlemler için uygulama yeniden açıldığında Play'e başvurulur.

### Android App Bundle

Unity Android platformunda **Huehop Atlas → Build Android App Bundle** varsayılan olarak test imzalı `Builds/HuehopAtlas-test.aab` oluşturur. Ödeme anahtarı yoksa canlı alışveriş kapalıdır. Play'de test için gerçek yükleme anahtarıyla imzalanmış paket ve [lisans test kullanıcıları](https://developer.android.com/google/play/billing/test) kullanılmalı. Canlı reklamları test ederken cihazı AdMob test cihazı olarak kaydet.

Yayın derlemesinde yukarıdaki AdMob kimliklerine ek olarak Unity sürecinin ortamına aşağıdaki değerler verilir. Parolaları ve imza dosyasını projeye, komut geçmişine veya kaynak denetimine koyma.

| Değişken | Anlamı |
| --- | --- |
| `HUEHOP_PLAY_RELEASE` | `0` yerel deneme, `closed` kapalı test, `1` üretim. Son iki mod yalnızca AAB üretir ve yükleme imzasını doğrular. |
| `HUEHOP_PLAY_PUBLIC_KEY` | Play Console'daki bu uygulamanın Base64 RSA lisans açık anahtarı |
| `HUEHOP_UPLOAD_KEYSTORE` | Proje dışındaki yükleme anahtarı deposunun tam yolu |
| `HUEHOP_UPLOAD_ALIAS` | Yükleme anahtarının takma adı |
| `HUEHOP_UPLOAD_STORE_PASSWORD` | Depo parolası |
| `HUEHOP_UPLOAD_KEY_PASSWORD` | Yükleme anahtarı parolası |
| `HUEHOP_PRIVACY_EMAIL` | İsteğe bağlı değişiklik. Varsayılan adres `mcankirkgoz@gmail.com`. Değişirse Play ve web sayfasını da güncelle. |

Üretim çıktısı `Builds/HuehopAtlas.aab` olur. Komut satırında Unity'yi `-batchmode -buildTarget Android -projectPath <proje> -executeMethod RenkYolu.Editor.RoadBuild.AndroidBundle -quit` argümanlarıyla başlatabilirsin. Her Play yüklemesinden önce sürüm kodunun yeni olduğuna ve sertifikanın [Play App Signing](https://developer.android.com/studio/publish/app-signing) yükleme sertifikasıyla eşleştiğine bak.

PowerShell 7.3 ve üzeriyle paket doğrulaması çalıştırılabilir. İlk komut yalnızca yerel deneme için yeni bir APK da çıkarır. İkinci komut yayın kontrolüdür.

```powershell
./Tools/Test-AndroidBundle.ps1 -Bundle Builds/HuehopAtlas-test.aab -LocalTestApk Builds/LocalTest.apk
./Tools/Test-AndroidBundle.ps1 -Bundle Builds/HuehopAtlas.aab -Production
```

Android ödeme köprüsü için `pwsh -NoProfile -File Native/Tests/Test-Billing.ps1` komutu gerçek Billing sınıfları ve geçici, bellekte üretilen bir anahtarla imza denetimlerini, bekleyen ödemeleri, geri yüklemeyi, eşzamanlı fiyat sorgularını ve işlem onaylarını sınar. Bağımlılıkları ilk çalıştırmada indirip SHA-256 değerlerini denetler. Play hesabı kullanmaz.

### Play için hata raporları

Sürüm kodu 8 ile birlikte `closed` ve `1` modlarında Unity, R8 eşleme dosyasını ve yerel sembol tablolarını aynı imzalı AAB içine yerleştirir. Google Play bu dosyaları yüklenen paketten alır. Ayrı sürümlerin eşleme dosyalarını birbirinin yerine kullanma.

`Test-AndroidBundle.ps1` betiği `-ClosedTest` veya `-Production` seçildiğinde R8 eşlemesini, Unity tarafından çağrılan iki Java sınıfının adlarını ve her mimaride `libmain`, `libunity` ve `libil2cpp` sembollerinin derleme kimliklerini denetler. Yerel APK üretmek için yapılan standart derlemeler önceki Unity ayarlarını kullanır.

### Kapalı test

`HUEHOP_PLAY_RELEASE=closed` ve `HUEHOP_ADMOB_LIVE=0` kullan. `HUEHOP_PLAY_PUBLIC_KEY` boş olmalı. Aynı uygulamanın yükleme anahtarına ait dört `HUEHOP_UPLOAD_*` değişkenini güvenli bir süreçte sağla. Üretim için ayrı olan reklam ve ödeme bilgilerini bu sürece aktarma. `RoadBuild.AndroidBundle` bu modda varsayılan olarak `Builds/HuehopAtlas-closed.aab` yazar. Yerel deneme APK’sı veya debug sertifikasıyla imzalanmış bir paket Play’e yüklenemez.

İlk Windows derlemesinde yükleme anahtarının deposu kullanıcı profili altında `keystores/huehop-atlas/upload.p12`, takma adı `huehop-upload`. Aynı klasördeki `password.dpapi` dosyası yalnızca bu Windows kullanıcı profiliyle açılabilir. Anahtar deposunu ve parolayı ayrıca güvenli ve kurtarılabilir bir yerde yedekle. `upload-public.pem` yalnızca açık sertifikadır. Yeni yüklemelerde önceki anahtarı koru.

```powershell
./Tools/Test-AndroidBundle.ps1 -Bundle Builds/HuehopAtlas-closed.aab -ClosedTest
```

Yüklemeden önce derleme günlüğünde `Huehop AdMob build TEST`, `Huehop Play Billing DISABLED` ve `Verified Google Play upload signature` kayıtlarını doğrula. Bu pakette gerçek ödeme alınmaz. Premium özellikleri Ayarlar ekranındaki demodan dene. Üretim için kapalı test paketini yükseltmek yerine yeni sürüm koduyla üretim derlemesi al.

### Google Play incelemesi için erişim

İlk açılışta yaş aralığını seç veya **Skip** ile geç. Ana ekrandaki dişli simgesi → **Settings → Premium demo → Start demo** yolu herkes için çevrimdışı çalışır. Hesap, ödeme veya süre sınırlaması yoktur. Shop ekranında her sekmenin üçüncü ve dördüncü eşyalarını **Equip** ile kullan. Damga ödülünü ve bir bölümü ilk kez bitirince gelen kristalleri video izlemeden alabilirsin. **Exit demo** önceki kaydı geri getirir. Demo ilerlemesi, seçilen eşyalar ve ödüller ana kayda eklenmez. Demo gerçek abonelik başlatmaz veya satın alma hakkı tanımlamaz.

[Play erişim beyanındaki](https://support.google.com/googleplay/android-developer/answer/15748846?hl=en) yolu yükleyeceğin imzalı pakette de dene. Demo eklenmeden önce alınmış paketleri bu beyanla gönderme.

### Play Console öncesi kontrol

1. [Yayındaki gizlilik politikasını](https://huehop-atlas-privacy.vercel.app/) ve [yerel kaynağı](Docs/privacy.html) güncel tut. Vercel projesi `huehop-atlas-privacy` yalnızca bu HTML dosyasını `index.html` olarak sunar.
2. [AdMob veri açıklamaları](https://developers.google.com/admob/android/privacy/play-data-disclosure), UMP, Google Play ödemeleri ve gerçek veri kullanımını dikkate alarak veri güvenliği, reklam, hedef kitle ve yaş derecelendirmesi formlarını doldur. Yaş doğrultusundaki reklam kısıtlamalarını `pwsh -NoProfile -File Native/Tests/Test-Ads.ps1` ve imzalı pakette test et. [Aileler şartlarını](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en) yeniden denetle.
3. Dahili test kanalında beş dilde fiyatı, satın alma iptalini, bekleyen ödeme onayını, uygulamayı kapatıp açmayı, yeniden yüklemeyi, abonelik iptalini ve süre sonunda reklamların dönüşünü doğrula. Başarılı alışverişten sonra Play'de onay durumunu kontrol et. Gerçek hesapla ücretli işlem yapma.

## Derleme ve test

Unity Hub'da `6000.4.3f1` kullan. Android için Android Build Support ve beraberindeki SDK, NDK ve OpenJDK modüllerini kur. Unity menüsündeki **Huehop Atlas → Build Android APK** seçeneği `Builds/HuehopAtlas.apk`, **Huehop Atlas → Build Windows** ise `Builds/Windows/HuehopAtlas.exe` üretir. Android paketi ARM64 ve x86-64 işlemcilerde Android 7.1 veya üzerini hedefler.

Unity Test Runner'da **EditMode** ve **PlayMode** testleri vardır. EditMode testleri puanlamayı, özel kareleri, 365 günlük parkuru, kayıt geçişini ve 200 bölümlük bir oyun akışını kontrol eder. PlayMode testleri ana sahnede dil seçimini, bölüm haritasını, düşük ve yüksek puanlı tekrarları, duraklatmayı, süre aşımını, günlük parkuru, hamle incelemeyi, antrenmanı, gardırobu, aboneliği, geri yüklemeyi ve reklam geri çağrılarını sınar.

`LocalizedJourney` testi Almanca, İspanyolca ve Türkçede ayarları kaydeder, oyunu yeniden açar, bir evcil hayvan alır, ilk bölümü 1.728 puanla tamamlar ve görevleri doğrular. `HUEHOP_CAPTURE_STORE=1` ile grafik desteği açık bir PlayMode çalıştırmasında aynı test, Almanca, İspanyolca ve Türkçe için yedişer 1080 × 1920 mağaza görselini `Builds/PlayStore-1.5` altına kaydeder. Ayarlar, gizlilik, abonelik ve eğitim ekranları ayrıca `Builds/Previews` altına yazılır. Sadece Türkçe görselleri yenilemek için `HUEHOP_CAPTURE_STORE=tr-TR` kullan. Normal test çalıştırmaları dosya üretmez.

Arayüz, [Inter 4.001](https://github.com/google/fonts/tree/main/ofl/inter) yazı tipinin Regular (400), Bold (700) ve ExtraBold (800) dosyalarını kullanır. Her dosya Türkçe harfleri ve ₺ simgesini içerir. Yazı tiplerini yenilediğinde `InterfaceFontsIncludeLocalizedCharactersWithoutFallback` testi, cihazın başka bir yazı tipine geçmesini gerektirecek eksik harfleri denetler. SIL Open Font License metni `Assets/Resources/RenkYolu/Fonts` klasöründedir.
