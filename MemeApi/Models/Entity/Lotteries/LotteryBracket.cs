using System.Collections.Generic;

namespace MemeApi.Models.Entity.Lottery;

public class LotteryBracket
{
    public string Id { get; set; }
    
    public string LotteryId { get; set; }
    
    public Lottery Lottery { get; set; }

    public string Name { get; set; }
    
    public int ProbabilityWeight { get; set; }

    public string RarityColor { get; set; }

    /// <summary>
    /// Items in an easter egg bracket can never be won; they only show up among the non-winning items of a draw.
    /// For these brackets, <see cref="ProbabilityWeight"/> is the percent chance that one of its items is shown.
    /// </summary>
    public bool IsEasterEgg { get; set; }

    public List<LotteryItem> Items { get; set; }
}