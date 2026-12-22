using MyVocaList.Domain.ReadModels;

namespace MyVocaList.Tests.Unit.ReadModels;

public class QueueEntryViewTests
{
    [Fact]
    // [AC] REQ-QUEUE-13: Waiting rows are numbered from 1 for display; the stored Position stays 0-based
    public void DisplayPosition_IsPositionPlusOne()
    {
        var row = new QueueEntryView(1, 1, "Dan Wu", 1, 0, true, null, null, null, null, null);

        Assert.Equal(1, row.DisplayPosition);
        Assert.Equal(0, row.Position);
    }
}
