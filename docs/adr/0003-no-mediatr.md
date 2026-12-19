# ADR-0003 — MediatR istifadə edilmir

**Status:** Accepted
**Tarix:** 2026-12-20

## Kontekst

.NET-də Clean Architecture layihələrində use case-ləri idarə etmək üçün ənənəvi olaraq **MediatR** istifadə olunur (CQRS, pipeline behavior-lar).

MediatR 2025-dən etibarən kommersiya istifadəsi üçün **ödənişli lisenziya** tələb edir.

## Qərar

MediatR istifadə edilmir. Hər use case **adi sinifdir**, DI ilə inject olunur:

```
Application/Availability/CreateBlockHandler.cs
    → Task<Result<BlockDto>> Handle(CreateBlockCommand cmd, CancellationToken ct)
```

Pipeline məsələləri (logging, validation, transaction) **decorator naxışı** ilə həll olunur — DI konteynerində handler-in üzərinə sarınır.

## Nəticələr

**Müsbət**
- Lisenziya riski və xərci yoxdur
- Bir abstraksiya qatı az — `Handle` çağırışı birbaşa görünür, "sehr" yoxdur
- Stack trace oxunaqlıdır
- Endpoint → handler keçidi IDE-də "Go to definition" ilə izlənir

**Mənfi**
- Pipeline-ı əl ilə qurmaq lazımdır (decorator və ya DI extension)
- Handler-lər endpoint-də açıq şəkildə inject edilir — `IMediator` kimi tək giriş nöqtəsi yoxdur

**Azaldıcı tədbirlər**
- Decorator-lar bir dəfə yazılır və bütün handler-lərə tətbiq olunur
- `Scrutor` kimi yüngül DI köməkçisi avtomatik registrasiya üçün istifadə oluna bilər

## Baxılan alternativlər

| Alternativ | Niyə yox |
|---|---|
| **MediatR (ödənişli)** | Verdiyi dəyər bu layihənin həcmində lisenziya xərcini əsaslandırmır |
| **MediatR köhnə versiyası** | Təhlükəsizlik yeniləməsi almır — qəbuledilməzdir |
| **Wolverine** | MIT lisenziyalıdır, amma daha çox konsepsiya gətirir; sadə handler kifayətdir |
