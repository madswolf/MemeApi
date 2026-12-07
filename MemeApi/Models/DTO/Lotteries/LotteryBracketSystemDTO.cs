namespace MemeApi.Models.DTO.Lotteries;

/// <summary>
/// A DTO for Lottery Item Brackets, for system-only endpoints.
/// Unlike <see cref="LotteryBracketSummaryDTO"/> it reveals easter egg brackets, which must not be public.
/// </summary>
public record LotteryBracketSystemDTO : LotteryBracketSummaryDTO
{
    /// <summary>
    /// Whether this is an easter egg bracket, whose items can never be won.
    /// For these brackets, <see cref="LotteryBracketSummaryDTO.BracketProbabilityWeight"/> is the percent chance that one of its items is shown in a draw.
    /// </summary>
    public bool IsEasterEgg { get; init; }
}
