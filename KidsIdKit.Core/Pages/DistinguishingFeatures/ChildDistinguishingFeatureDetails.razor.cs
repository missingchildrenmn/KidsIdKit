using KidsIdKit.Core.Data;
using KidsIdKit.Core.Pages.SocialMediaAccounts;
using KidsIdKit.Core.Services;
using KidsIdKit.Core.SharedComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace KidsIdKit.Core.Pages.DistinguishingFeatures;

public partial class ChildDistinguishingFeatureDetails : EditablePageBase<Data.DistinguishingFeature>
{
    private const double BodyViewWidth = 180d;
    private const double BodyViewHeight = 360d;
    private const string FrontBodyView = "Front";
    private const string BackBodyView = "Back";
    private const string LeftSideBodyView = "Left side";
    private const string RightSideBodyView = "Right side";

    private double _bodyRotationDegrees;

    [Inject] private IFamilyStateService FamilyState { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;

    [Parameter] public int ChildId { get; set; }
    [Parameter] public int FeatureId { get; set; }

    readonly string PageTitle = "Distinguishing Feature (birthmark, moles, scars - self-harm and otherwise, etc.)";
    KidsIdKit.Core.Data.ChildDetails? CurrentChild;
    //DistinguishingFeature? DistinguishingFeature;
    private bool SelectingImage;
    private string? messageText;
    public override string MenuBarTitle { get; protected set; } = "Distinguishing Feature";

    private static string GetBodyLocationXPercent(Data.DistinguishingFeature feature) =>
        $"{Math.Clamp(feature.BodyLocationX!.Value, 0d, 1d) * 100d:0.##}%";

    private static string GetBodyLocationYPercent(Data.DistinguishingFeature feature) =>
        $"{Math.Clamp(feature.BodyLocationY!.Value, 0d, 1d) * 100d:0.##}%";

    private string GetCurrentBodyView() => GetViewForRotation(_bodyRotationDegrees);

    private string GetAvatarViewClass() => $"body-3d-avatar--{GetCurrentBodyView().Replace(" ", string.Empty, StringComparison.Ordinal)}";

    private string GetAvatarTransform() => GetCurrentBodyView() switch
    {
        "Right side" => "rotateY(65deg) scaleX(0.9)",
        "Back" => "rotateY(180deg)",
        "Left side" => "rotateY(-65deg) scaleX(0.9)",
        _ => "rotateY(0deg)"
    };

    private static string GetViewForRotation(double rotation)
    {
        var normalizedRotation = (rotation % 360d + 360d) % 360d;
        return normalizedRotation switch
        {
            >= 45d and < 135d => RightSideBodyView,
            >= 135d and < 225d => BackBodyView,
            >= 225d and < 315d => LeftSideBodyView,
            _ => FrontBodyView
        };
    }

    private static double GetRotationForView(string? view) => view switch
    {
        RightSideBodyView => 90d,
        BackBodyView => 180d,
        LeftSideBodyView => 270d,
        _ => 0d
    };

    private bool HasBodyLocationInCurrentView(Data.DistinguishingFeature feature) =>
        feature.BodyLocationView == GetCurrentBodyView() &&
        feature.BodyLocationX is double x && double.IsFinite(x) &&
        feature.BodyLocationY is double y && double.IsFinite(y);

    private void RotateBody(int degrees) => _bodyRotationDegrees = (_bodyRotationDegrees + degrees + 360d) % 360d;

    private void SelectBodyLocation(PointerEventArgs args)
    {
        if (args.Button != 0)
        {
            return;
        }

        var x = args.OffsetX / BodyViewWidth;
        var y = args.OffsetY / BodyViewHeight;
        if (!IsWithinBodyOutline(x, y))
        {
            return;
        }

        var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
        if (editingObject is not null)
        {
            SetBodyLocation(editingObject, GetCurrentBodyView(), x, y);
        }
    }

    private static bool IsWithinBodyOutline(double x, double y) =>
        (y is >= 0.06 and <= 0.18 && x is >= 0.39 and <= 0.61) ||
        (y is >= 0.17 and <= 0.25 && x is >= 0.42 and <= 0.58) ||
        (y is >= 0.22 and <= 0.51 && x is >= 0.31 and <= 0.69) ||
        (y is >= 0.25 and <= 0.55 && (x is >= 0.19 and <= 0.33 || x is >= 0.67 and <= 0.81)) ||
        (y is >= 0.47 and <= 0.59 && x is >= 0.35 and <= 0.65) ||
        (y is >= 0.54 and <= 0.90 && (x is >= 0.32 and <= 0.49 || x is >= 0.51 and <= 0.68)) ||
        (y is >= 0.86 and <= 0.94 && (x is >= 0.25 and <= 0.48 || x is >= 0.52 and <= 0.75));

    private void AdjustBodyLocation(KeyboardEventArgs args)
    {
        if (args.Key is "ArrowLeft" or "ArrowRight" or "ArrowUp" or "ArrowDown")
        {
            var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
            if (editingObject is null)
            {
                return;
            }

            var sameView = editingObject.BodyLocationView == GetCurrentBodyView() &&
                editingObject.BodyLocationX is double currentX && double.IsFinite(currentX) &&
                editingObject.BodyLocationY is double currentY && double.IsFinite(currentY);
            var x = sameView ? Math.Clamp(editingObject.BodyLocationX!.Value, 0d, 1d) : 0.5d;
            var y = sameView ? Math.Clamp(editingObject.BodyLocationY!.Value, 0d, 1d) : 0.5d;

            switch (args.Key)
            {
                case "ArrowLeft": x -= 1d / BodyViewWidth; break;
                case "ArrowRight": x += 1d / BodyViewWidth; break;
                case "ArrowUp": y -= 1d / BodyViewHeight; break;
                case "ArrowDown": y += 1d / BodyViewHeight; break;
            }

            SetBodyLocation(editingObject, GetCurrentBodyView(), x, y);
        }
        else if (args.Key == "Enter" || args.Key == " ")
        {
            RotateBody(90);
        }
    }

    private static void SetBodyLocation(Data.DistinguishingFeature feature, string view, double x, double y)
    {
        feature.BodyLocation = null;
        feature.BodyLocationView = view;
        feature.BodyLocationX = Math.Clamp(x, 0d, 1d);
        feature.BodyLocationY = Math.Clamp(y, 0d, 1d);
    }

    private void ClearBodyLocation()
    {
        var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
        if (editingObject is not null)
        {
            editingObject.BodyLocation = null;
            editingObject.BodyLocationView = null;
            editingObject.BodyLocationX = null;
            editingObject.BodyLocationY = null;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        var child = FamilyState.GetChild(ChildId);
        if (child != null)
        {
            CurrentChild = child.ChildDetails;

            if (FeatureId == -1)
            {
                var newFeature = new DistinguishingFeature();
                newFeature.Id = child.DistinguishingFeatures.Count == 0 ? 0 : child.DistinguishingFeatures.Max(r => r.Id) + 1;
                PageState.InitStateItem<Data.DistinguishingFeature?>(EditingObjectState, newFeature);
            }
            else if (FeatureId >= 0 && FeatureId < child.DistinguishingFeatures.Count)
            {
                PageState.InitStateItem<Data.DistinguishingFeature?>(EditingObjectState, child.DistinguishingFeatures[FeatureId]);
            }
            var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
            if (editingObject != null)
            {
                _bodyRotationDegrees = GetRotationForView(editingObject.BodyLocationView);
                PageState.InitStateItem<string?>(OriginalSnapshotState, SerializeObject(editingObject));
            }
        }
    }

    protected override async Task SaveData()
    {
        messageText = string.Empty;
        // Validate before saving
        if (ValidateChangesForSave())
        {
            BusyMessage = "Saving...";
            ShowBusyIndicator = true;
            await InvokeAsync(StateHasChanged);
            try
            {
                await Task.Run(async () =>
                {
                    var child = FamilyState.GetChild(ChildId);
                    var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
                    if (child != null && editingObject is not null)
                    {
                        if (FeatureId == -1)
                        {
                            child.DistinguishingFeatures.Add(editingObject);
                        }
                        await FamilyState.SaveAsync();
                    }
                });
                await NavigateBack();
            }
            catch (Exception e)
            {
                messageText = e.Message;
            }
            finally
            {
                BusyMessage = string.Empty;
                ShowBusyIndicator = false;
            }
        }
    }

    protected override DistinguishingFeature ResetUnalteredObject(DistinguishingFeature unalteredObject)
    {
        var child = FamilyState.GetChild(ChildId);
        if (child == null)
        {
            return unalteredObject;
        }

        if (child.DistinguishingFeatures.Any(f => f.Id == FeatureId))
        {
            var index = child.DistinguishingFeatures.FindIndex(f => f.Id == FeatureId);
            if (index >= 0)
            {
                child.DistinguishingFeatures[index] = unalteredObject;
            }
            else
            {
                Console.WriteLine($"Distinguishing Feature with an ID of {FeatureId} was not found.");
            }
        }
        return unalteredObject;
    }
}
