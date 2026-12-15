namespace MemeApi.library.Repositories;

/// <summary>
/// The reasons drawing a lottery ticket can fail
/// </summary>
public enum DrawTicketError
{
    /// <summary>
    /// Nothing went wrong, a ticket was drawn
    /// </summary>
    None,

    NotEnoughDubloons,

    /// <summary>
    /// Every item is either sold out or donated by the user drawing the ticket
    /// </summary>
    NoWinnableItems
}
