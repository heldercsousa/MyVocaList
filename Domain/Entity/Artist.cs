namespace MyVocaList.Domain.Entity;

public class Artist
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string? ExternalProvider { get; set; }
    public string? ExternalId { get; set; }
    /// <summary>Absolute https picture URL, or null (REQ-ART-05). Bytes are never stored.</summary>
    public string? ImageUrl { get; set; }
    /// <summary>Author and licence of an automatic photo, or null (REQ-WIKI-08).</summary>
    public string? PhotoCredit { get; set; }
    /// <summary>Licence link of an automatic photo, or null (REQ-WIKI-08).</summary>
    public string? PhotoLicenseUrl { get; set; }
    /// <summary>The user removed the automatic photo, so it is not fetched again (REQ-WIKI-10).</summary>
    public bool PhotoDeclined { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<Song> OriginalSongs { get; set; } = [];
    public ICollection<Catalog> CatalogEntries { get; set; } = [];
}
