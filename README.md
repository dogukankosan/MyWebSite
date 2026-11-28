
# 🌐 MyWebSite

![License](https://img.shields.io/github/license/dogukankosan/MyWebSite)
![Stars](https://img.shields.io/github/stars/dogukankosan/MyWebSite)
![Last Commit](https://img.shields.io/github/last-commit/dogukankosan/MyWebSite)

> **MyWebSite**: Kişisel veya kurumsal portföy, blog ve içerik yönetimi için geliştirilmiş, mobil uyumlu ve modern bir web sitesi projesi.

---

## 🚀 Özellikler

- ⚡ Hızlı ve responsive (mobil uyumlu) tasarım
- 🛠️ Modern web teknolojileri: HTML5, CSS3, JavaScript, Bootstrap
- 👤 Yönetici paneliyle içerik ve proje yönetimi
- 🖼️ Proje ekleme/güncelleme, görsel yükleme ve dinamik portföy listesi
- 💬 Blog, CV, sosyal medya ve iletişim bölümleri
- 📧 SMTP üzerinden mail gönderme ve test maili
- 🔒 Admin paneli için yetkilendirme (role-based)
- 🌍 SEO ve erişilebilirlik desteği
- 🧩 Temiz, modüler ve kolay genişletilebilir kod yapısı

---

## 🏗️ Teknik Altyapı

- **Backend:** ASP.NET Core MVC (C#)
- **Frontend:** Bootstrap tabanlı responsive tasarım, Razor view’lar, modern HTML/CSS
- **Veritabanı:** SQL Server, işlemler için stored procedure kullanımı
- **Mail Servisi:** SMTP ile entegre, yönetici panelinden ayarlanabilir (AdminMailController ve MailSender.cs ile)
- **Güvenlik:** Yetkilendirme ([Authorize]) ile sadece admin erişimli bölümler
- **Kod Standartları:** Temiz ve okunabilir C#, validator’larla model doğrulama (FluentValidation)
- **Statik Dosyalar:** wwwroot altında organize JS, CSS ve görseller

---

## 📸 Ekran Görüntüsü


<img width="1912" height="1013" alt="myweb" src="https://github.com/user-attachments/assets/d16058e3-f411-4e10-a742-aabf3a8e3411" />



---

## 🛠️ Kurulum

### 1. Veritabanı

1. SQL Server'da boş bir veritabanı oluşturun (ör. `MyWebSite`).
2. Bu veritabanı seçiliyken `Database/MyWebSite_Kurulum.sql` dosyasını çalıştırın.
   Script tüm tabloları, indeksleri ve stored procedure'leri oluşturur; tekrar çalıştırılabilir.

```powershell
sqlcmd -S . -E -Q "CREATE DATABASE MyWebSite"
sqlcmd -S . -E -d MyWebSite -f 65001 -i Database\MyWebSite_Kurulum.sql
```

Script ilk kurulum için varsayılan bir yönetici hesabı ekler:

| Kullanıcı | Şifre |
|---|---|
| `admin` | `Admin.12345` |

> ⚠️ İlk girişten sonra şifreyi admin panelinden **mutlaka değiştirin**. Hakkımda, sosyal medya ve mail ayarları da örnek değerlerle gelir; panelden doldurun.

### 2. Bağlantı ayarı

Bağlantı bilgisini repoya eklemeyin. Geliştirme için `appsettings.Development.json` dosyasına, sunucuda ise sunucudaki `appsettings.json` dosyasına yazın:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=MyWebSite;Trusted_Connection=True;Encrypt=False;"
}
```

### 3. Şifreleme anahtarı (SMTP şifresi)

Admin panelinden kaydedilen mail şifresi AES-256-GCM ile şifrelenir. Anahtar repoda tutulmaz; 32 baytlık rastgele bir değeri Base64 olarak tanımlayın:

```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

- Geliştirme: `appsettings.Development.json` → `"Encryption": { "Key": "<base64>" }`
- Sunucu: sunucudaki `appsettings.json` → aynı blok (bu dosyayı repoya göndermeyin)

> Anahtar değişirse kayıtlı mail şifresi çözülemez; şifreyi panelden yeniden girin. Anahtar tanımlı değilse yeni mail şifresi kaydedilemez.

### 4. Ghostscript (PDF önizleme)

Sertifika PDF önizlemeleri için `Native/ghostscript/gsdll64.dll` gereklidir (repoya dahil değildir).
[Ghostscript](https://ghostscript.com/releases/gsdnld.html) 64-bit kurulumundaki `gsdll64.dll` dosyasını bu klasöre kopyalayın.

### 5. Çalıştırma

```bash
git clone https://github.com/dogukankosan/MyWebSite.git
cd MyWebSite
dotnet restore
dotnet run
```

---

## ⚡ Kullanım

- Siteyi başlatınca yönetici paneli (/Admin...) ile içerik, proje ve kullanıcı yönetimini kolayca yapabilirsiniz.
- Proje ekleme/güncelleme formlarında görsel yükleyebilir, proje detaylarını ve linklerini girebilirsiniz.
- İletişim ve mail işlemleri için SMTP ayarlarını admin panelinden güncelleyebilirsiniz.

---

## 📁 Proje Yapısı

```
MyWebSite/
├── Controllers/           # MVC controller'lar (Admin paneli, mail, proje vs.)
├── Models/                # Veri modelleri (Projeler, kullanıcılar, mail ayarları)
├── Views/                 # Razor view dosyaları (Kullanıcı ve admin arayüzleri)
├── Classes/               # Yardımcı sınıflar (SQLCrud, MailSender vb.)
├── Business/              # Validator ve iş kuralları
├── wwwroot/               # JS, CSS ve görseller
│   ├── AdminThema/
│   ├── js/
│   └── img/
├── appsettings.json       # Ayar dosyası
└── README.md
```

## 🤝 Katkı

Katkı sağlamak için projeyi forklayabilir ve pull request gönderebilirsiniz.

---

## 📄 Lisans

MIT License

---

## 📬 İletişim

- 👨‍💻 Geliştirici: [@dogukankosan](https://github.com/dogukankosan)  
- 🐞 Suggestions or issues: [Issues sekmesi](https://github.com/dogukankosan/LogoWhatsappEntegrasyon/issues)

---

