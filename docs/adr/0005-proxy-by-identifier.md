# ADR-0005 — Proxy URL yox, identifikator qəbul edir

**Status:** Accepted
**Tarix:** 2026-12-20

## Kontekst

Mövcud endpoint kənardan verilən URL-i server tərəfindən çəkir:

```
GET /api/availability?url=https://www.airbnb.com/calendar/ical/…?t=SECRET
```

İki ayrı problem var:

**1. Token sızması ([K-1](../ROADMAP.md))** — client URL-i özü qurduğuna görə gizli token client koduna düşməlidir. Yoxlanılıb: 5 token `dist/public/assets/index-*.js` faylındadır. Saytı açan hər kəs bütün rezervasiya təqvimini oxuya bilər.

**2. SSRF səthi ([K-2](../ROADMAP.md))** — server kənardan gələn ünvana sorğu göndərir. Host allowlist var, amma naxışın özü risklidir: allowlist genişlənə, redirect izlənə, parsing fərqi yarana bilər.

## Qərar

Endpoint URL yox, **daxili identifikator** qəbul edir:

```
GET /api/availability/floor1
GET /api/availability/floor2
GET /api/availability/whole
```

Server hansı feed olduğunu konfiqurasiyadan (`Channels__Airbnb__Floor1__ImportUrl`) özü bilir. Client heç vaxt URL görmür və göndərmir.

## Nəticələr

**Müsbət**
- Token heç vaxt client-ə getmir — K-1 kökündən həll olunur
- **SSRF səthi yox olur** — kənardan URL qəbul edilmədiyinə görə hücum vektoru qalmır
- Server tərəfdə keşləmə mümkündür (5 dəq) → OTA-lara yük azalır, rate limit riski düşür
- Cavab birləşdirilmiş ola bilər — bir bölmənin bütün feed-ləri bir sorğuda

**Mənfi**
- Yeni feed əlavə etmək üçün konfiqurasiya dəyişikliyi və deploy lazımdır (əvvəl client-dən istənilən URL verilə bilirdi)
- Bu, əslində **üstünlükdür** — təsadüfi və ya zərərli feed əlavə edilməsinin qarşısını alır

**Vacib qeyd**
Tokenlər artıq sızıb. Bu dəyişiklikdən sonra onlar **hər üç platformada rotate edilməlidir** — köhnələri etibarsız saymaq lazımdır. Yalnız kodu düzəltmək kifayət deyil.

## Baxılan alternativlər

| Alternativ | Niyə yox |
|---|---|
| **Allowlist-i sərtləşdirmək** | SSRF-i azaldar, amma token sızmasını həll etməz — client hələ də URL-i bilməlidir |
| **Tokeni client-də şifrələmək** | Şifrə də client-dədir. Brauzerə gedən hər şey publikdir |
| **İmzalanmış qısamüddətli URL** | Mürəkkəbdir və heç bir üstünlük vermir — server onsuz da hansı feed olduğunu bilir |
