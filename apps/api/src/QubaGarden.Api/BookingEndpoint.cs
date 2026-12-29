using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using QubaGarden.Application.Bookings;
using QubaGarden.Domain.Bookings;
using QubaGarden.Domain.Units;

namespace QubaGarden.Api;

/// <param name="Conversation">Qubi ilə söhbətin nömrəsi: qəbul edilmiş endirim ona bağlıdır.</param>
internal sealed record BookingRequest(
    Guid? Conversation, DateOnly CheckIn, DateOnly CheckOut, string? Unit, int Guests, string? Name, string? Phone, int Total);

/// <summary>Açıq API-nin <c>Booking</c> bölməsi.</summary>
internal sealed class BookingOptions
{
    public const string Section = "Booking";

    /// <summary>Behin göndəriləcəyi hesab, qonaq görür. Yazılmayıbsa, Qubi qiymət demir və rezervasiya almır.</summary>
    public string Account { get; init; } = string.Empty;

    public DateOnly[] Holidays { get; init; } = [];
}

/// <summary>
/// <c>POST /v1/bookings</c> — istək, <c>GET /v1/bookings/{id}</c> — vəziyyəti, <c>POST /v1/bookings/{id}/paid</c> — "Göndərdim".
/// </summary>
/// <remarks>Açıqdır: hədlər <see cref="BookingLimits"/>-dədir. Ad və telefon log-a yazılmır.</remarks>
internal static class BookingEndpoint
{
    private const string Path = "/v1/bookings";

    private const int MaxBodyBytes = 2048;

    public static IServiceCollection AddBookings(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(BookingOptions.Section).Get<BookingOptions>() ?? new BookingOptions();
        var chat = configuration.GetSection(Infrastructure.Chat.ChatOptions.Section).Get<Infrastructure.Chat.ChatOptions>();
        services.AddScoped<ForgetBookings>();

        if (options.Account.Length > 0 && chat?.IsEnabled == true)
        {
            services.AddSingleton(new BookingSettings(options.Account, options.Holidays.ToHashSet()));
            services.AddSingleton<BookingLimits>();
            services.AddScoped<PriceStay>();
            services.AddScoped<AskDiscount>();
            services.AddScoped<ChatBooking>();
            services.AddScoped<MakeBooking>();
        }

        return services;
    }

    public static void MapBookings(this WebApplication app)
    {
        if (app.Services.GetService<BookingSettings>() is null)
        {
            return;
        }

        app.MapPost(Path, MakeAsync).WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes));
        app.MapGet($"{Path}/{{id:guid}}", async (
            Guid id, Application.Abstractions.IBookingStore store, BookingSettings settings, TimeProvider timeProvider,
            HttpResponse response, CancellationToken cancellationToken) =>
        {
            response.Headers.CacheControl = "no-store";
            return Describe(await store.FindAsync(id, cancellationToken).ConfigureAwait(false), settings, timeProvider);
        });
        app.MapPost($"{Path}/{{id:guid}}/paid", async (
            Guid id, MakeBooking makeBooking, BookingSettings settings, TimeProvider timeProvider, CancellationToken cancellationToken) =>
            Describe(await makeBooking.SayPaidAsync(id, cancellationToken).ConfigureAwait(false), settings, timeProvider));
    }

    private static async Task<IResult> MakeAsync(
        BookingRequest request, MakeBooking makeBooking, BookingSettings settings, TimeProvider timeProvider, HttpRequest http,
        CancellationToken cancellationToken)
    {
        UnitId? unit = request.Unit switch
        {
            "floor1" => UnitId.Floor1,
            "floor2" => UnitId.Floor2,
            "wholeHouse" => UnitId.WholeHouse,
            _ => null,
        };

        if (unit is not { } part)
        {
            return Results.BadRequest();
        }

        var (outcome, booking) = await makeBooking
            .ExecuteAsync(
                new BookingWish(
                    request.Conversation, request.CheckIn, request.CheckOut, part, request.Guests, request.Name, request.Phone, request.Total),
                VisitorAddress.Of(http.Headers), cancellationToken)
            .ConfigureAwait(false);

        return outcome switch
        {
            BookingOutcome.Made => Describe(booking, settings, timeProvider),
            BookingOutcome.Taken or BookingOutcome.PriceChanged => Results.Conflict(),
            BookingOutcome.LimitReached => Results.StatusCode(StatusCodes.Status429TooManyRequests),
            _ => Results.BadRequest(),
        };
    }

    /// <summary>Qalan vaxt saniyə ilə verilir: qonağın saatı səhv ola bilər.</summary>
    private static IResult Describe(Booking? booking, BookingSettings settings, TimeProvider timeProvider)
    {
        if (booking is null)
        {
            return Results.NotFound();
        }

        var now = timeProvider.GetUtcNow();
        var status = booking.StatusAt(now);
        return Results.Ok(new BookingAnswer(
            booking.Id, booking.Number, status, booking.Total, Booking.Deposit,
            // Vaxtı bitən istəyə pul göndərilməsin.
            status == BookingStatus.Waiting ? settings.Account : null,
            Math.Max(0, (int)(booking.ExpiresAt - now).TotalSeconds),
            booking.SaidPaidAt is not null));
    }

    private sealed record BookingAnswer(
        Guid Id, int Number, [property: JsonConverter(typeof(StatusConverter))] BookingStatus Status,
        int Total, int Deposit, string? Account, int SecondsLeft, bool SaidPaid);

    private sealed class StatusConverter() : JsonStringEnumConverter<BookingStatus>(System.Text.Json.JsonNamingPolicy.CamelCase);
}
