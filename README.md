# RDP-SEL

<img src="assets/logo.png" width="96">

Windows için listeli Uzak Masaüstü (RDP) programı. Bilgisayarları bir kere ekleyin, sonra çift tıklayıp bağlanın. Hazırlayan: Önsel Özden

**İndir:** https://onselozden.github.io

## Özellikler
- Bilgisayar listesi: ad, adres, kullanıcı, favori, arama, açık/kapalı durumu
- Kullanıcı adı ve parola kaydı (parola Windows hesabınıza özel şifrelenir)
- Ağda ara: Uzak Masaüstü açık bilgisayarları bulur
- Çerçevesiz bağlantı penceresi, ince kenardan oran bozulmadan boyutlandırılır
- Sağdaki kutular: Ctrl+Alt+Del, Oran (Sığdır, %100, %75, %50, tam ekran), Kalite, Bağlantılar, Taşı, Küçült, Kapat
- Bağlantılar: pano ve dosya, diskler, yazıcılar, ses, mikrofon, USB / aygıtlar, akıllı kart, seri port; her bilgisayar için ayrı hatırlanır
- Aynı anda birden çok bağlantı; hepsi görev çubuğunda tek simge altında toplanır, ana pencere kapansa da sürer
- Tema: Windows ile aynı (varsayılan), Beyaz, Siyah

## Gerekenler
- Windows 10 / 11, ek kurulum gerekmez
- Bağlanılacak bilgisayarda Uzak Masaüstü açık olmalı (Windows Home'a bağlanılamaz)

## Sürümler
- **1.4** Sesle yazma programı (F8 gibi kısayolu olan) bağlantı penceresi açıkken de çalışır: tuş karşıya gitmez, yazı karşıda imlecin olduğu yere yapışır
- **1.3** Güncelleme bağlantısı yeniden dener, sorun olursa nedenini yazar
- **1.2** Kur / Güncelle / Kaldır penceresi, yeni sürümü kendisi bulur ve tek düğmeyle günceller; bağlantılar görev çubuğunda tek simge altında toplanır, logodaki oklar turuncu
- **1.0** İlk sürüm

## Derleme
Linux'ta `mono-mcs` ve `binutils-mingw-w64-x86-64` ile: `git clone https://github.com/mono/reference-assemblies ../reference-assemblies && bash derle.sh`

## Lisans
MIT
