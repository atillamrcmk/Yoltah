using Yoltah.Domain;

namespace Yoltah.UnitTests;

public class MoneyTests
{
    [Fact]
    public void Uc_bir_bolu_uc_tam_gundelik_eder()
    {
        var daily = 850_00L;
        var part = new Ratio(1, 3);
        var sum = part.Multiply(Ratio.One);
        var total = MoneyPolicy.MulDivRound(daily, 1, 3) + MoneyPolicy.MulDivRound(daily, 1, 3) + MoneyPolicy.MulDivRound(daily, 1, 3);
        var once = MoneyPolicy.MulDivRound(daily, sum.Numerator * 3, sum.Denominator);
        Assert.Equal(850_00, once);
        Assert.Equal(283_33, MoneyPolicy.MulDivRound(daily, 1, 3));
        Assert.NotEqual(once, total);
    }
}
