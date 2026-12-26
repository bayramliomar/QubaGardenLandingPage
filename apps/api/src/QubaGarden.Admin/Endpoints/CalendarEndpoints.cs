using System.Security.Claims;
using FluentValidation;
using QubaGarden.Admin.Security;
using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Availability;
using QubaGarden.Application.Calendar;
using QubaGarden.Domain.Calendar;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Units;

namespace QubaGarden.Admin.Endpoints;

/// <param name="Start">İlk bağlı gecə.</param>
/// <param name="End">Çıxış günü — özü daxil deyil.</param>
internal sealed record DatesRequest(UnitId Unit, DateOnly Start, DateOnly End, bool Confirmed = false, string? Note = null);

internal static class CalendarEndpoints
{
    private const int MaxWindowDays = 400;

    public static void MapCalendar(this RouteGroupBuilder api)
    {
        var calendar = api.MapGroup("/calendar");
        calendar.MapGet(string.Empty, GetAsync);
        calendar.MapPost("/preview", PreviewAsync).Validate(new DatesValidator());
        calendar.MapPost("/close", CloseAsync).Validate(new DatesValidator()).RequireRateLimiting(RateLimits.Calendar);
        calendar.MapPost("/open", OpenAsync).Validate(new DatesValidator()).RequireRateLimiting(RateLimits.Calendar);
        // Limitsizdir: geri almaq yalnız gözləyən dəyişikliyə təsir edir və həmişə mümkün olmalıdır.
        calendar.MapPost("/undo", UndoAsync).Validate(new DatesValidator());
    }

    /// <summary>Hər bölmə üçün onu bağlayan bütün bloklar — digər bölmədən təsir edənlər də daxil.</summary>
    private static async Task<IResult> GetAsync(
        DateOnly from, DateOnly to,
        IBlockReader reader, IPlatformClosureReader closures, CancellationToken cancellationToken)
    {
        var window = new DateRange(from, to);
        if (window.Nights > MaxWindowDays)
        {
            throw new DomainException("Aralıq çox uzundur.");
        }

        var blocks = await reader.GetBlocksAsync(UnitHierarchy.All, window, cancellationToken).ConfigureAwait(false);

        var closed = await closures.GetAsync(window, cancellationToken).ConfigureAwait(false);

        return Results.Ok(UnitHierarchy.All.Select(unit => new
        {
            Unit = unit,
            Blocks = OccupancyCalculator.OccupyingBlocks(unit, blocks).Select(block => new
            {
                block.Range.Start,
                block.Range.End,
                Manual = block.Source == BlockSource.Manual,
                Channel = block.SourceChannel,
                From = block.Unit,
                block.Note,
            }),
            // Yalnız yuxarıdakı bloklarla izah olunmayan günlər.
            Closures = Closures.Closing(unit, closed).SelectMany(closure => DateRanges
                .Subtract(closure.Range, OccupancyCalculator.EffectiveOccupancy(unit, blocks))
                .Select(range => new { range.Start, range.End, closure.Channel, From = closure.Unit })),
        }));
    }

    private static async Task<IResult> PreviewAsync(
        DatesRequest request, PreviewBlockImpact preview, CancellationToken cancellationToken)
    {
        var impact = await preview.ExecuteAsync(request.Unit, new DateRange(request.Start, request.End), cancellationToken)
            .ConfigureAwait(false);

        return Results.Ok(new
        {
            impact.Nights,
            impact.ClosedUnits,
            impact.AlreadyOccupied,
            impact.NeedsExplicitApproval,
            ClosedListings = impact.ClosedListings.Select(listing => new { listing.Channel, listing.Unit }),
        });
    }

    private static async Task<IResult> CloseAsync(
        DatesRequest request, ManualBlocks blocks, PendingOpenings openings, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var range = new DateRange(request.Start, request.End);

        // Gözləyən açılma yeni bağlanmanı sonradan silməməlidir.
        var openingCancelled = openings.Cancel(request.Unit, range);
        var closed = await blocks
            .CloseAsync(request.Unit, range, request.Note, request.Confirmed, user.Identity!.Name!, cancellationToken)
            .ConfigureAwait(false);

        return closed || openingCancelled
            ? Results.NoContent()
            : Results.Problem("Bu günlər artıq əl ilə bağlanıb.", statusCode: StatusCodes.Status409Conflict);
    }

    /// <summary>202 — açılma gözləmədədir; 204 — dərhal açıldı, çünki bağlanma hələ heç yerə çıxmamışdı.</summary>
    private static async Task<IResult> OpenAsync(
        DatesRequest request, ManualBlocks blocks, PendingOpenings openings, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var range = new DateRange(request.Start, request.End);
        var actor = user.Identity!.Name!;

        switch (await blocks.NeedsHoldAsync(request.Unit, range, request.Confirmed, cancellationToken).ConfigureAwait(false))
        {
            case null:
                return Results.Problem(
                    "Bu günlərdə sizin bağladığınız gün yoxdur. Platformadan gələn rezervasiya paneldən açılmır.",
                    statusCode: StatusCodes.Status409Conflict);
            case false:
                await blocks.OpenAsync(request.Unit, range, request.Confirmed, actor, cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            default:
                openings.Cancel(request.Unit, range);
                openings.Schedule(request.Unit, range, request.Confirmed, actor);
                return Results.Accepted(value: new { Waiting = true });
        }
    }

    /// <summary>Gözləmədə olan bağlanmanı və ya açılmanı geri alır.</summary>
    private static async Task<IResult> UndoAsync(
        DatesRequest request, ManualBlocks blocks, PendingOpenings openings, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var range = new DateRange(request.Start, request.End);

        return openings.Cancel(request.Unit, range)
            || await blocks.UndoCloseAsync(request.Unit, range, user.Identity!.Name!, cancellationToken).ConfigureAwait(false)
                ? Results.NoContent()
                : Results.Problem("Gec oldu: dəyişiklik artıq tətbiq olunub.", statusCode: StatusCodes.Status409Conflict);
    }

    private sealed class DatesValidator : AbstractValidator<DatesRequest>
    {
        public DatesValidator()
        {
            RuleFor(r => r.Unit).IsInEnum().WithMessage("Bölməni seçin.");
            RuleFor(r => r.End).GreaterThan(r => r.Start).WithMessage("Tarixləri düzgün seçin.");
            RuleFor(r => r.Note).MaximumLength(500).WithMessage("Qeyd çox uzundur.");
        }
    }
}
