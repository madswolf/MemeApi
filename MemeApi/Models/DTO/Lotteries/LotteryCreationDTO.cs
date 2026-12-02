using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MemeApi.Models.DTO.Lotteries;

/// <summary>
/// A DTO for creating Lotteries
/// </summary>
public record LotteryCreationDTO
{
    /// <summary>
    /// Name of the Lottery
    /// </summary>
    [Required]
    public string LotteryName { get; init; }
    
    /// <summary>
    /// Price of tickets for the lottery
    /// </summary>
    [Required]
    public int TicketCost { get; init; }
    
    /// <summary>
    /// List of Item Brackets for the lottery
    /// </summary>
    [Required]
    public List<BracketCreationDTO> Brackets { get; init; }
}

public class BracketCreationDTO
{
    public string BracketName { get; set; }
    public int ProbabilityWeight { get; set; }
    public string RarityColor { get; set; }

    /// <summary>
    /// Items in an easter egg bracket can never be won; they only show up among the non-winning items of a draw.
    /// For these brackets, ProbabilityWeight is the percent chance (0-100) that one of its items is shown in a draw.
    /// </summary>
    public bool IsEasterEgg { get; set; }
}