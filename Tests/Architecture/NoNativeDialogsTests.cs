using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Architecture;

/// <summary>The app never uses native dialogs; confirmations and prompts are SfBottomSheet.</summary>
public class NoNativeDialogsTests
{
    private static readonly string[] NativeDialogCalls = ["DisplayAlert", "DisplayActionSheet", "DisplayPromptAsync"];

    [Fact]
    // [AC] REQ-QUEUE-46: no source file under MyVocaList/UI calls a native dialog.
    public void NoDisplayAlertUsed()
    {
        var uiDir = TestSourcePaths.LocateDirectory("MyVocaList/UI");
        var separator = Path.DirectorySeparatorChar;

        var offenders = Directory.GetFiles(uiDir, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{separator}obj{separator}") && !p.Contains($"{separator}bin{separator}"))
            .Where(p => { var text = File.ReadAllText(p); return NativeDialogCalls.Any(text.Contains); })
            .Select(p => Path.GetRelativePath(uiDir, p))
            .ToList();

        Assert.Empty(offenders);
    }
}
