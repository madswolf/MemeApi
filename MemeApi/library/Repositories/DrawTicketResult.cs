using MemeApi.Models.DTO.Lotteries;

namespace MemeApi.library.Repositories;

/// <summary>
/// The outcome of drawing a lottery ticket: either the <see cref="Draw"/>, or the <see cref="Error"/> that stopped it.
/// </summary>
public sealed record DrawTicketResult
{
    /// <summary>
    /// The drawn ticket. Has a value when <see cref="Error"/> is <see cref="DrawTicketError.None"/>.
    /// </summary>
    public LotteryTicketDrawDTO? Draw { get; private init; }

    /// <summary>
    /// Why no ticket was drawn. <see cref="DrawTicketError.None"/> when a ticket was drawn.
    /// </summary>
    public DrawTicketError Error { get; private init; }

    public static DrawTicketResult Success(LotteryTicketDrawDTO draw) => new() { Draw = draw };

    public static DrawTicketResult Failure(DrawTicketError error) => new() { Error = error };
}
