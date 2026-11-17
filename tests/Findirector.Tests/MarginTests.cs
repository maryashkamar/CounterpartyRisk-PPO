using Findirector.Domain;
namespace Findirector.Tests;
public class MarginTests {
 [Fact] public void MarginPositive()=>Assert.Equal(100000m,new MonthCalculator().Calculate(new(5,30000m,10000m,70000m,50),50000m,0m).ContributionMargin);
 [Fact] public void MarginNegative()=>Assert.Equal(-25000m,new MonthCalculator().Calculate(new(5,10000m,15000m,0m,50),50000m,0m).ContributionMargin);
}
