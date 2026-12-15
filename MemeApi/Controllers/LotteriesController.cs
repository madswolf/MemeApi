using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using MemeApi.library;
using MemeApi.library.Authorization;
using MemeApi.library.Extensions;
using MemeApi.library.repositories;
using MemeApi.library.Repositories;
using MemeApi.Models.DTO.Lotteries;
using MemeApi.Models.Entity;
using MemeApi.Models.Entity.Lottery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MemeApi.Controllers;

/// <summary>
/// A controller for Lotteries.
/// </summary>
[Route("[controller]")]
[ApiController]
public class LotteriesController : ControllerBase
{
    private readonly LotteryRepository _lotteryRepository;
    private readonly UserRepository _userRepository;
    private readonly MemeApiSettings _settings;

    public LotteriesController(LotteryRepository lotteryRepository, MemeApiSettings settings, UserRepository userRepository)
    {
        _lotteryRepository = lotteryRepository;
        _userRepository = userRepository;
        _settings = settings;
    }

    // create a lottery with a name and a list of items with probabilities, urls and such
    /// <summary>
    /// Create a Lottery
    /// </summary>
    [Authorize(Policy = Policies.SystemServiceOnly)]
    [HttpPost]
    public async Task<ActionResult> CreateLottery([FromBody]LotteryCreationDTO lotteryCreationDTO)
    {
        var lottery = await _lotteryRepository.CreateLottery(lotteryCreationDTO);
        return Ok(lottery);
    }
    
    /// <summary>
    /// Add a bracket to a lottery.
    /// Easter egg brackets can be added at any time, other brackets only before the lottery has been opened
    /// </summary>
    [Authorize(Policy = Policies.SystemServiceOnly)]
    [HttpPost("{lotteryId}/brackets")]
    public async Task<ActionResult<LotteryBracketSystemDTO>> AddLotteryBracket([FromBody] BracketCreationDTO bracketCreationDto, string lotteryId)
    {
        var lottery = await _lotteryRepository.GetLottery(lotteryId);
        if (lottery == null) return NotFound("A lottery with the given id does not exist.");
        if (!bracketCreationDto.IsEasterEgg && lottery.Status != LotteryStatus.Initialized)
            return Conflict("You cannot add brackets to a lottery after it has been opened");

        var bracket = await _lotteryRepository.AddLotteryBracket(bracketCreationDto, lottery);
        return Ok(bracket.ToLotteryBracketSystemDTO());
    }

    /// <summary>
    /// Get all brackets of a lottery, including easter egg brackets, which are not part of the public <see cref="GetLotteries"/>
    /// </summary>
    [Authorize(Policy = Policies.SystemServiceOnly)]
    [HttpGet("{lotteryId}/brackets")]
    public async Task<ActionResult<List<LotteryBracketSystemDTO>>> GetLotteryBrackets(string lotteryId)
    {
        var lottery = await _lotteryRepository.GetLottery(lotteryId);
        if (lottery == null) return NotFound("A lottery with the given id does not exist.");

        return Ok(lottery.Brackets.Select(bracket => bracket.ToLotteryBracketSystemDTO()).ToList());
    }

    /// <summary>
    /// Add an item to a lottery.
    /// Items can be added to easter egg brackets at any time, to other brackets only before the lottery has been opened
    /// </summary>
    [Authorize(Policy = Policies.SystemServiceOnly)]
    [HttpPost("{bracketId}/items")]
    public async Task<ActionResult> AddLotteryItem([FromForm]LotteryItemCreationDTO lotteryItemCreationDto, string bracketId)
    {
        var bracket = await _lotteryRepository.GetLotteryBracket(bracketId);
        if (bracket == null) return NotFound("A bracket with the given id does not exist.");
        if (!bracket.IsEasterEgg && bracket.Lottery.Status != LotteryStatus.Initialized) return Conflict("You cannot add items to a lottery after it has been opened");

        User? donor = null;
        if (lotteryItemCreationDto.DonorId != null)
        {
            donor = await _userRepository.GetUser(lotteryItemCreationDto.DonorId);
            if (donor == null) return NotFound("A donor with the given Id does not exist.");
        }

        var item = await _lotteryRepository.AddLotteryItem(lotteryItemCreationDto, bracket, donor);
        return Ok(item);
    }

    /// <summary>
    /// Set or remove the donor of a lottery item. A donor can never win their own item.
    /// Unlike adding items, this is allowed while the lottery is open
    /// </summary>
    [Authorize(Policy = Policies.SystemServiceOnly)]
    [HttpPut("items/{itemId}/donor")]
    public async Task<ActionResult> SetLotteryItemDonor([FromBody] LotteryItemDonorDTO lotteryItemDonorDto, string itemId)
    {
        var item = await _lotteryRepository.GetLotteryItem(itemId);
        if (item == null) return NotFound("An item with the given id does not exist.");

        User? donor = null;
        if (lotteryItemDonorDto.DonorId != null)
        {
            donor = await _userRepository.GetUser(lotteryItemDonorDto.DonorId);
            if (donor == null) return NotFound("A donor with the given Id does not exist.");
        }

        await _lotteryRepository.SetLotteryItemDonor(item, donor);
        return Ok();
    }
    
    /// <summary>
    /// Get a full definition of a lottery.
    /// It includes a list of all items/categories of items, their probability weight and the initial and current stock of each
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<LotteryDTO>> GetLotteries()
    {
        var lotteries = await _lotteryRepository.GetLotteries();
        var mediaHost = _settings.GetMediaHost();
        return Ok(lotteries.Select(lottery => lottery.ToLotteryDTO(mediaHost)));
    }
    
    /// <summary>
    /// Set status of a lottery
    /// </summary>
    [Authorize(Policy = Policies.SystemServiceOnly)]
    [HttpPost("{lotteryId}/SetStatus")]
    public async Task<ActionResult> SetLotteryStatus(string lotteryId, [FromBody]LotteryStatus status)
    {
        var lottery = await _lotteryRepository.SetLotteryStatus(lotteryId, status);
        if (lottery == null) return NotFound("A lottery with the given id does not exist.");

        return Ok();
    }
    
    /// <summary>
    /// Draw a ticket from the given Lottery
    /// </summary>
    [Authorize(Policy = Policies.SystemServiceOnly)]
    [HttpPost("{lotteryId}/DrawTicket")]
    public async Task<ActionResult<LotteryTicketDrawDTO>> DrawLotteryTicket(string lotteryId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _userRepository.GetUser(userId, true);
        
        if(user == null) return NotFound("A user with the given Id does not exist.");
        
        var lottery = await _lotteryRepository.GetLottery(lotteryId);
        if (lottery == null) return NotFound("A lottery with the given id does not exist.");
        if (lottery.Status != LotteryStatus.Open) return Conflict("You cannot currently buy tickets for the lottery with the given Id");

        var result = await _lotteryRepository.DrawTicket(lottery, user);

        return result.Error switch
        {
            DrawTicketError.NotEnoughDubloons => BadRequest("Not enough dubloons to draw a Lottery ticket. Dubloons needed: " + lottery.TicketCost),
            DrawTicketError.NoWinnableItems => Conflict("There are no items left in this lottery that you can win."),
            _ => Ok(result.Draw)
        };
    }
    
    /// <summary>
    /// Get a receipt of all items won on a lottery
    /// </summary>
    [HttpGet("{lotteryId}/receipt")]
    public async Task<ActionResult<LotteryTicketDrawDTO>> GetReceipt(string lotteryId, [FromQuery] bool verbose = false)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await _userRepository.GetUser(userId, true);
        
        if(user == null) return NotFound("A user with the given Id does not exist.");
        
        var lottery = await _lotteryRepository.GetLottery(lotteryId);
        if (lottery == null) return NotFound("A lottery with the given id does not exist.");

        var tickets = _lotteryRepository.GetLotteryTickets(user, lottery);
        var items = tickets
            .GroupBy(ticket => ticket.ItemId)
            .Select(g =>
            {
                var ticket = g.OrderByDescending(t => t.EventTimestamp).First();
                var key = verbose ? $"({ticket.ItemId},{ticket.EventTimestamp})" : ticket.Item.Name;
                return $"{key}:  {g.Count()}";
            })
            .ToList();
        
        return Ok(new LotteryReceiptDTO
        {
            LotteryId = lotteryId,
            LotteryTicketPrice = lottery.TicketCost,
            TotalTicketCount = tickets.Count,
            NetDubloonProfit = Convert.ToInt32(Math.Floor(tickets.CountDubloons())),
            Items = items
        });
    }
}