# Veteriner Klinigi Randevu ve Hasta Takip Sistemi

| Bilgi | Detay |
| :--- | :--- |
| **Öğrenci Adı Soyadı** | Hazel Bektaş |
| **Öğrenci Numarası** | B241210006 |
| **Ders / Şube** | Web Programlama |
| **GitHub Deposu** | [https://github.com/HazelBektas/veteriner-klinigi-projesi](https://github.com/HazelBektas/veteriner-klinigi-projesi) |

---

## 1. Proje Tanıtımı ve Mimari

**VetKlinik**, evcil hayvan sahiplerinin, veteriner hekimlerin ve klinik yöneticisinin (Admin) tek bir platform üzerinden muayene, aşı takvimi ve randevu süreçlerini yönetebildiği ASP.NET Core MVC tabanlı bir web uygulamasıdır.

### Temel Mimari Özellikler
* **Katmanlı Servis Mimarisi:** Tüm iş kuralları (uygun saat hesaplama, randevu çakışma kontrolü, aşı takibi) merkezi **`ClinicService`** katmanında toplanmıştır. MVC sayfaları, REST API uçları ve MCP araçları aynı servisi kullanır.
* **Rol Tabanlı Yetkilendirme (ASP.NET Core Identity):**
  * **Admin:** Klinik hizmetlerini yönetir, yeni veteriner hekim ekler ve tüm randevuları görüntüler.
  * **Veteriner:** Yalnızca kendi randevularını görüntüler, durumlarını (`Bekliyor`, `Onaylandı`, `Tamamlandı`) günceller ve muayene notu ekler.
  * **Üye (Hayvan Sahibi):** Evcil hayvanlarını ve aşı geçmişini kaydeder, dinamik olarak uygun hekim/saat seçerek randevu alır ve kendi randevularını takip eder. Yönetim paneline erişimi yoktur.
* **Çakışma Önleme & Doğrulama:** Randevu ekranında dolu saatler kırmızı `[Dolu]` etiketiyle gösterilir. Kullanıcı dolu bir saati seçip göndermeye çalıştığında sistem çakışmayı yakalar ve kullanıcıya uyarı mesajı döner.

---

## 2. Veritabanı Modeli (ER Diyagramı)

Uygulama veritabanı **Entity Framework Core (SQLite)** kullanılarak Code-First yaklaşımıyla oluşturulmuştur.

![ER Diyagramı](screenshots/er-diyagrami.jpg)

### Tablolar ve İlişkiler
* **`ApplicationUser`:** Identity kullanıcı bilgilerini (`Id`, `FullName`, `Email`, `UserName`) tutar. Bir kullanıcının birden fazla evcil hayvanı olabilir (`1:N`). Veteriner rolündeki kullanıcılar **`Veteriner`** tablosuyla bire-bir (`1:1`) ilişkilidir.
* **`EvcilHayvan`:** Hayvanların `Ad`, `Tur`, `Irk`, `Yas` bilgilerini ve sahibi olan kullanıcıya referansını (`SahipId`) saklar. Bir hayvanın birden çok aşı kaydı ve randevusu olabilir.
* **`Asi`:** Evcil hayvanlara ait geçmiş ve yaklaşan aşı kayıtlarını (`AsiAdi`, `YapilmaTarihi`, `SonrakiTarih`) tutar.
* **`Veteriner`:** Hekimlerin `AdSoyad`, `UzmanlikAlani` ve kullanıcı hesabı (`UserId`) bilgilerini içerir.
* **`Hizmet`:** Klinikte sunulan hizmetleri (`Ad`, `Aciklama`, `SureDakika`, `Ucret`) tanımlar.
* **`VeterinerHizmet`:** Hangi veterinerin hangi hizmetleri verebildiğini belirten çoka-çok (`N:M`) ara tablodur.
* **`VeterinerProgrami`:** Hekimlerin haftalık çalışma günlerini ve saat aralıklarını (`Gun`, `BaslangicSaati`, `BitisSaati`) tutar.
* **`Randevu`:** Seçilen `EvcilHayvan`, `Hizmet`, `Veteriner`, tarih/saat (`BaslangicTarihSaat`) ve durum (`Durum`) bilgilerini saklar.

---

## 3. REST API Uçları

REST API uçları entity yerine **DTO (`HizmetDto`, `VeterinerDto`, `UygunSaatDto`)** döndürür ve standart HTTP durum kodlarını (`200 OK`, `201 Created`, `400 Bad Request`, `401 Unauthorized`) kullanır.

| Metot | Endpoint | Açıklama | Yetki |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/hizmetler` | Tüm klinik hizmetlerini DTO listesi olarak döner. | Herkese Açık |
| `GET` | `/api/klinik/veterinerler` | Tüm veteriner hekimleri ve verdikleri hizmetleri döner. | Herkese Açık |
| `GET` | `/api/klinik/uygun-saatler?hizmetId=1&tarih=2026-12-24` | Seçilen hizmet ve tarihte boş olan hekim/saatleri LINQ ile filtreler. | Herkese Açık |
| `GET` | `/api/klinik/asi-takvimi?hayvanAdi=...` | Giriş yapmış kullanıcının evcil hayvanlarının aşı takvimini döner. | Giriş Gerekli |
| `POST` | `/api/klinik/randevu-olustur` | Ortak servis katmanıyla yeni randevu oluşturur (`201 Created`). | Giriş Gerekli |

### Örnek İstek ve Yanıt (`GET /api/klinik/hizmetler`)
```json
[
  {
    "id": 1,
    "ad": "Genel Muayene",
    "aciklama": "Detaylı fiziksel kontrol",
    "sureDakika": 30,
    "ucret": 500
  },
  {
    "id": 2,
    "ad": "Aşı Uygulaması",
    "aciklama": "Karma, kuduz veya iç-dış parazit",
    "sureDakika": 20,
    "ucret": 400
  }
]
```

---

## 4. Yapay Zekâ Entegrasyonu (MCP – Model Context Protocol)

Uygulama `/mcp` altında yetkilendirme (`[Authorize]`) ile korunan bir MCP sunucusu barındırır. Araçlar doğrudan oturum açmış kullanıcının kimliğini (`UserManager.GetUserId(User)`) kullanarak yalnızca ilgili kullanıcının verisini döndürür.

* **`uygun_saatler(hizmetId, tarih)`:** Seçilen hizmet ve tarih için uygun veteriner hekimleri ve boş randevu saatlerini listeler.
* **`asi_takvimi(sahipId, hayvanAdi)`:** Oturum açan kullanıcının evcil hayvanlarına ait geçmiş ve yaklaşan aşı kayıtlarını getirir.
* **`randevu_olustur(...)`:** Çakışma kontrolü yaparak `Bekliyor` durumunda yeni randevu oluşturur.

---

## 5. Ekran Görüntüleri

### Ana Sayfa
Ziyaretçileri karşılayan sade ana sayfa; evcil hayvan & aşı takibi, akıllı randevu planlama ve REST API / MCP hızlı erişim butonlarını içerir.
![Ana Sayfa](screenshots/ana-sayfa.png)

### REST API Çıktısı (`/api/klinik/hizmetler`)
DTO tabanlı olarak sunulan klinik hizmetlerinin JSON formatındaki canlı çıktısı.
![REST API Hizmetler](screenshots/api-hizmetler.png)

### MCP Araçları (`/mcp/tools`)
Yalnızca giriş yapmış kullanıcıların erişebildiği, sistemdeki MCP araçlarını ve giriş şemalarını listeleyen uç nokta.
![MCP Araçları](screenshots/mcp-tools.png)

### Veteriner Yönetim Paneli (`Randevu Yönetimi`)
Veteriner hekimin kendisine ait randevuları görüntülediği, durumlarını (`Bekliyor`, `Onaylandı`, `Tamamlandı`) güncellediği ve muayene notu eklediği ekran.
![Veteriner Paneli](screenshots/veteriner-paneli.png)

### Admin Paneli – Veteriner Hekimler
Admin rolüne özel veteriner listesi; hekimlerin uzmanlık alanlarını, verdikleri hizmetleri ve çalışma programlarını gösterir. `+ Yeni Veteriner` butonu yalnızca Admin'de görünür.
![Admin Veterinerler](screenshots/admin-veterinerler.png)

### Admin Paneli – Yeni Veteriner Hekim Ekleme
Admin'in sisteme yeni veteriner hekim tanımladığı, giriş bilgilerini belirlediği ve hekimin vereceği hizmetleri seçtiği form.
![Yeni Veteriner Ekle](screenshots/admin-veteriner-ekle.png)

### Admin Paneli – Klinik Hizmetleri
Admin'in klinik hizmetlerini ekleyip düzenleyebildiği ve silebildiği yönetim ekranı.
![Klinik Hizmetleri](screenshots/admin-hizmetler.png)

### Kullanıcı Arayüzü (`Randevularım`)
Normal üye hesabıyla giriş yapıldığında üst menüde `Yönetim Paneli` görünmez; kullanıcı yalnızca kendi evcil hayvanlarını ve randevularını yönetir.
![Kullanıcı Randevularım](screenshots/kullanici-randevularim.png)

### Randevu Çakışma Uyarısı
Dolu olan bir saat aralığı tekrar seçilmeye çalışıldığında `ClinicService` çakışmayı yakalar ve ekranda uyarı mesajı gösterir.
![Çakışma Uyarısı](screenshots/cakisma-uyarisi.png)

---

## 6. Kurulum ve Çalıştırma

Projeyi yerel ortamınızda çalıştırmak için:

```bash
git clone [https://github.com/HazelBektas/veteriner-klinigi-projesi.git](https://github.com/HazelBektas/veteriner-klinigi-projesi.git)
cd veteriner-klinigi-projesi/VetKlinik
dotnet restore
dotnet run