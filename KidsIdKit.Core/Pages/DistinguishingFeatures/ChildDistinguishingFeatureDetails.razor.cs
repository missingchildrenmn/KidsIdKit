using KidsIdKit.Core.Data;
using KidsIdKit.Core.Pages.SocialMediaAccounts;
using KidsIdKit.Core.Services;
using KidsIdKit.Core.SharedComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace KidsIdKit.Core.Pages.DistinguishingFeatures;

public partial class ChildDistinguishingFeatureDetails : EditablePageBase<Data.DistinguishingFeature>
{
    private const double BodyViewWidth = 120d;
    private const double BodyViewHeight = 240d;
    private const string FrontBodyView = "Front";
    private const string BackBodyView = "Back";
    private const string LeftSideBodyView = "Left side";
    private const string RightSideBodyView = "Right side";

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

    private static bool HasBodyLocationInView(Data.DistinguishingFeature feature, string view) =>
        feature.BodyLocationView == view &&
        feature.BodyLocationX is double x && double.IsFinite(x) &&
        feature.BodyLocationY is double y && double.IsFinite(y);

    private static double GetBodyLocationX(Data.DistinguishingFeature feature) =>
        Math.Clamp(feature.BodyLocationX!.Value, 0d, 1d) * BodyViewWidth;

    private static double GetBodyLocationY(Data.DistinguishingFeature feature) =>
        Math.Clamp(feature.BodyLocationY!.Value, 0d, 1d) * BodyViewHeight;

    private void SelectBodyLocation(PointerEventArgs args, string view)
    {
        if (args.Button != 0)
        {
            return;
        }

        var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
        if (editingObject is not null)
        {
            SetBodyLocation(editingObject, view, args.OffsetX / BodyViewWidth, args.OffsetY / BodyViewHeight);
        }
    }

    private void AdjustBodyLocation(KeyboardEventArgs args, string view)
    {
        if (args.Key is not ("ArrowLeft" or "ArrowRight" or "ArrowUp" or "ArrowDown" or "Enter" or " "))
        {
            return;
        }

        var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
        if (editingObject is null)
        {
            return;
        }

        var sameView = editingObject.BodyLocationView == view &&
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

        SetBodyLocation(editingObject, view, x, y);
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
