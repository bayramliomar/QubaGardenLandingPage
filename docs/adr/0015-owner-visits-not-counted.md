# ADR-0015 — Sahibkarın öz girişləri sayılmır

**Status:** Accepted
**Tarix:** 2026-12-27

## Kontekst

Sahibkar saytı özü də tez-tez açır və sınaqdan keçirir. İlk üç gündə girişlərin yarısı bir ünvandan gəlib: statistikada qonaqlar görünmür ([ADR-0011](0011-visit-statistics.md), [ADR-0014](0014-visitor-journeys.md)).

## Qərar

1. **Sahibkarı panel tanıyır.** Panelə daxil olmuş adamın IP ünvanı `owner_addresses` cədvəlinə yazılır. IP əllə yazılmır.
2. **7 gün.** Həmin ünvandan son 7 günün girişləri və növbəti 7 günün yeni girişləri sahibkarındır (`site_visits.is_owner`). Panel hər açılanda müddət yenilənir.
3. **Heç nə silinmir.** Girişlər bazada qalır, amma rəqəmlərdə, siyahıda və botun hesabatında yoxdur. Paneldə neçə girişin çıxarıldığı yazılır.
4. Sahibkarın ünvanı 7 gün görünməsə, silinir. Ehtiyat nüsxəyə düşmür.

Alternativ, cihazda nişan saxlamaq, rədd edildi: sayt ziyarətçinin cihazında heç nə saxlamır, keçmiş girişlər də siyahıda qalardı.

## Nəticələr

- Sahibkar başqa internetdən girəndə, paneli həmin internetdən bir dəfə açmalıdır.
- Eyni ünvandan girən başqa adam (evin Wi-Fi-ı, eyni mobil operator) da həmin müddətdə sayılmır.
- Panel yalnız IPv4 ilə açılır. Sayta IPv6 ilə giriş tanınmır.
