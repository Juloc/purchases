using Purchases.Logic;

namespace Purchases.Tests;

/// <summary>Money as people type it, to whole cents.</summary>
public class MoneyTests
{
    [Theory]
    [InlineData("1.290,50", 129_050)]
    [InlineData("1290.50", 129_050)]
    [InlineData("1290,50", 129_050)]
    [InlineData("1,290.50", 129_050)]
    [InlineData("1290", 129_000)]
    [InlineData("1.290", 129_000)]
    [InlineData("1.290.000", 129_000_000)]
    [InlineData("12,5", 1_250)]
    [InlineData("12.5", 1_250)]
    [InlineData("0,99", 99)]
    [InlineData("0.5", 50)]
    [InlineData("  849 € ", 84_900)]
    [InlineData("€ 1.290,00", 129_000)]
    [InlineData("0", 0)]
    [InlineData(",5", 50)]
    public void Reads_what_people_type(string text, long cents)
    {
        Assert.True(Money.TryParse(text, out var got));
        Assert.Equal(cents, got);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("12,345,6")]
    [InlineData("1,2,3,4,5,6,7,8,9,0,1,2,3,4,5,6,7,8")]
    [InlineData("12,505")]
    [InlineData("1.2,3.4")]
    [InlineData(".")]
    [InlineData("99999999999999999999")]
    public void Refuses_what_is_no_amount(string text) => Assert.False(Money.TryParse(text, out _));

    [Fact]
    public void A_null_is_no_amount() => Assert.False(Money.TryParse(null, out _));

    [Theory]
    [InlineData(129_050, "1290,50")]
    [InlineData(129_000, "1290")]
    [InlineData(5, "0,05")]
    public void The_field_text_reads_back_the_same(long cents, string text)
    {
        Assert.Equal(text, Money.ForField(cents));
        Assert.True(Money.TryParse(Money.ForField(cents), out var back));
        Assert.Equal(cents, back);
    }
}
