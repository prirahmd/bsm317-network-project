# BSM317 — Bilgisayar Ağları (Proyek Kelompok 5 Orang)

**Bartın Üniversitesi** — Fakultas Teknik, Arsitektur, dan Desain (*Bilgisayar Mühendisliği*)  
**Tahun Akademik:** 2026/2027 Semester Ganjil (*Güz*)  
**Dosen Pengampu:** Dr. Öğr. Üyesi Murat Uysal

---

## 1. Daftar Anggota Tim

Isi lengkap sebelum hari presentasi (dipakai juga untuk e-mail pengumpulan ke dosen).

| No | Peran | Nama Lengkap | NIM (*Öğrenci No*) | Kode MK | Modul Utama | File Tanggung Jawab |
| :- | :---- | :----------- | :----------------- | :------ | :---------- | :------------------ |
| 1 | Anggota 1 | *(isi nama)* | *(isi NIM)* | BSM317 | TELNET | `TELNETServer.cs`, `TELNETServer.conf` |
| 2 | Anggota 2 | *(isi nama)* | *(isi NIM)* | BSM317 | DHCP | `DynamicHost.cs`, `DHCPServer.cs`, `DHCPServer.conf` |
| 3 | Anggota 3 | *(isi nama)* | *(isi NIM)* | BSM317 | DNS | `DNSServer.cs`, `DNSServer.conf` |
| 4 | Anggota 4 | *(isi nama)* | *(isi NIM)* | BSM317 | HTTP | `HTTPServer.cs`, `HTTPServer.conf`, `www/` |
| 5 | Anggota 5 | *(isi nama)* | *(isi NIM)* | BSM317 | Log (UDP) | `LoggerHost.cs`, `LoggerHost.conf`, `LogServer.cs`, `LogServer.conf` |

---

## 2. Peta IP & Port Standar (`127.0.0.0/8`)

| Aplikasi | Tipe | IP Default | Port / Protokol | Catatan |
| :------- | :--- | :--------- | :-------------- | :------ |
| `TELNETServer` | `StaticHost` | `127.0.0.1` | TCP `23` | Remote CLI + opsi ECHO |
| `DynamicHost` | `Host` | *(dinamis dari DHCP)* | UDP client | Argumen MAC opsional atau acak |
| `DHCPServer` | `StaticHost` | `127.0.0.2` | UDP `67` | Pool `127.0.0.100`–`127.0.0.150` (lease `3600s`) |
| `DNSServer` | `StaticHost` | `127.0.0.3` | UDP/TCP `53` | Record `NS` & `A` dari `DNSServer.conf` |
| `HTTPServer` | `StaticHost` | `127.0.0.4` | TCP `80` | `GET`, `HEAD`; `200`, `400`, `404`; root `www` |
| `LogServer` | `StaticHost` | `127.0.0.5` | UDP `5514` | Simpan maks `100` log di memori |
| `LoggerHost` | `Host` | `127.0.0.9` | UDP client | Kirim log ke `127.0.0.5:5514` |

Perintah dasar wajib semua `Host`: `show ip`, `echo <message>`, `exit`, `quit`.  
Semua server (`StaticHost`) dapat membaca IP dari file `.conf` atau di-*override* lewat argumen CLI.

---

## 3. Cara Kompilasi (Wajib C# 5!)

Gunakan script bantu `compile.bat` di folder ini:

```bat
:: Kompilasi satu file
compile.bat TELNETServer.cs

:: Kompilasi semua file *.cs di folder ini
compile.bat
```

Atau jalankan `csc.exe` langsung:

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /langversion:5 /nologo TELNETServer.cs
```

---

## 4. Setup Lingkungan Windows

Jalankan **PowerShell / Command Prompt sebagai Administrator** untuk mengaktifkan fitur **Telnet Client** (dipakai menguji `TELNETServer` dan request invalid ke `HTTPServer` port `80`):

```bat
dism /online /Enable-Feature /FeatureName:TelnetClient
```

*(Alternatif GUI: buka **Turn Windows features on or off** → centang **Telnet Client** → OK.)*

Untuk menjalankan server pada port `< 1024` (`23`, `53`, `67`, `80`), buka terminal sebagai **Administrator** dan pastikan tidak ada layanan lain (IIS/Apache/Docker) yang memakai port `80` atau `53`.

---

## 5. Aturan Wajib Proyek

1. **C# 5 murni** — dilarang memakai fitur C# 6+ seperti `$"..."` (*string interpolation*), `?.` (*null-conditional*), `nameof`, *expression-bodied members*, atau deklarasi `out` inline.
2. **1 file `.cs` tunggal per aplikasi** — tidak boleh dipecah ke beberapa file `.cs`.
3. **Upload terpisah di GitHub** — **dilarang** mengunggah dalam format `.zip` atau arsip lain.
4. **Laporan PDF tanpa AI agent** — bantuan AI hanya diizinkan untuk kode aplikasi, **bukan** laporan proyek. Dilarang berbagi materi dengan kelompok lain.
5. **Pengumpulan Hari H** — kirim e-mail ke dosen saat jam kuliah presentasi berisi link repo GitHub + NIM, nama lengkap, dan kode mata kuliah kelima anggota. Pastikan repository sudah diubah menjadi **Public** sebelum presentasi.
