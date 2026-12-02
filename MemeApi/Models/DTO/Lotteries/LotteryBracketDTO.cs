using System.Collections.Generic;

namespace MemeApi.Models.DTO.Lotteries;

/// <summary>
/// A DTO for Lottery Item Brackets, including the items in the bracket
/// </summary>
public record LotteryBracketDTO : LotteryBracketSummaryDTO
{
    /// <summary>
    /// List of Lottery Items in the Bracket
    /// </summary>
    public List<LotteryItemDTO> Items { get; init; }
}
