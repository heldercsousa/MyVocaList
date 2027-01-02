using System.Text;

namespace MyVocaList.Tests.Unit.Services;

public class BuildInfoTests
{
    private const string Sha7 = "9f9907c";

    private const string DetailsText =
        "#branch\ndevelop\n#uncommitted\n M MyVocaList/a.cs\nR  old.cs -> new name.cs\n#commits\nmerge: BUG-085 — x\nfeat: 50% done; ok\n";

    private static MemoryStream Utf8(string text) => new(Encoding.UTF8.GetBytes(text));

    [Fact]
    public void ParseIdentity_WithSha_SplitsVersionAndShortSha()
    {
        // [AC] REQ-BID-01: version shown is the real MinVer version, SHA split off
        // [AC] REQ-BID-02 covered by ShortSha assertion below
        var id = BuildInfo.ParseIdentity("0.2.0-alpha.0.5+9f9907cd5fedc53e2f", null, TimeZoneInfo.Utc);

        Assert.Equal("0.2.0-alpha.0.5", id.Version);
        Assert.Equal(Sha7, id.ShortSha);

        // [AC] REQ-BID-02: no SHA in the version -> empty short SHA
        var noSha = BuildInfo.ParseIdentity("0.2.0", null, TimeZoneInfo.Utc);
        Assert.Equal("0.2.0", noSha.Version);
        Assert.Equal("", noSha.ShortSha);

        // [AC] REQ-BID-03: UTC build timestamp shown as local yyyy-MM-dd HH:mm
        var zone = TimeZoneInfo.CreateCustomTimeZone("t", TimeSpan.FromHours(-3), "t", "t");
        var local = BuildInfo.ParseIdentity("0.2.0+abc", "2026-11-09T21:16:00.0000000Z", zone);
        Assert.Equal("2026-11-09 18:16", local.BuiltAtLocal);
    }

    [Fact]
    public void ParseIdentity_NullInputs_ReturnEmptyStrings()
    {
        // [AC] REQ-BID-03: missing attributes never throw
        var id = BuildInfo.ParseIdentity(null, null, TimeZoneInfo.Utc);

        Assert.Equal("", id.Version);
        Assert.Equal("", id.ShortSha);
        Assert.Equal("", id.BuiltAtLocal);
    }

    [Fact]
    public void ReadDetails_ParsesEverySection()
    {
        // [AC] REQ-BID-07: branch name is shown; [AC] REQ-BID-08: commit subjects in file order,
        // fewer than 10 tolerated, ';' and '%' verbatim
        var d = BuildInfo.ReadDetails(Utf8(DetailsText), Sha7);

        Assert.Equal("develop", d!.Branch);
        Assert.Equal("merge: BUG-085 — x", d.RecentCommits[0]);
        Assert.Equal("feat: 50% done; ok", d.RecentCommits[1]);
        Assert.Equal(2, d.RecentCommits.Count);
        Assert.Contains("feat: 50% done; ok", d.RecentCommits);
    }

    [Fact]
    public void ReadDetails_DetachedHead_ShowsShortSha()
    {
        // [AC] REQ-BID-07: detached HEAD displays as "detached @ <sha7>"
        var d = BuildInfo.ReadDetails(Utf8(DetailsText.Replace("develop", "HEAD")), Sha7);

        Assert.Equal("detached @ 9f9907c", d!.Branch);
    }

    [Fact]
    public void ReadDetails_PorcelainLines_TrimsStatusPrefix()
    {
        // [AC] REQ-BID-09: uncommitted paths listed with status prefix trimmed
        var d = BuildInfo.ReadDetails(Utf8(DetailsText), Sha7);

        Assert.Equal(new[] { "MyVocaList/a.cs", "old.cs -> new name.cs" }, d!.UncommittedPaths);
        Assert.True(d.IsDirty);
    }

    [Fact]
    public void ReadDetails_Crlf_SameResult()
    {
        // [AC] REQ-BID-08: CRLF input parses identically to LF
        var lf = BuildInfo.ReadDetails(Utf8(DetailsText), Sha7);
        var crlf = BuildInfo.ReadDetails(Utf8(DetailsText.Replace("\n", "\r\n")), Sha7);

        Assert.Equal(lf!.Branch, crlf!.Branch);
        Assert.Equal(lf.UncommittedPaths, crlf.UncommittedPaths);
        Assert.Equal(lf.RecentCommits, crlf.RecentCommits);
    }

    [Fact]
    public void ReadDetailsAndStatus_MissingResource_ReturnsNull()
    {
        // [AC] REQ-BID-10: no or empty embedded resource -> no details, no status
        Assert.Null(BuildInfo.ReadDetails(null, Sha7));
        Assert.Null(BuildInfo.ReadDetails(Utf8(""), Sha7));
        Assert.Null(BuildInfo.ReadStatus(null));
    }

    [Fact]
    public void ToGroups_HidesEmptyGroups_LabelsWithCounts()
    {
        // [AC] REQ-BID-08: clean build shows only the Changes group with its count
        var clean = BuildInfo.ReadDetails(Utf8(DetailsText.Replace(" M MyVocaList/a.cs\nR  old.cs -> new name.cs\n", "")), Sha7);
        Assert.False(clean!.IsDirty);
        Assert.Empty(clean.UncommittedPaths);
        var cleanGroups = BuildInfo.ToGroups(clean, null);

        Assert.Single(cleanGroups);
        Assert.Equal("changes", cleanGroups[0].Key);
        Assert.Equal("Changes (2)", cleanGroups[0].Label);

        // [AC] REQ-BID-09: dirty build shows Uncommitted first
        var dirty = BuildInfo.ToGroups(BuildInfo.ReadDetails(Utf8(DetailsText), Sha7), null);

        Assert.Equal("uncommitted", dirty[0].Key);
        Assert.Equal("Uncommitted (2)", dirty[0].Label);
        Assert.Equal("changes", dirty[1].Key);
    }

    [Fact]
    public void DefaultGroupIndex_PrefersInProgressThenChanges()
    {
        // [AC] REQ-BID-08: default chip is In progress, else Changes
        var rows = new List<BuildRow>();
        var groups = new List<BuildGroup>
        {
            new("uncommitted", "Uncommitted (1)", rows),
            new("changes", "Changes (1)", rows),
            new("inprogress", "In progress (1)", rows),
        };

        Assert.Equal(2, BuildInfo.DefaultGroupIndex(groups));
        Assert.Equal(1, BuildInfo.DefaultGroupIndex(groups.Take(2).ToList()));
        Assert.Equal(0, BuildInfo.DefaultGroupIndex(groups.Take(1).ToList()));

        // [AC] REQ-BID-10: no groups -> no selection
        Assert.Equal(-1, BuildInfo.DefaultGroupIndex(new List<BuildGroup>()));
    }

    [Fact]
    public void ReadStatus_MalformedLines_Ignored()
    {
        // [AC] REQ-BID-13: lines that do not match P/D shapes are skipped, not fatal
        var s = BuildInfo.ReadStatus(Utf8("garbage line\nP\tOk\tg\nX\tnope\n"));

        Assert.Single(s!.InProgress);
        Assert.Equal("Ok", s.InProgress[0].Title);
        Assert.Empty(s.DoneThisMonth);
    }

    [Fact]
    public void ToGroups_WithStatus_AddsInProgressAndDone()
    {
        // [AC] REQ-BID-11: in-progress row's supporting text is its gate
        // [AC] REQ-BID-12: done rows appear under the Done group
        var status = BuildInfo.ReadStatus(Utf8("P\tAlpha\tVerify on device\nD\tDone one\n"));

        var groups = BuildInfo.ToGroups(null, status);

        Assert.Equal(new[] { "inprogress", "done" }, groups.Select(g => g.Key).ToArray());
        Assert.Equal("In progress (1)", groups[0].Label);
        Assert.Equal("Done (1)", groups[1].Label);
        Assert.Equal("Verify on device", groups[0].Rows[0].SupportingText);
        Assert.Equal("", groups[1].Rows[0].SupportingText);
        Assert.Equal("Alpha", status!.InProgress[0].Title);
        Assert.Equal(new[] { "Done one" }, status.DoneThisMonth);
    }
}
