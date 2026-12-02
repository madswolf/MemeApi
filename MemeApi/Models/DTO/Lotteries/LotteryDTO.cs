using System.Collections.Generic;

namespace MemeApi.Models.DTO.Lotteries;

/// <summary>
/// A DTO for creating Lotteries
/// </summary>
public record LotteryDTO
{
    /// <summary>
    /// Id of the Lottery
    /// </summary>
    public string Id { get; init; }
    
    /// <summary>
    /// Name of the Lottery
    /// </summary>
    public string Name { get; init; }
    
    /// <summary>
    /// Price of tickets for the Lottery
    /// </summary>
    public int TicketCost { get; init; }
    
    /// <summary>
    /// List of Items in the Lottery
    /// </summary>
    public List<LotteryItemDTO> Items { get; init; }

    /// <summary>
    /// List of Brackets in the Lottery, including their ids.
    /// Items are not repeated here; they are listed in <see cref="Items"/>
    /// </summary>
    public List<LotteryBracketSummaryDTO> Brackets { get; init; }
}