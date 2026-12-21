using Content.Client._Aquila.Guidebook.Helpers;
using Content.Client.UserInterface.Controls.FancyTree;
using Content.Shared.Guidebook;

namespace Content.Client.Guidebook.Controls;

public sealed partial class GuidebookWindow
{
    private readonly Dictionary<int, bool> _savedGuideExpansion = new();
    private bool _guideSearchActive;

    private void InitializeGuideSearchAquila()
    {
        GuideSearchBar.OnTextChanged += _ => ApplyGuideSearchAquila();
    }

    private void ResetGuideSearchAquila()
    {
        _savedGuideExpansion.Clear();
        _guideSearchActive = false;
        GuideSearchBar.SetText(string.Empty, false);
        GuideSearchEmptyLabel.Visible = false;
        foreach (var item in Tree.Items)
        {
            item.Visible = true;
        }

        Tree.QueueRowStyleUpdate();
    }

    private void RevealGuideSearchAquila(GuideEntry entry)
    {
        if (!Tree.TryGetIndexFromMetadata(entry, out var index))
            return;
        if (Tree.Items[index.Value].Visible)
            return;

        GuideSearchBar.SetText(string.Empty, false);
        ApplyGuideSearchAquila();
    }

    private void ApplyGuideSearchAquila()
    {
        var queryTokens = GuidebookSearchHelper.GetTokens(GuideSearchBar.Text);
        if (queryTokens.Count == 0)
        {
            if (_guideSearchActive)
            {
                foreach (var item in Tree.Items)
                {
                    if (_savedGuideExpansion.TryGetValue(item.Index, out var expanded))
                        item.SetExpanded(expanded);
                }

                _savedGuideExpansion.Clear();
                _guideSearchActive = false;
            }

            foreach (var item in Tree.Items)
            {
                item.Visible = true;
            }

            GuideSearchEmptyLabel.Visible = false;
            Tree.QueueRowStyleUpdate();
            return;
        }

        if (!_guideSearchActive)
        {
            foreach (var item in Tree.Items)
            {
                _savedGuideExpansion[item.Index] = item.Expanded;
            }

            _guideSearchActive = true;
        }

        var count = Tree.Items.Count;
        var visible = new bool[count];
        var anyMatch = false;
        for (var i = 0; i < count; i++)
        {
            if (Tree.Items[i].Metadata is not GuideEntry entry)
                continue;

            var isMatch = GuidebookSearchHelper.Matches(queryTokens, Loc.GetString(entry.Name), entry.Id);
            visible[i] = isMatch;
            anyMatch |= isMatch;
        }

        for (var i = count - 1; i >= 0; i--)
        {
            if (!visible[i])
                continue;

            var parent = Tree.Items[i].Parent;
            while (parent != null && parent is not TreeItem)
                parent = parent.Parent;

            if (parent is TreeItem parentItem)
                visible[parentItem.Index] = true;
        }

        for (var i = 0; i < count; i++)
        {
            var item = Tree.Items[i];
            item.Visible = visible[i];
            if (visible[i] && item.Body.ChildCount > 0)
                item.SetExpanded(true);
        }

        Tree.QueueRowStyleUpdate();
        GuideSearchEmptyLabel.Visible = !anyMatch;
    }
}
