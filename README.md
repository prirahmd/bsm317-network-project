# BSM317 — Bilgisayar Ağları (5 Kişilik Grup Projesi)

**Bartın Üniversitesi** — Mühendislik, Mimarlık ve Tasarım Fakültesi (*Bilgisayar Mühendisliği*)  
**Akademik Yıl:** 2026/2027 Güz Dönemi  
**Ders Sorumlusu:** Dr. Öğr. Üyesi Murat Uysal

---

## 1. Ekip Üyeleri

Sunum gününden önce eksiksiz doldurulmalıdır.

| No | Ad Soyad | Ana Modül | Sorumlu Dosyalar |
| :- | :------- | :-------- | :--------------- |
| 1 | *(henüz seçilmedi)* | TELNET | `TELNETServer.cs`, `TELNETServer.conf` |
| 2 | *(henüz seçilmedi)* | DHCP | `DynamicHost.cs`, `DHCPServer.cs`, `DHCPServer.conf` |
| 3 | *(henüz seçilmedi)* | DNS | `DNSServer.cs`, `DNSServer.conf` |
| 4 | Afif Agung Prirahmada | HTTP | `HTTPServer.cs`, `HTTPServer.conf`, `www/` |
| 5 | Timur Daulbaev | Log (UDP) | `LoggerHost.cs`, `LoggerHost.conf`, `LogServer.cs`, `LogServer.conf` |

---

## 2. Standart IP ve Port Haritası (`127.0.0.0/8`)

| Uygulama | Tür | Varsayılan IP | Port / Protokol | Açıklama |
| :------- | :-- | :------------ | :-------------- | :------- |
| `TELNETServer` | `StaticHost` | `127.0.0.1` | TCP `23` | Uzaktan CLI + ECHO seçeneği |
| `DynamicHost` | `Host` | *(DHCP'den dinamik)* | UDP istemci | İsteğe bağlı veya rastgele MAC argümanı |
| `DHCPServer` | `StaticHost` | `127.0.0.2` | UDP `67` | Havuz `127.0.0.100`–`127.0.0.150` (kira `3600s`) |
| `DNSServer` | `StaticHost` | `127.0.0.3` | UDP/TCP `53` | `DNSServer.conf` içinden `NS` ve `A` kayıtları |
| `HTTPServer` | `StaticHost` | `127.0.0.4` | TCP `80` | `GET`, `HEAD`; `200`, `400`, `404`; kök dizin `www` |
| `LogServer` | `StaticHost` | `127.0.0.5` | UDP `5514` | Bellekte en fazla `100` log saklar |
| `LoggerHost` | `Host` | `127.0.0.9` | UDP istemci | `127.0.0.5:5514` adresine log gönderir |

Tüm `Host` uygulamaları için zorunlu temel komutlar: `show ip`, `echo <message>`, `exit`, `quit`.  
Tüm sunucular (`StaticHost`) IP adresini `.conf` dosyasından okuyabilir veya CLI argümanıyla geçersiz kılabilir (*override*).

---

## 3. Derleme Talimatları (C# 5 Zorunludur!)

Bu klasördeki `compile.bat` yardımcı betiğini kullanın:

```bat
:: Tek bir dosyayı derle
compile.bat TELNETServer.cs

:: Bu klasördeki tüm *.cs dosyalarını derle
compile.bat
```

Veya `csc.exe` derleyicisini doğrudan çalıştırın:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /langversion:5 /nologo TELNETServer.cs
```

---

## 4. Windows Ortam Kurulumu

**Telnet İstemcisi** özelliğini etkinleştirmek için **PowerShell / Komut İstemi** penceresini **Yönetici olarak** çalıştırın (`TELNETServer` ve port `80` üzerindeki `HTTPServer` geçersiz istek testleri için kullanılır):

```bat
dism /online /Enable-Feature /FeatureName:TelnetClient
```

*(Grafik arayüz alternatifi: **Windows özelliklerini aç veya kapat** → **Telnet İstemcisi** kutucuğunu işaretleyin → Tamam.)*

Port `< 1024` (`23`, `53`, `67`, `80`) üzerinde sunucu çalıştırmak için terminali **Yönetici olarak** açın ve `80` veya `53` portunu kullanan başka bir servis (IIS/Apache/Docker) olmadığından emin olun.

---

## 5. Zorunlu Proje Kuralları

1. **Saf C# 5** — `$"..."` (*string interpolation*), `?.` (*null-conditional*), `nameof`, *expression-bodied members* veya satır içi `out` bildirimi gibi C# 6+ özellikleri kullanılamaz.
2. **Uygulama başına tek `.cs` dosyası** — kod birden fazla `.cs` dosyasına bölünmemelidir.
3. **GitHub'a ayrı dosyalar halinde yükleme** — `.zip` veya başka bir arşiv biçiminde yükleme **yasaktır**.
4. **Yapay zeka aracı olmadan PDF raporu** — yapay zeka desteği yalnızca uygulama kodu için serbesttir, proje raporu için **yasaktır**. Başka gruplarla içerik paylaşımı kesinlikle yasaktır.
5. **Teslim Günü** — sunum ders saatinde hocaya GitHub repo bağlantısı + 5 üyenin öğrenci numarası, ad soyad ve ders kodunu içeren bir e-posta gönderin. Sunumdan önce deponun **Public** olduğundan emin olun.
