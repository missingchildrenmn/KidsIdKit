using KidsIdKit.Core.Data;
using KidsIdKit.Core.Pages.SocialMediaAccounts;
using KidsIdKit.Core.Services;
using KidsIdKit.Core.SharedComponents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace KidsIdKit.Core.Pages.DistinguishingFeatures;

public partial class ChildDistinguishingFeatureDetails : EditablePageBase<Data.DistinguishingFeature>
{
    private static readonly (string Name, int X, int Y)[] FrontBodyLocations =
    {
        ("Front of head", 60, 24),
        ("Front of neck", 60, 43),
        ("Front right shoulder", 43, 52),
        ("Front left shoulder", 77, 52),
        ("Front right upper arm", 34, 66),
        ("Front left upper arm", 86, 66),
        ("Front right forearm", 28, 83),
        ("Front left forearm", 92, 83),
        ("Front right hand", 24, 98),
        ("Front left hand", 96, 98),
        ("Front chest", 60, 65),
        ("Front abdomen", 60, 91),
        ("Front right thigh", 52, 132),
        ("Front left thigh", 68, 132),
        ("Front right knee", 49, 157),
        ("Front left knee", 71, 157),
        ("Front right lower leg", 47, 185),
        ("Front left lower leg", 73, 185),
        ("Front right foot", 45, 212),
        ("Front left foot", 75, 212)
    };

    private static readonly (string Name, int X, int Y)[] BackBodyLocations =
    {
        ("Back of head", 60, 24),
        ("Back of neck", 60, 43),
        ("Back right shoulder", 77, 52),
        ("Back left shoulder", 43, 52),
        ("Back right upper arm", 86, 66),
        ("Back left upper arm", 34, 66),
        ("Back right forearm", 92, 83),
        ("Back left forearm", 28, 83),
        ("Back right hand", 96, 98),
        ("Back left hand", 24, 98),
        ("Upper back", 60, 65),
        ("Lower back", 60, 91),
        ("Back right thigh", 68, 132),
        ("Back left thigh", 52, 132),
        ("Back right knee", 71, 157),
        ("Back left knee", 49, 157),
        ("Back right calf", 73, 185),
        ("Back left calf", 47, 185),
        ("Back right heel", 75, 212),
        ("Back left heel", 45, 212)
    };

    private static readonly (string Name, int X, int Y)[] LeftSideBodyLocations =
    {
        ("Left side of head", 52, 25),
        ("Left side of neck", 54, 45),
        ("Left shoulder", 58, 55),
        ("Left upper arm", 74, 69),
        ("Left forearm", 82, 87),
        ("Left hand", 88, 104),
        ("Left side of chest", 55, 72),
        ("Left side of abdomen", 55, 101),
        ("Left hip", 56, 122),
        ("Left thigh", 60, 145),
        ("Left knee", 61, 166),
        ("Left lower leg", 62, 192),
        ("Left foot", 70, 216)
    };

    private static readonly (string Name, int X, int Y)[] RightSideBodyLocations =
    {
        ("Right side of head", 68, 25),
        ("Right side of neck", 66, 45),
        ("Right shoulder", 62, 55),
        ("Right upper arm", 46, 69),
        ("Right forearm", 38, 87),
        ("Right hand", 32, 104),
        ("Right side of chest", 65, 72),
        ("Right side of abdomen", 65, 101),
        ("Right hip", 64, 122),
        ("Right thigh", 60, 145),
        ("Right knee", 59, 166),
        ("Right lower leg", 58, 192),
        ("Right foot", 50, 216)
    };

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

    private static bool IsBodyLocationActivationKey(KeyboardEventArgs args) =>
        args.Key is "Enter" or " ";

    private void SelectBodyLocationOnKeyDown(KeyboardEventArgs args, string location)
    {
        if (IsBodyLocationActivationKey(args))
        {
            SelectBodyLocation(location);
        }
    }

    private void SelectBodyLocation(string location)
    {
        var editingObject = PageState.GetStateItem<Data.DistinguishingFeature?>(EditingObjectState).Value;
        if (editingObject is not null)
        {
            editingObject.BodyLocation = location;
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
