# 📒 Çalışma Notlarım

Bu klasör projeyi yaparken **öğrenmem gereken kavramların** defteri. Her gün için ayrı bir dosya var.

## Nasıl çalışırım?
1. O günün dosyasını aç (`gun-01-...md`).
2. "Kavramlar" bölümünü oku. Anlamadığım her başlık için **yeni bir Claude sohbeti** açıp aşağıdaki şablonla sor.
3. "Hocanın sorabileceği sorular" bölümünde cevaplara bakmadan önce kendi cevabımı yüksek sesle söyle.
4. "Kendin dene" maddelerini gerçekten projede yap (sonra değişiklikleri geri al: `git restore .`).
5. `kavram-listesi.md` içinde öğrendiğim kavramın kutusunu işaretle: `[ ]` → `[x]`.

## Başka sohbette kavram çalışırken kullanacağım hazır mesaj
```
Ben Web Programlama dersinde ASP.NET Core MVC ile veteriner kliniği projesi yapıyorum,
seviyem başlangıç. Bana "<KAVRAM>" konusunu anlat:
1) Günlük hayattan bir benzetmeyle ne olduğunu,
2) Neden var, hangi problemi çözüyor,
3) Benim projemden (C:\projeler\web-projesi-mvc-veteriner) gerçek bir örnek üzerinden nasıl çalıştığını,
4) Hocanın sunumda sorabileceği 3 soru ve kısa cevaplarını,
5) Sonunda beni 3 soruyla test et, cevaplarımı değerlendir.
Kodu DEĞİŞTİRME, sadece anlat.
```

## Dosyalar
- [kavram-listesi.md](kavram-listesi.md) — tüm proje boyunca öğrenilecek kavramlar (kontrol listesi)
- [gun-01-proje-iskeleti.md](gun-01-proje-iskeleti.md) — HTTP, MVC, Program.cs, Git
- [gun-02-veritabani-ef-core.md](gun-02-veritabani-ef-core.md) — Veritabanı, EF Core, Migration, ilişkiler, SSMS rehberi, ER diyagramı
- [gun-03-identity-giris-kayit.md](gun-03-identity-giris-kayit.md) — Identity, roller, şifre hash, cookie, CSRF, kayıt/giriş, deneme hesapları
- [gun-04-admin-paneli-crud.md](gun-04-admin-paneli-crud.md) — Admin area, CRUD, servis katmanı, çoka-çok güncelleme, aralık çakışması, tr-TR kültür
- [gun-05-evcil-hayvan-asi-sahiplik.md](gun-05-evcil-hayvan-asi-sahiplik.md) — IDOR ve sahiplik kontrolü, claim, 404 vs 403, dosya yükleme, evcil hayvan + aşı CRUD
- [gun-06-randevu-cakisma.md](gun-06-randevu-cakisma.md) — Randevu servisi, çakışma formülü, müsaitlik, snapshot, durum makinesi, randevu alma ekranı
