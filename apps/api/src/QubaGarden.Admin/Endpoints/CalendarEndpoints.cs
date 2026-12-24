using System.Security.Claims;
using FluentValidation;
using QubaGarden.Admin.Security;
using QubaGarden.Application.Abstractions;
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
    }

    /// <summary>Hər bölmə üçün onu bağlayan bütün bloklar — digər bölmədən təsir edənlər də daxil.</summary>
    private static async Task<IResult> GetAsync(
        DateOnly from, DateOnly to, IBlockReader reader, CancellationToken cancellationToken)
    {
        var window = new DateRange(from, to);
        if (window.Nights > MaxWindowDays)
        {
            throw new DomainException("Aralıq çox uzundur.");
        }

        var blocks = await reader.GetBlocksAsync(UnitHierarchy.All, window, cancellationToken).ConfigureAwait(false);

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
        DatesRequest request, ManualBlocks blocks, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        await blocks
            .CloseAsync(
                request.Unit, new DateRange(request.Start, request.End), request.Note, request.Confirmed,
                user.Identity!.Name!, cancellationToken)
            .ConfigureAwait(false)
            ? Results.NoContent()
            : Results.Problem("Bu günlər artıq əl ilə bağlanıb.", statusCode: StatusCodes.Status409Conflict);

    private static async Task<IResult> OpenAsync(
        DatesRequest request, ManualBlocks blocks, ClaimsPrincipal user, CancellationToken cancellationToken) =>
        await blocks
            .OpenAsync(
                request.Unit, new DateRange(request.Start, request.End), request.Confirmed, user.Identity!.Name!, cancellationToken)
            .ConfigureAwait(false)
            ? Results.NoContent()
            : Results.Problem(
                "Bu günlərdə sizin bağladığınız gün yoxdur. Platformadan gələn rezervasiya paneldən açılmır.",
                statusCode: StatusCodes.Status409Conflict);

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
