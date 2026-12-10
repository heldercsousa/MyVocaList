namespace MyVocaList.UI.Messages;

/// <summary>
/// Sent by the "Find videos" page for each "Add to song" tap. The caller handles only its own
/// <paramref name="RequestId"/>; the video id is the only data returned (REQ-YTS-03).
/// </summary>
public sealed record YouTubeVideoPickedMessage(string RequestId, string VideoId);
