using Mahjong.Core.Domain;

namespace Mahjong.Tests.Domain;

public class WallTests
{
	/// <summary>パス条件: CreateStandardTileSet が生成する牌の合計枚数が136枚であること。</summary>
	[Fact]
	public void CreateStandardTileSet_TotalTileCount_Is136()
	{
		var tiles = Wall.CreateStandardTileSet();

		Assert.Equal(136, tiles.Count);
	}

	/// <summary>パス条件: (Suit,Rank)の組み合わせ34種それぞれが、ちょうど4枚ずつ存在すること。</summary>
	[Fact]
	public void CreateStandardTileSet_EachKindHasFourCopies()
	{
		var tiles = Wall.CreateStandardTileSet();

		var groups = tiles.GroupBy(t => (t.Suit, t.Rank)).ToList();

		Assert.Equal(34, groups.Count);
		Assert.All(groups, g => Assert.Equal(4, g.Count()));
	}

	/// <summary>パス条件: 数牌各スートのRank=5が、赤ドラ1枚・通常3枚の内訳になっていること。</summary>
	[Theory]
	[InlineData(TileSuit.Man)]
	[InlineData(TileSuit.Pin)]
	[InlineData(TileSuit.Sou)]
	public void CreateStandardTileSet_RankFive_HasOneRedAndThreeNormal(TileSuit suit)
	{
		var tiles = Wall.CreateStandardTileSet();

		var fives = tiles.Where(t => t.Suit == suit && t.Rank == 5).ToList();

		Assert.Equal(1, fives.Count(t => t.IsRedFive));
		Assert.Equal(3, fives.Count(t => !t.IsRedFive));
	}

	/// <summary>パス条件: CreateShuffled 直後の LiveWallCount が122(136-14)であること。</summary>
	[Fact]
	public void CreateShuffled_InitialLiveWallCount_Is122()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		Assert.Equal(122, wall.LiveWallCount);
	}

	/// <summary>パス条件: DoraIndicator を複数回参照しても同じ牌を返すこと。</summary>
	[Fact]
	public void DoraIndicator_ReturnsSameTileOnEachAccess()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		Assert.Equal(wall.DoraIndicator, wall.DoraIndicator);
	}

	/// <summary>パス条件: Draw() を呼ぶたびに LiveWallCount が1ずつ減ること。</summary>
	[Fact]
	public void Draw_DecrementsLiveWallCountByOne()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		wall.Draw();

		Assert.Equal(121, wall.LiveWallCount);
	}

	/// <summary>パス条件: 生牌山122枚を引き切った後、123回目の Draw() が InvalidOperationException になること。</summary>
	[Fact]
	public void Draw_WhenLiveWallExhausted_Throws()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		for (var i = 0; i < 122; i++)
		{
			wall.Draw();
		}

		Assert.Throws<InvalidOperationException>(() => wall.Draw());
	}

	/// <summary>パス条件: 同じseedのRandomから生成した2つのWallは、同じ順序で牌を引けること。</summary>
	[Fact]
	public void CreateShuffled_SameSeed_ProducesSameDrawOrder()
	{
		var wallA = Wall.CreateShuffled(new Random(42));
		var wallB = Wall.CreateShuffled(new Random(42));

		for (var i = 0; i < 122; i++)
		{
			Assert.Equal(wallA.Draw(), wallB.Draw());
		}
	}

	/// <summary>パス条件: DealInitialHands() が4座席それぞれに13枚ずつ配ること。</summary>
	[Fact]
	public void DealInitialHands_DealsThirteenTilesToEachSeat()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		var hands = wall.DealInitialHands();

		Assert.Equal(4, hands.Count);
		foreach (var seat in new[] { Seat.East, Seat.South, Seat.West, Seat.North })
		{
			Assert.Equal(13, hands[seat].Count);
		}
	}

	/// <summary>パス条件: DealInitialHands() 実行後、LiveWallCount が 122-52=70 になっていること。</summary>
	[Fact]
	public void DealInitialHands_ReducesLiveWallCountBySeatCountTimesThirteen()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		wall.DealInitialHands();

		Assert.Equal(70, wall.LiveWallCount);
	}

	/// <summary>パス条件: Clone() で複製した Wall の LiveWallCount/DoraIndicator が元と同じであること。</summary>
	[Fact]
	public void Clone_CopiesLiveWallCountAndDoraIndicator()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		var clone = wall.Clone();

		Assert.Equal(wall.LiveWallCount, clone.LiveWallCount);
		Assert.Equal(wall.DoraIndicator, clone.DoraIndicator);
	}

	/// <summary>パス条件: Clone() 後、元の Wall に対する Draw() が複製の LiveWallCount に影響しないこと。</summary>
	[Fact]
	public void Clone_IsIndependentFromOriginal()
	{
		var wall = Wall.CreateShuffled(new Random(1));
		var clone = wall.Clone();

		wall.Draw();

		Assert.Equal(121, wall.LiveWallCount);
		Assert.Equal(122, clone.LiveWallCount);
	}

	/// <summary>パス条件: DrawReplacement() 呼び出し後、LiveWallCount が1減ること。</summary>
	[Fact]
	public void DrawReplacement_ReducesLiveWallCountByOne()
	{
		var wall = Wall.CreateShuffled(new Random(1));
		var liveWallCountBefore = wall.LiveWallCount;

		wall.DrawReplacement();

		Assert.Equal(liveWallCountBefore - 1, wall.LiveWallCount);
	}

	/// <summary>パス条件: DrawReplacement() 呼び出し後も DoraIndicator が変化しないこと。</summary>
	[Fact]
	public void DrawReplacement_DoesNotChangeDoraIndicator()
	{
		var wall = Wall.CreateShuffled(new Random(1));
		var doraIndicatorBefore = wall.DoraIndicator;

		wall.DrawReplacement();

		Assert.Equal(doraIndicatorBefore, wall.DoraIndicator);
	}

	/// <summary>パス条件: DrawReplacement() 呼び出し後も UraDoraIndicator が変化しないこと。</summary>
	[Fact]
	public void DrawReplacement_DoesNotChangeUraDoraIndicator()
	{
		var wall = Wall.CreateShuffled(new Random(1));
		var uraDoraIndicatorBefore = wall.UraDoraIndicator;

		wall.DrawReplacement();

		Assert.Equal(uraDoraIndicatorBefore, wall.UraDoraIndicator);
	}

	/// <summary>パス条件: 生牌山が0枚のときに DrawReplacement() を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void DrawReplacement_WhenLiveWallIsEmpty_Throws()
	{
		var wall = new Wall([], Wall.CreateStandardTileSet().Take(14).ToList());

		Assert.Throws<InvalidOperationException>(() => wall.DrawReplacement());
	}

	/// <summary>
	/// パス条件: Clone() 後、元の Wall に対する DrawReplacement() が複製の DoraIndicator/LiveWallCount に
	/// 影響しないこと（王牌が深いコピーになっていることの確認）。
	/// </summary>
	[Fact]
	public void Clone_DrawReplacementOnOriginal_DoesNotAffectClone()
	{
		var wall = Wall.CreateShuffled(new Random(1));
		var clone = wall.Clone();
		var doraIndicatorBefore = clone.DoraIndicator;
		var liveWallCountBefore = clone.LiveWallCount;

		wall.DrawReplacement();

		Assert.Equal(doraIndicatorBefore, clone.DoraIndicator);
		Assert.Equal(liveWallCountBefore, clone.LiveWallCount);
	}

	/// <summary>パス条件: カン未成立の場合、DoraIndicators が基本ドラ1枚のみを含むこと。</summary>
	[Fact]
	public void DoraIndicators_NoKanCalled_ContainsOnlyBaseDoraIndicator()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		Assert.Equal([wall.DoraIndicator], wall.DoraIndicators);
	}

	/// <summary>パス条件: DrawReplacement() を1回呼ぶと、DoraIndicators が2枚（基本+カンドラ1）になること。</summary>
	[Fact]
	public void DoraIndicators_OneDrawReplacement_ContainsTwoIndicators()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		wall.DrawReplacement();

		Assert.Equal(2, wall.DoraIndicators.Count);
	}

	/// <summary>パス条件: DrawReplacement() を4回呼ぶと、DoraIndicators が5枚（基本+カンドラ4、上限）になること。</summary>
	[Fact]
	public void DoraIndicators_FourDrawReplacements_ContainsFiveIndicators()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		for (var i = 0; i < 4; i++)
		{
			wall.DrawReplacement();
		}

		Assert.Equal(5, wall.DoraIndicators.Count);
	}

	/// <summary>パス条件: DrawReplacement() を5回呼んでも、DoraIndicators は5枚のまま増えないこと（上限4）。</summary>
	[Fact]
	public void DoraIndicators_FiveDrawReplacements_StaysAtFiveIndicators()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		for (var i = 0; i < 5; i++)
		{
			wall.DrawReplacement();
		}

		Assert.Equal(5, wall.DoraIndicators.Count);
	}

	/// <summary>パス条件: DrawReplacement() を2回呼ぶと、UraDoraIndicators が3枚（基本+カン裏ドラ2）になること。</summary>
	[Fact]
	public void UraDoraIndicators_TwoDrawReplacements_ContainsThreeIndicators()
	{
		var wall = Wall.CreateShuffled(new Random(1));

		wall.DrawReplacement();
		wall.DrawReplacement();

		Assert.Equal(3, wall.UraDoraIndicators.Count);
	}

	/// <summary>パス条件: Clone() 後も、公開済みカンドラ数（DoraIndicators の枚数）が複製先に引き継がれること。</summary>
	[Fact]
	public void Clone_PreservesRevealedKanDoraCount()
	{
		var wall = Wall.CreateShuffled(new Random(1));
		wall.DrawReplacement();
		wall.DrawReplacement();

		var clone = wall.Clone();

		Assert.Equal(3, clone.DoraIndicators.Count);
	}
}
