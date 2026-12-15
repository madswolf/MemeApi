namespace MemeApi.Models.DTO.Lotteries;

/// <summary>
/// A DTO for setting the donor of a Lottery Item
/// </summary>
public record LotteryItemDonorDTO
{
    /// <summary>
    /// The user who donated the Item, given as either their user id or their external (Discord) user id.
    /// Set to null to remove the donor from the Item.
    /// </summary>
    public string? DonorId { get; init; }
}
