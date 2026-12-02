namespace MemeApi.Models.DTO.Lotteries;

/// <summary>
/// A DTO for Lottery Item Brackets, without the items in the bracket
/// </summary>
public record LotteryBracketSummaryDTO
{
    /// <summary>
    /// Id of the Lottery Bracket
    /// </summary>
    public string BracketId { get; init; }

    /// <summary>
    /// Name of the Lottery Bracket
    /// </summary>
    public string BracketName { get; init; }

    /// <summary>
    /// The weight of the probability for the Bracket
    /// </summary>
    public int BracketProbabilityWeight { get; init; }

    /// <summary>
    /// The Color of the Bracket in HEX
    /// </summary>
    public string Color { get; init; }

    /// <summary>
    /// Whether this is an easter egg bracket, whose items can never be won.
    /// For these brackets, <see cref="BracketProbabilityWeight"/> is the percent chance that one of its items is shown in a draw.
    /// </summary>
    public bool IsEasterEgg { get; init; }
}
