using MyVocaList.Contracts.Enums;
using MyVocaList.Domain.ReadModels;
using MyVocaList.Services;

namespace MyVocaList.Tests.Unit.Services;

public class QueueEstimateServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 20, 0, 0);
    private readonly QueueEstimateService _sut = new();

    private static IReadOnlyList<int> Done(int count, int seconds = 240) => Enumerable.Repeat(seconds, count).ToList();

    private static EstimateInput Input(int done = 5, int waiting = 2, bool singing = true, DateTime? start = null,
        int pausedSeconds = 0, EventStatus status = EventStatus.Started, DateTime? pausedAt = null, int avg = 240)
        => new(status, pausedAt, waiting, singing, singing ? start ?? Now.AddMinutes(-1) : null, pausedSeconds, Done(done, avg));

    [Fact]
    public void GetEstimate_FourDone_ReturnsNull()
    {
        // [AC] REQ-QUEUE-22a: fewer than 5 Done shows the placeholder
        Assert.Null(_sut.GetEstimate(Input(done: 4), Now));
    }

    [Fact]
    public void GetEstimate_FiveDone_AverageOverAllDone()
    {
        // [AC] REQ-QUEUE-22: average over all Done entries
        var input = new EstimateInput(EventStatus.Started, null, 1, false, null, 0, new[] { 60, 120, 180, 240, 300 });
        Assert.Equal(Now.AddSeconds(180), _sut.GetEstimate(input, Now));
    }

    [Fact]
    public void GetEstimate_2Waiting1Singing_Average4Min_Singing1MinElapsed_ReturnsNowPlus11Min()
    {
        // [AC] REQ-QUEUE-24: 2 Waiting + 1 Singing, avg 4 min, 1 min elapsed
        Assert.Equal(Now.AddMinutes(11), _sut.GetEstimate(Input(), Now));
    }

    [Fact]
    public void GetEstimate_NothingSingingNothingWaiting_ReturnsNull()
    {
        // [AC] REQ-QUEUE-22b: empty queue has no estimate
        Assert.Null(_sut.GetEstimate(Input(waiting: 0, singing: false), Now));
    }

    [Fact]
    public void GetEstimate_PausedUsesPausedAtInPlaceOfNow_ConstantAcrossTwoNows()
    {
        // [AC] REQ-QUEUE-23: frozen while Paused
        var pausedAt = Now.AddSeconds(-30);
        var input = Input(status: EventStatus.Paused, pausedAt: pausedAt);
        var a = _sut.GetEstimate(input, Now);
        var b = _sut.GetEstimate(input, Now.AddMinutes(5));
        Assert.NotNull(a);
        Assert.Equal(a, b);
    }

    [Fact]
    public void GetEstimate_ResumeShiftsLaterByPausedDuration()
    {
        // [AC] REQ-QUEUE-23: shifts later by the paused duration on resume
        var pausedAt = Now.AddSeconds(-60);
        var frozen = _sut.GetEstimate(Input(status: EventStatus.Paused, pausedAt: pausedAt), Now);
        var resumedAt = Now.AddSeconds(240);
        var resumed = _sut.GetEstimate(Input(pausedSeconds: 300), resumedAt);
        Assert.Equal(frozen!.Value.AddSeconds(300), resumed);
    }

    [Fact]
    public void GetEstimate_NeverEarlierThanNow()
    {
        // [AC] REQ-QUEUE-22: never earlier than now
        var input = Input(waiting: 0, start: Now.AddMinutes(-30));
        Assert.Equal(Now, _sut.GetEstimate(input, Now));
    }

    [Fact]
    public void GetEstimate_NowBeforeSingingStart_ClampsToNow()
    {
        // [AC] REQ-QUEUE-22: elapsed never negative (clock skew)
        var input = Input(waiting: 0, start: Now.AddMinutes(2));
        Assert.Equal(Now.AddMinutes(4), _sut.GetEstimate(input, Now));
    }

    [Fact]
    public void GetEstimate_RecomputedWithLaterNow_ReflectsRefresh()
    {
        // [AC] REQ-QUEUE-45: recomputation with a later now
        var input = Input(waiting: 0, start: Now.AddMinutes(-1));
        Assert.Equal(Now.AddMinutes(3), _sut.GetEstimate(input, Now));
        Assert.Equal(Now.AddMinutes(1).AddMinutes(2), _sut.GetEstimate(input, Now.AddMinutes(1)));
    }

    [Fact]
    public void GetEstimate_DoesNotCountEntriesAFinishWouldAppend()
    {
        // [AC] REQ-QUEUE-24: only entries present now are counted
        var input = Input(done: 9, waiting: 1, avg: 240);
        Assert.Equal(Now.AddMinutes(8 - 1), _sut.GetEstimate(input, Now));
    }
}
