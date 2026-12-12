# Huehop Atlas

Huehop Atlas 1.3.0, Unity 6.4 ile geliştirilmiş iki boyutlu bir hafıza ve rota oyunu. Ana sahneyi `Assets/Scenes/MainScene.unity` yolundan açıp Play'e basarak başlayabilirsin. Oyun çevrimdışı çalışır ve ilerlemeyi cihazda saklar.

İlk açılışta Android, bağlı mobil şebekenin ülkesini kullanır. Şebeke ülkesi yoksa cihazın bölge ayarına bakar. Rusya için Rusça, diğer bölgeler için İngilizce açılır. **Settings / Настройки** ekranında dili istediğin zaman değiştirebilirsin. Seçim cihazda saklanır.

## Oynanış

- Renkleri ve puan işlemlerini ezberle. Aynı renkteki karelerin köşesinde aynı şekil bulunur. Erken hazırsan **Draw now** ile çizime geç.
- Sol alttaki **START** karesinden başlayarak yatay veya dikey bir yol çiz. Sürükleyebilir veya komşu karelere tek tek dokunabilirsin. Son kareye dokunarak veya geri al düğmesiyle rotayı kısalt. Göz simgesine dokunursan tahta o turda bir kez 1,8 saniyeliğine açılır. Bu sırada süre işlemeye devam eder.
- **Confirm Route** ile küpü harekete geçir. Çizim süresi dolduğunda en az iki karelik rota varsa oyun onu yürütür. Başlangıç renginde bitmek sonraki bölümü açar ve her aynı renkli normal kare, kendi işleminden sonra puanı ikiye katlar.
- Duvarlar geçişi engeller. Dikenler 50 puan götürür. Fırlatıcılar ok yönündeki komşuya iter. Rota bir fırlatıcı üzerinde bitiyorsa gerçek bitiş iniş karesidir. Fırlatıcı, rotandaki daha ilerideki bir kareye kısayol yaparsa atlanan karelerin puan etkileri ve 50 ek puan inişten önce işlenir.
- Tur sonunda **Review route** ile hamleler arasında ileri ve geri git. Aritmetik işlemi ve o andaki puanı görebilirsin.

## Oyun modları ve ödüller

- **Levels** haritasında her sayfada 12 bölüm var. Her beşinci bölümde tüm güneşleri toplayarak kazanmak bir defaya mahsus 2 ek kristal verir. Güneşlerden geçmeden de sonraki bölüm açılır. Toplam puan her bölümün en yüksek puanını kullanır.
- **Daily Trail** her oyuncuya o gün aynı tahtayı verir. Kazanmak için tüm altın güneşlerden geçip başlangıç renginde bitir. Günün ilk zaferi 2 kristal, her yeni yıldız 1 kristal kazandırır. Üst üste günlerde kazanarak serini uzatabilirsin. Tekrar oynamak aynı ödülü ikinci kez vermez.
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

## Android reklamları

Android derlemesi Google Mobile Ads 25.5.0 ve User Messaging Platform 4.0.0 kullanır. `Assets/Editor/RoadAdsBuild.cs` Unity'nin ürettiği Gradle projesine bağımlılıkları, manifest ayarlarını ve `Native/Android/HuehopAds.java` dosyasını ekler. Unity Editor ve Windows sürümleri reklam istemez.

İlk menü karesi çizildikten sonra her açılışta UMP izin durumu güncellenir. İzin formu gerekiyorsa ana menüde gösterilir. Ayarlarda **Privacy choices / Конфиденциальность** seçeneği UMP gerekli gördüğünde görünür. SDK yalnızca UMP reklam isteğine izin verdiğinde yükleme yapar. [Google'ın UMP kılavuzu](https://developers.google.com/admob/android/privacy) izin mesajı kurulumu ve testini açıklar.

- **Banner** ana menünün altındadır. Sabit alan ve dokunulmayan bir boşluk ayrılır. Tur sırasında gizlenir.
- **Tam ekran** yalnızca yeni bir ana bölüm kazanıldığında **Next Level** ile geçişte gösterilebilir. Oturumun ilk gösterimi en az 3 yeni bölüm ve 90 saniye aktif oyun ister. Sonrakiler en az 3 bölüm ve 90 saniye ya da 2 bölüm ve 150 saniye ister. Son 10 aktif dakikada en çok 3 gösterim olur. Hazır reklam yoksa oyun beklemez ve sonradan bölümü kesmez. Menü, duraklatma, arka plan, eski bölümler, antrenman ve günlük parkur süreye dahil edilmez.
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

## Derleme ve test

Unity Hub'da `6000.4.3f1` kullan. Android için Android Build Support ve beraberindeki SDK, NDK ve OpenJDK modüllerini kur. Unity menüsündeki **Huehop Atlas → Build Android APK** seçeneği `Builds/HuehopAtlas.apk`, **Huehop Atlas → Build Windows** ise `Builds/Windows/HuehopAtlas.exe` üretir. Android paketi ARM64 ve x86-64 işlemcilerde Android 7.1 veya üzerini hedefler.

Unity Test Runner'da **EditMode** ve **PlayMode** testleri vardır. EditMode testleri puanlamayı, özel kareleri, 365 günlük parkuru, kayıt geçişini ve 200 bölümlük bir oyun akışını kontrol eder. PlayMode testleri ana sahnede dil seçimini, bölüm haritasını, düşük ve yüksek puanlı tekrarları, duraklatmayı, süre aşımını, günlük parkuru, hamle incelemeyi antrenmanı ve reklam geri çağrılarını sınar.

Yazı tipi Inter. SIL Open Font License metni `Assets/Resources/RenkYolu/Fonts` klasöründedir.
