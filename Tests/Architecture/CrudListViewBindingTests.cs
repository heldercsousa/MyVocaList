using System.Text.RegularExpressions;
using MyVocaList.Tests.Infrastructure;
using MyVocaList.UI.Components.Lists.CrudList;
using Syncfusion.Maui.Toolkit.Buttons;

namespace MyVocaList.Tests.Architecture;

/// <summary>Every binding path in the CRUD list XAML names a public property of the type it binds to.</summary>
public class CrudListViewBindingTests
{
    private const string CrudListViewFile = "MyVocaList/UI/Components/CrudListView.xaml";
    private const string CrudListSkeletonFile = "MyVocaList/UI/Components/Lists/CrudList/CrudListSkeleton.xaml";
    private const string CrudListConfirmPanelFile = "MyVocaList/UI/Components/Lists/CrudList/CrudListConfirmPanel.xaml";
    private const string CrudListItemActionsPanelFile = "MyVocaList/UI/Components/Lists/CrudList/CrudListItemActionsPanel.xaml";

    // A {Binding ...} expression, nested braces included.
    private static readonly Regex BindingExpression =
        new(@"\{Binding\b((?>[^{}]+|\{(?<open>)|\}(?<-open>))*)(?(open)(?!))\}");

    private static readonly Regex XamlComment = new("<!--.*?-->", RegexOptions.Singleline);

    private static readonly Regex BindingWord = new(@"\b(Template)?Binding\b");

    [Theory]
    [InlineData(CrudListViewFile, typeof(CrudListView))]
    [InlineData(CrudListSkeletonFile, typeof(CrudListSkeleton))]
    [InlineData(CrudListConfirmPanelFile, typeof(CrudListConfirmPanel))]
    [InlineData(CrudListItemActionsPanelFile, typeof(CrudListItemActionsPanel))]
    // [AC] REQ-CLSP-11: a binding that names a member that does not exist fails, naming the file and the member.
    public void Bindings_NameExistingMembers(string file, Type rootType)
    {
        var repoRoot = Path.GetDirectoryName(TestSourcePaths.LocateSource("MyVocaList.sln"))!;
        var xaml = XamlComment.Replace(File.ReadAllText(Path.Combine(repoRoot, file)), string.Empty);
        var boundTypes = new HashSet<Type>();
        var missing = new List<string>();

        var matches = BindingExpression.Matches(xaml);

        // A binding written in a form the reader cannot read must fail, not be skipped.
        Assert.Equal(BindingWord.Count(xaml), matches.Count);

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            var arguments = match.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var path = arguments.FirstOrDefault(a => !a.Contains('='))
                ?? arguments.FirstOrDefault(a => a.StartsWith("Path="))?["Path=".Length..];
            var source = arguments.FirstOrDefault(a => a.StartsWith("Source="));
            var boundType = source switch
            {
                null => typeof(ICrudListViewModel),
                "Source={x:Reference self}" => rootType,
                "Source={RelativeSource AncestorType={x:Type buttons:SfButton}}" => typeof(SfButton),
                _ => null
            };

            if (boundType is null)
            {
                missing.Add($"{file}: unknown {source}");
                continue;
            }

            boundTypes.Add(boundType);
            if (path is not null && !HasMember(boundType, path))
                missing.Add($"{file}: {path}");
        }

        Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));

        // Guards the reader itself: a pattern that matched nothing would otherwise pass.
        if (file == CrudListViewFile)
        {
            Assert.Contains(typeof(ICrudListViewModel), boundTypes);
            Assert.Contains(rootType, boundTypes);
        }

        if (file == CrudListItemActionsPanelFile)
        {
            Assert.Contains(typeof(ICrudListViewModel), boundTypes);
            Assert.Contains(typeof(SfButton), boundTypes);
        }
    }

    private static bool HasMember(Type type, string path)
    {
        foreach (var name in path.Split('.'))
        {
            // An interface does not report the properties of its base interfaces, so they are searched too.
            var property = type.GetInterfaces().Prepend(type)
                .SelectMany(t => t.GetProperties())
                .FirstOrDefault(p => p.Name == name);
            if (property is null) return false;
            type = property.PropertyType;
        }

        return true;
    }
}
