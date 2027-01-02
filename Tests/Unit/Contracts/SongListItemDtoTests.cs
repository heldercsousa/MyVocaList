using MyVocaList.Contracts.DTOs.List;

namespace MyVocaList.Tests.Unit.Contracts;

public class SongListItemDtoTests
{
    // [AC] REQ-WIKI-11: song picture, then artist picture, then none
    [Fact]
    public void ImageUrl_FollowsSongArtistPriority()
    {
        Assert.Equal("s", new SongListItemDto(1, "T", 2, "A", null, "s", "a").ImageUrl);
        Assert.Equal("a", new SongListItemDto(1, "T", 2, "A", null, null, "a").ImageUrl);
        Assert.Null(new SongListItemDto(1, "T", 2, "A", null).ImageUrl);
    }
}
