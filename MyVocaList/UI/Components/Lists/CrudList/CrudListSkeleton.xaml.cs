namespace MyVocaList.UI.Components.Lists.CrudList;

/// <summary>Placeholder rows shown over a CRUD list while it loads, with their opacity pulse.</summary>
public partial class CrudListSkeleton : ContentView
{
    private const string SkeletonAnimationName = "CrudListViewSfSkeletonPulse";
    private const uint SkeletonPulseLengthMs = 1400;
    private const double SkeletonOpacityHigh = 1.0;
    private const double SkeletonOpacityLow = 0.4;

    /// <summary>Shows the placeholder and runs its pulse.</summary>
    public static readonly BindableProperty IsActiveProperty =
        BindableProperty.Create(nameof(IsActive), typeof(bool),
            typeof(CrudListSkeleton), false,
            propertyChanged: (b, _, _) => ((CrudListSkeleton)b).OnIsActiveChanged());

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public CrudListSkeleton()
    {
        InitializeComponent();
    }

    private void OnIsActiveChanged()
    {
        IsVisible = IsActive;
        ApplySkeletonPulse();
    }

    /// <summary>Starts the skeleton opacity pulse while active; stops it otherwise.</summary>
    private void ApplySkeletonPulse()
    {
        if (skeletonBones == null)
            return;

        this.AbortAnimation(SkeletonAnimationName);
        skeletonBones.Opacity = SkeletonOpacityHigh;

        if (!IsActive)
            return;

        var pulse = new Animation
        {
            { 0, 0.5, new Animation(v => skeletonBones.Opacity = v, SkeletonOpacityHigh, SkeletonOpacityLow) },
            { 0.5, 1, new Animation(v => skeletonBones.Opacity = v, SkeletonOpacityLow, SkeletonOpacityHigh) },
        };
        pulse.Commit(this, SkeletonAnimationName, length: SkeletonPulseLengthMs,
            finished: (_, _) => skeletonBones.Opacity = SkeletonOpacityHigh,
            repeat: () => IsActive);
    }
}
