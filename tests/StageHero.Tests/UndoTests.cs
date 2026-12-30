using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

public class UndoTests
{
    [Fact]
    public void One_step_that_fails_does_not_stop_the_others()
    {
        var (done, errors) = (new List<string>(), new List<string>());
        Undo.All(new Action[] { () => done.Add("light"), () => throw new InvalidOperationException("the boss's lane"), () => done.Add("player's lane") }, error => errors.Add(error.Message));
        Assert.Equal(new[] { "light", "player's lane" }, done);
        Assert.Equal(new[] { "the boss's lane" }, errors);
    }
}
