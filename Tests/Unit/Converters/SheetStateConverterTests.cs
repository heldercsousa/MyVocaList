using System.Globalization;
using MyVocaList.UI.Converters;
using MyVocaList.UI.ViewModels;
using SfSheetState = Syncfusion.Maui.Toolkit.BottomSheet.BottomSheetState;

namespace MyVocaList.Tests.Unit.Converters;

public class SheetStateConverterTests
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
    private readonly SheetStateConverter _state = new();
    private readonly SheetStateToIsOpenConverter _isOpen = new();

    // [AC] REQ-UIMIG-07: with a bottom sheet open, back closes it
    [Theory]
    [InlineData(SheetState.Hidden, SfSheetState.Hidden)]
    [InlineData(SheetState.HalfExpanded, SfSheetState.HalfExpanded)]
    [InlineData(SheetState.FullExpanded, SfSheetState.FullExpanded)]
    public void Convert_MapsViewModelStateToSheetState(SheetState input, SfSheetState expected)
        => Assert.Equal(expected, _state.Convert(input, typeof(SfSheetState), null, Culture));

    // [AC] REQ-UIMIG-07: with a bottom sheet open, back closes it
    [Theory]
    [InlineData(SfSheetState.Hidden, SheetState.Hidden)]
    [InlineData(SfSheetState.Collapsed, SheetState.Hidden)]
    [InlineData(SfSheetState.HalfExpanded, SheetState.HalfExpanded)]
    [InlineData(SfSheetState.FullExpanded, SheetState.FullExpanded)]
    public void ConvertBack_MapsSheetStateToViewModelState(SfSheetState input, SheetState expected)
        => Assert.Equal(expected, _state.ConvertBack(input, typeof(SheetState), null, Culture));

    // [AC] REQ-UIMIG-07: with a bottom sheet open, back closes it
    [Fact]
    public void IsOpen_MapsStateToBoolBothWays()
    {
        Assert.False((bool)_isOpen.Convert(SheetState.Hidden, typeof(bool), null, Culture));
        Assert.True((bool)_isOpen.Convert(SheetState.HalfExpanded, typeof(bool), null, Culture));
        Assert.True((bool)_isOpen.Convert(SheetState.FullExpanded, typeof(bool), null, Culture));
        Assert.Equal(SheetState.Hidden, _isOpen.ConvertBack(false, typeof(SheetState), null, Culture));
        Assert.Same(Binding.DoNothing, _isOpen.ConvertBack(true, typeof(SheetState), null, Culture));
    }
}
