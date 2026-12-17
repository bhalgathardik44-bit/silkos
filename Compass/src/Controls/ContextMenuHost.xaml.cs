using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Compass.Core;
using Compass.ViewModels;

namespace Compass.Controls;

public sealed partial class ContextMenuHost : UserControl
{
    public IContextMenuService ViewModel { get; set; } = null!;

    public ContextMenuHost()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is IContextMenuService vm)
        {
            ViewModel = vm;
            // Subscribe to context menu events
        }
    }

    public void ShowContextMenu(ContextMenuContext context, Point position)
    {
        var menu = CreateMenuForContext(context);
        
        if (menu != null)
        {
            // Position the menu
            menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
            menu.ShowAt(this, position);
        }
    }

    public void HideContextMenu()
    {
        // Hide any open menu
    }

    private MenuFlyout? CreateMenuForContext(ContextMenuContext context)
    {
        var menu = new MenuFlyout
        {
            Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft
        };

        switch (context.Type)
        {
            case ContextMenuType.Tab:
                return CreateTabContextMenu(context);
            case ContextMenuType.Bookmark:
                return CreateBookmarkContextMenu(context);
            case ContextMenuType.History:
                return CreateHistoryContextMenu(context);
            case ContextMenuType.ReadingList:
                return CreateReadingListContextMenu(context);
            case ContextMenuType.WebPage:
                return CreateWebPageContextMenu(context);
            case ContextMenuType.Link:
                return CreateLinkContextMenu(context);
            case ContextMenuType.Image:
                return CreateImageContextMenu(context);
            case ContextMenuType.Selection:
                return CreateSelectionContextMenu(context);
            case ContextMenuType.Download:
                return CreateDownloadContextMenu(context);
            case ContextMenuType.Sidebar:
                return CreateSidebarContextMenu(context);
        }

        return null;
    }

    private MenuFlyout CreateTabContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        if (context.Tab != null)
        {
            var tab = context.Tab;
            
            AddMenuItem(menu, "New Tab", "\uE710", () => { /* New tab */ });
            AddMenuItem(menu, tab.IsPinned ? "Unpin Tab" : "Pin Tab", tab.IsPinned ? "\uE719" : "\uE718", () => { /* Pin/Unpin */ });
            AddMenuItem(menu, "Duplicate Tab", "\uE8A4", () => { /* Duplicate */ });
            AddMenuItem(menu, tab.IsMuted ? "Unmute Tab" : "Mute Tab", tab.IsMuted ? "\uE7D2" : "\uE7D0", () => { /* Mute/Unmute */ });
            
            menu.Items.Add(new MenuFlyoutSeparator());
            
            AddMenuItem(menu, "Close Tab", "\uE711", () => { /* Close */ });
            AddMenuItem(menu, "Close Other Tabs", "\uE711", () => { /* Close others */ });
            AddMenuItem(menu, "Close Tabs to Right", "\uE711", () => { /* Close right */ });
            
            menu.Items.Add(new MenuFlyoutSeparator());
            
            AddMenuItem(menu, "Reopen Closed Tab", "\uE7A6", () => { /* Reopen */ });
            AddMenuItem(menu, "Move to New Window", "\uE70E", () => { /* Move to window */ });
            AddMenuItem(menu, "Add to Tab Group", "\uE712", () => { /* Add to group */ });
        }
        
        return menu;
    }

    private MenuFlyout CreateBookmarkContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "Open", "\uE710", () => { });
        AddMenuItem(menu, "Open in New Tab", "\uE739", () => { });
        AddMenuItem(menu, "Open in New Window", "\uE70E", () => { });
        AddMenuItem(menu, "Open in Private Window", "\uE727", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Edit", "\uE70F", () => { });
        AddMenuItem(menu, "Delete", "\uE74D", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Add to Favorites", "\uE734", () => { });
        
        return menu;
    }

    private MenuFlyout CreateHistoryContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "Open", "\uE710", () => { });
        AddMenuItem(menu, "Open in New Tab", "\uE739", () => { });
        AddMenuItem(menu, "Open in New Window", "\uE70E", () => { });
        AddMenuItem(menu, "Open in Private Window", "\uE727", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Delete from History", "\uE74D", () => { });
        AddMenuItem(menu, "Clear All History", "\uE74D", () => { });
        
        return menu;
    }

    private MenuFlyout CreateReadingListContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "Open", "\uE710", () => { });
        AddMenuItem(menu, "Mark as Read/Unread", "\uE8A1", () => { });
        AddMenuItem(menu, "Save Offline", "\uE7BF", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Delete", "\uE74D", () => { });
        
        return menu;
    }

    private MenuFlyout CreateWebPageContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "Back", "\uE72B", () => { });
        AddMenuItem(menu, "Forward", "\uE72A", () => { });
        AddMenuItem(menu, "Reload", "\uE72C", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Bookmark Page", "\uE734", () => { });
        AddMenuItem(menu, "Add to Reading List", "\uE70C", () => { });
        AddMenuItem(menu, "Share", "\uE72D", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Find on Page", "\uE721", () => { });
        AddMenuItem(menu, "Print", "\uE748", () => { });
        AddMenuItem(menu, "Save As", "\uE7BF", () => { });
        AddMenuItem(menu, "View Source", "\uE71F", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Inspect Element", "\uE71F", () => { });
        
        return menu;
    }

    private MenuFlyout CreateLinkContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "Open Link", "\uE710", () => { });
        AddMenuItem(menu, "Open Link in New Tab", "\uE739", () => { });
        AddMenuItem(menu, "Open Link in New Window", "\uE70E", () => { });
        AddMenuItem(menu, "Open Link in Private Window", "\uE727", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Copy Link Address", "\uE70F", () => { });
        AddMenuItem(menu, "Bookmark Link", "\uE734", () => { });
        AddMenuItem(menu, "Add to Reading List", "\uE70C", () => { });
        
        return menu;
    }

    private MenuFlyout CreateImageContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "Open Image", "\uE710", () => { });
        AddMenuItem(menu, "Open Image in New Tab", "\uE739", () => { });
        AddMenuItem(menu, "Save Image As", "\uE7BF", () => { });
        AddMenuItem(menu, "Copy Image", "\uE70F", () => { });
        AddMenuItem(menu, "Copy Image Address", "\uE70F", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Search with Google Lens", "\uE721", () => { });
        
        return menu;
    }

    private MenuFlyout CreateSelectionContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "Copy", "\uE70F", () => { });
        AddMenuItem(menu, "Search for \"{selection}\"", "\uE721", () => { });
        AddMenuItem(menu, "Add to Reading List", "\uE70C", () => { });
        
        menu.Items.Add(new MenuFlyoutSeparator());
        
        AddMenuItem(menu, "Print", "\uE748", () => { });
        
        return menu;
    }

    private MenuFlyout CreateDownloadContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        if (context.Download != null)
        {
            var download = context.Download;
            
            if (download.State == Models.DownloadState.InProgress || download.State == Models.DownloadState.Paused)
            {
                AddMenuItem(menu, download.State == Models.DownloadState.InProgress ? "Pause" : "Resume", 
                    download.State == Models.DownloadState.InProgress ? "\uE769" : "\uE768", () => { });
                AddMenuItem(menu, "Cancel", "\uE711", () => { });
            }
            else if (download.State == Models.DownloadState.Completed)
            {
                AddMenuItem(menu, "Open", "\uE710", () => { });
                AddMenuItem(menu, "Show in Folder", "\uE7BF", () => { });
                AddMenuItem(menu, "Remove from List", "\uE74D", () => { });
            }
            else if (download.State == Models.DownloadState.Failed)
            {
                AddMenuItem(menu, "Retry", "\uE72C", () => { });
                AddMenuItem(menu, "Remove from List", "\uE74D", () => { });
            }
        }
        
        return menu;
    }

    private MenuFlyout CreateSidebarContextMenu(ContextMenuContext context)
    {
        var menu = new MenuFlyout();
        
        AddMenuItem(menu, "New Folder", "\uE7BF", () => { });
        AddMenuItem(menu, "Sort by Name", "\uE73C", () => { });
        AddMenuItem(menu, "Sort by Date", "\uE73C", () => { });
        
        return menu;
    }

    private void AddMenuItem(MenuFlyout menu, string text, string icon, Action action)
    {
        var item = new MenuFlyoutItem
        {
            Text = text,
            Icon = new FontIcon { Glyph = icon, FontSize = 16 }
        };
        item.Click += (s, e) => action();
        menu.Items.Add(item);
    }
}