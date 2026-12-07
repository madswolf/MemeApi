using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using FluentAssertions;
using MemeApi.Controllers;
using MemeApi.library.Repositories;
using MemeApi.Models.DTO.Lotteries;
using MemeApi.Models.Entity;
using MemeApi.Models.Entity.Dubloons;
using MemeApi.Models.Entity.Lottery;
using MemeApi.Test.library;
using MemeApi.Test.utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MemeApi.Test.Controllers;

public class LotteriesControllerTest : MemeTestBase
{
    private const string ItemThumbnailPath = "test" + LotteryRepository.LotteryitemsPath;

    private readonly LotteryRepository _lotteryRepository;
    private readonly LotteriesController _controller;

    public LotteriesControllerTest(IntegrationTestFactory databaseFixture) : base(databaseFixture)
    {
        _lotteryRepository = new LotteryRepository(_context, new FileSaverStub(), _settings);
        _controller = new LotteriesController(_lotteryRepository, _settings, _userRepository);
    }

    [Fact]
    public async Task GIVEN_EggBracketWithFullWeight_WHEN_DrawingTickets_THEN_EggIsAlwaysShownButNeverWon()
    {
        // given
        var lottery = await CreateLottery(LotteryStatus.Open, NormalBracket(), EggBracket(weight: 100));
        await AddItem(lottery, "Pebble", "pebble.png", isEasterEgg: false);
        await AddItem(lottery, "Golden egg", "egg.png", isEasterEgg: true);
        await CreateFundedUser();

        // when
        var draws = await DrawTickets(lottery, 20);

        // then
        draws.Should().OnlyContain(d => d.DrawnItemWin.ItemName == "Pebble");
        draws.Should().OnlyContain(d => d.Items.Count == 9);
        draws.Should().OnlyContain(d => d.Items.Count(i => i.ItemThumbnailURL == ItemThumbnailPath + "egg.png") == 1);
    }

    [Fact]
    public async Task GIVEN_EggBracketWithZeroWeight_WHEN_DrawingTickets_THEN_EggIsNeverShown()
    {
        var lottery = await CreateLottery(LotteryStatus.Open, NormalBracket(), EggBracket(weight: 0));
        await AddItem(lottery, "Pebble", "pebble.png", isEasterEgg: false);
        await AddItem(lottery, "Golden egg", "egg.png", isEasterEgg: true);
        await CreateFundedUser();

        var draws = await DrawTickets(lottery, 20);

        draws.Should().OnlyContain(d => d.Items.All(i => i.ItemThumbnailURL != ItemThumbnailPath + "egg.png"));
    }

    [Fact]
    public async Task GIVEN_LotteryWithoutEggs_WHEN_DrawingTickets_THEN_AllDrawsSucceed()
    {
        // Regression: drawing used to pick a random egg from the config, which failed for lotteries without eggs.
        var lottery = await CreateLottery(LotteryStatus.Open, NormalBracket());
        await AddItem(lottery, "Pebble", "pebble.png", isEasterEgg: false);
        await CreateFundedUser();

        var draws = await DrawTickets(lottery, 20);

        draws.Should().OnlyContain(d => d.Items.Count == 9);
    }

    [Fact]
    public async Task GIVEN_OpenLottery_WHEN_AddingItems_THEN_OnlyEggBracketsAcceptThem()
    {
        var lottery = await CreateLottery(LotteryStatus.Open, NormalBracket(), EggBracket(weight: 50));

        var eggResult = await _controller.AddLotteryItem(ItemCreation("Golden egg", "egg.png"), Bracket(lottery, isEasterEgg: true).Id);
        var normalResult = await _controller.AddLotteryItem(ItemCreation("Pebble", "pebble.png"), Bracket(lottery, isEasterEgg: false).Id);

        eggResult.Should().BeOfType<OkObjectResult>();
        normalResult.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task GIVEN_OpenLottery_WHEN_AddingBrackets_THEN_OnlyEggBracketsAreAccepted()
    {
        var lottery = await CreateLottery(LotteryStatus.Open, NormalBracket());

        var eggResult = await _controller.AddLotteryBracket(EggBracket(weight: 50), lottery.Id);
        var normalResult = await _controller.AddLotteryBracket(NormalBracket(), lottery.Id);

        var egg = ActionResultUtils.ActionResultToValueAndAssertOk(eggResult)!;
        egg.IsEasterEgg.Should().BeTrue();
        normalResult.Result.Should().BeOfType<ConflictObjectResult>();
        (await _lotteryRepository.GetLottery(lottery.Id))!.Brackets.Should().HaveCount(2);
    }

    [Fact]
    public async Task GIVEN_LotteryWithEgg_WHEN_GettingLotteries_THEN_EggItemIsListedButEggBracketIsHidden()
    {
        // given
        var lottery = await CreateLottery(LotteryStatus.Initialized, NormalBracket(), EggBracket(weight: 50));
        await AddItem(lottery, "Golden egg", "egg.png", isEasterEgg: true);

        // when
        var result = await _controller.GetLotteries();

        // then
        var dto = ((OkObjectResult)result.Result!).Value.As<IEnumerable<LotteryDTO>>().Single();
        dto.Items.Should().ContainSingle(i => i.ItemName == "Golden egg" && !i.OutOfStock);
        // The public listing must not reveal which brackets are easter eggs
        dto.Brackets.Should().ContainSingle(b => b.BracketName == "Common");
        dto.Brackets.Should().NotContain(b => b.BracketName == "Eggs");
        System.Text.Json.JsonSerializer.Serialize(dto).Should().NotContain("IsEasterEgg");
    }

    [Fact]
    public async Task GIVEN_LotteryWithEggBracket_WHEN_GettingBracketsAsSystem_THEN_AllBracketsAreListedWithEggFlag()
    {
        var lottery = await CreateLottery(LotteryStatus.Open, NormalBracket(), EggBracket(weight: 50));

        var result = await _controller.GetLotteryBrackets(lottery.Id);

        var brackets = ActionResultUtils.ActionResultToValueAndAssertOk(result)!;
        brackets.Should().ContainSingle(b => b.BracketName == "Eggs" && b.IsEasterEgg);
        brackets.Should().ContainSingle(b => b.BracketName == "Common" && !b.IsEasterEgg);
    }

    [Fact]
    public async Task GIVEN_UnknownLottery_WHEN_GettingBracketsAsSystem_THEN_NotFound()
    {
        var result = await _controller.GetLotteryBrackets("does-not-exist");

        result.Result.Should().BeOfType<NotFoundObjectResult>();
    }

    private async Task<Lottery> CreateLottery(LotteryStatus status, params BracketCreationDTO[] brackets)
    {
        var lottery = await _lotteryRepository.CreateLottery(new LotteryCreationDTO
        {
            LotteryName = "Test lottery",
            TicketCost = 10,
            Brackets = brackets.ToList()
        });
        lottery.Status = status;
        await _context.SaveChangesAsync();
        return lottery;
    }

    private static BracketCreationDTO NormalBracket() =>
        new() { BracketName = "Common", ProbabilityWeight = 100, RarityColor = "#aaaaaa" };

    private static BracketCreationDTO EggBracket(int weight) =>
        new() { BracketName = "Eggs", ProbabilityWeight = weight, RarityColor = "#ffd700", IsEasterEgg = true };

    private static LotteryBracket Bracket(Lottery lottery, bool isEasterEgg) =>
        lottery.Brackets.Single(b => b.IsEasterEgg == isEasterEgg);

    private Task<LotteryItem> AddItem(Lottery lottery, string name, string fileName, bool isEasterEgg) =>
        _lotteryRepository.AddLotteryItem(ItemCreation(name, fileName), Bracket(lottery, isEasterEgg));

    private static LotteryItemCreationDTO ItemCreation(string name, string fileName) => new()
    {
        ItemName = name,
        ItemCount = -1,
        ItemThumbnail = CreateFormFile(10, fileName)
    };

    private async Task<List<LotteryTicketDrawDTO>> DrawTickets(Lottery lottery, int count)
    {
        var draws = new List<LotteryTicketDrawDTO>();
        for (var i = 0; i < count; i++)
            draws.Add(ActionResultUtils.ActionResultToValueAndAssertOk(await _controller.DrawLotteryTicket(lottery.Id))!);
        return draws;
    }

    /// <summary>
    /// Creates a user with enough dubloons for many draws and makes it the controller's current user.
    /// </summary>
    private async Task CreateFundedUser()
    {
        var user = new User { Id = Guid.NewGuid().ToString(), UserName = "Gambler" };
        _context.Users.Add(user);
        _context.DubloonEvents.Add(new Transaction
        {
            Id = Guid.NewGuid().ToString(),
            Owner = user,
            Other = user,
            Dubloons = 10_000
        });
        await _context.SaveChangesAsync();

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id)], "Test");
        _controller.ControllerContext.HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
    }
}
