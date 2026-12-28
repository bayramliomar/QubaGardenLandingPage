# ADR-0017 — Statistikada hər addımın öz vaxtı var

**Status:** Accepted
**Tarix:** 2026-12-28

## Kontekst

Paneldə yalnız bölmələrin vaxtı yazılırdı, basılan düymənin yanında isə basıldığı an ([ADR-0014](0014-visitor-journeys.md)). Sahibkar ümumi vaxtın nəyə getdiyini görə bilmirdi.

## Qərar

1. **Addım növbəti addıma qədər çəkir,** sonuncu isə girişin sonuna qədər. Cəmi həmişə girişin vaxtına bərabərdir.
2. **Bağlanma da yazılır:** video, otağın şəkilləri, 3D evin tam ekranı və söhbət bağlananda brauzer bölməni yenidən yazır (`countReturn`).
3. **"Əməkdaşlıq" və "Məxfilik" səhifələri** bölmə kimi sayılır.

## Nəticələr

- Bu tarixə qədərki girişlərdə bağlanma yoxdur: videonun vaxtına ondan sonra səhifədə keçən vaxt da daxil ola bilər.
- Səhifənin üstündə açılan yeni pəncərə bağlananda `countReturn` çağırmalıdır.
