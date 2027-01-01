using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Security.Cryptography.Certificates;
using Windows.UI;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace DeckZ.Controls.GridViewItems
{
    public sealed partial class GridViewTileGroup : UserControl
    {
        public GridViewTileGroup()
        {
            this.InitializeComponent();

            // Set the unique id to some guid
            this.UniqueId = System.Guid.NewGuid().ToString();

            // For some reason, StackPanel needs a background for events to work properly
            GroupPanel.Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));

            // Subscribe to the event to notify us when new items are added/removed to the GridViewTileGroup
            Items = new ObservableCollection<GridViewTile>();
            Items.CollectionChanged += Items_CollectionChanged;
            Loaded += (_, _) => UpdatePreview();
            Unloaded += (_, _) =>
            {
                ItemsPreviewGrid.Children.Clear();
                for (int i = 0; i < Items.Count && i < 4; i++) Items[i].ParkIcon();
            };
        }

        // Declare properties that this control will have

        /// <summary>
        /// A unique GUID to identify each item in the ItemsGridView
        /// </summary>
        public string UniqueId
        {
            get => (string)GetValue(UniqueIdProperty);
            set => SetValue(UniqueIdProperty, value);
        }

        private static readonly DependencyProperty UniqueIdProperty = DependencyProperty.Register(
            nameof(UniqueId),
            typeof(string),
            typeof(GridViewTileGroup),
            new PropertyMetadata(default(string)));


        /// <summary>
        /// Size of the control
        /// </summary>
        public double Size
        {
            get => (double)GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        private static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            nameof(Size),
            typeof(double),
            typeof(GridViewTileGroup),
            new PropertyMetadata(default(double), new PropertyChangedCallback(OnSizeChanged)));

        private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((GridViewTileGroup)d).RefreshAppearance();

        private TabViewOptions listAppearance;
        private double listWidth;

        internal void SetListAppearance(TabViewOptions view, double width)
        {
            if (listAppearance == view && listWidth == width) return;
            if (listAppearance == null && view == null) return;
            if (listAppearance != null && view == null)
            {
                TileAppearance.RestoreGrid(GroupPanel, ItemsPreviewGrid, TileText);
                ItemsPreviewGrid.HorizontalAlignment = HorizontalAlignment.Center;
                ItemsPreviewGrid.VerticalAlignment = VerticalAlignment.Center;
            }
            listAppearance = view;
            listWidth = width;
            RefreshAppearance();
        }

        internal void RefreshAppearance()
        {
            if (listAppearance != null)
            {
                TileText.Text = ItemCaption.Inline(DisplayText);
                TileAppearance.ApplyList(ControlBorder, GroupPanel, ItemsPreviewGrid, TileText, listAppearance, listWidth);
                foreach (Image image in ItemsPreviewGrid.Children) image.Margin = new Thickness(0);
                return;
            }

            if (Size <= 0) return;
            double scale = Math.Sqrt(Size);
            TileAppearance.Apply(ControlBorder, TileText, scale, DisplayText);
            ItemsPreviewGrid.Margin = new Thickness(0, scale * 2.5, 0, 0);
            foreach (Image image in ItemsPreviewGrid.Children)
            {
                image.Margin = new Thickness(scale * 2.5);
                image.Stretch = Stretch.Uniform;
            }
        }

        /// <summary>
        /// Text that is displayed below the ItemsPreviewGridView
        /// </summary>
        public string DisplayText
        {
            get => (string)GetValue(DisplayTextProperty);
            set => SetValue(DisplayTextProperty, value);
        }

        private static readonly DependencyProperty DisplayTextProperty = DependencyProperty.Register(
            nameof(DisplayText),
            typeof(string),
            typeof(GridViewTileGroup),
            new PropertyMetadata(default(string), new PropertyChangedCallback(OnDisplayTextChanged)));

        private static void OnDisplayTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            GridViewTileGroup gridViewTileGroup = d as GridViewTileGroup;
            string newDisplayText = e.NewValue as string;

            if (newDisplayText != null)
            {
                // Update textblock
                gridViewTileGroup.TileText.Text = ItemCaption.Display(newDisplayText, gridViewTileGroup.listAppearance == null && TileAppearance.Icons.Lines == 2);

                // Update tooltip
                ToolTipService.SetToolTip(gridViewTileGroup.GroupPanel, newDisplayText);
            }
        }

        /// <summary>
        /// List of GridViewTile objects in this GridViewTileGroup 
        /// </summary>
        /// Name the property "Items" for parity with GridView.Items and ListView.Items
        public ObservableCollection<GridViewTile> Items
        {
            get => (ObservableCollection<GridViewTile>)GetValue(ItemsProperty);
            set => SetValue(ItemsProperty, value);
        }

        private static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
            nameof(Items),
            typeof(ObservableCollection<GridViewTile>),
            typeof(GridViewTileGroup),
            new PropertyMetadata(null));

        private void Items_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            UpdatePreview();
        }

        // Methods

        /// <summary>
        /// Updates the preview of items shown in the GridViewTileGroup
        /// </summary>
        public void UpdatePreview()
        {
            if (!IsLoaded) return;
            ItemsPreviewGrid.Children.Clear();

            // Create new image objects to display the first 4 items in the items collection
            for (int i = 0; i < Items.Count; i++)
            {
                if (i >= 4)
                {
                    break;
                }

                double ControlSize = Math.Sqrt(Size);
                Image image = new Image();
                _ = Items[i].EnsureIconAsync();
                image.Source = Items[i].ImageSource;
                image.Margin = new Thickness(listAppearance == null ? ControlSize * 2.5 : 0);
                image.Stretch = Stretch.Uniform;
                image.HorizontalAlignment = HorizontalAlignment.Center;
                image.VerticalAlignment = VerticalAlignment.Center;
                image.SetValue(Grid.RowProperty, Math.Floor((double)i / 2));
                image.SetValue(Grid.ColumnProperty, i % 2);
                ItemsPreviewGrid.Children.Add(image);
            }
        }

        /// <summary>
        /// Highlights the control by drawing a border around it
        /// </summary>
        public void HighlightControl()
        {
            ControlBorder.BorderBrush = Application.Current.Resources["AccentFillColorDefaultBrush"] as SolidColorBrush;
        }

        /// <summary>
        /// Unhighlights the control by removing the border around it
        /// </summary>
        public void UnhighlightControl()
        {
            ControlBorder.BorderBrush = null;
        }

        /// <summary>
        /// Show the flyout to indicate that a item can be added to this group
        /// </summary>
        public void ShowAddItemIndicator()
        {
            AddItemIndicator.Text = LocalizationManager.GetString("Group_AddItemIndicator");
            MenuFlyout flyoutBase = (MenuFlyout)FlyoutBase.GetAttachedFlyout(GridViewTileGroupControl);
            flyoutBase.ShowAt(GridViewTileGroupControl);
            HighlightControl();
        }

        /// <summary>
        /// Hide the flyout that indicates that a item can be added to this group
        /// </summary>
        public void HideAddItemIndicator()
        {
            MenuFlyout flyoutBase = (MenuFlyout)FlyoutBase.GetAttachedFlyout(GridViewTileGroupControl);
            flyoutBase.Hide();
            UnhighlightControl();
        }

        // Event Handlers
        internal void CloseForEdit() { if (ItemsGridView.Items.Count>0) GroupDialog.Hide(); }
        private async void GroupPanel_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
            => await OpenDialogAsync(null, CancellationToken.None);

        // Opens the group dialog via the same flow as a manual tap. When
        // reveal is provided (search locate), the exact child instance is scrolled
        // into view and highlighted once the dialog layout settles.
        internal Task OpenForLocateAsync(GridViewTile reveal, CancellationToken token)
            => OpenDialogAsync(reveal, token);

        private GridViewTile locateHighlightedTile;

        private async Task OpenDialogAsync(GridViewTile reveal, CancellationToken token)
        {
            ItemsGridView.CanReorderItems = ItemsGridView.CanDragItems = App.MainWindow.CanMoveItems;
            GroupDialogTitleTextBox.IsReadOnly = App.MainWindow.Editing;
            GroupNameLabel.Text = LocalizationManager.GetString("Group_NameLabel");
            GroupDialog.CloseButtonText = LocalizationManager.GetString("ButtonClose");
            // Show the ContentDialog to display the items in this Group
            ItemsGridView.Items.Clear();
            foreach (GridViewTile gridViewTile in Items)
            {
                gridViewTile.EnsureVisual();
                gridViewTile.SetListAppearance(null, 0);
                if (gridViewTile.Size == UserSettingsClass.GridScale) gridViewTile.RefreshAppearance();
                else gridViewTile.Size = UserSettingsClass.GridScale;
                ItemsGridView.Items.Add(gridViewTile);
            }

            ItemsGridView.Items.VectorChanged += ItemsGridViewItems_VectorChanged;

            // When the dialog is closed, do 3 things:
            // 1. Unsubscribe from the necessary events
            // 2. Clear the items in the ItemsGridView, so that when GridViewTiles from this control are added to a new GridViewTileGroup control to add more GridViewTiles (see MainWindow.xaml.cs),
            // there won't be a case where a GridViewTile has 2 parents
            // 3. Unselect this control in the ItemsGridView in MainWindow
            // Named methods (not lambdas) so they can be unsubscribed below - this dialog can be
            // opened many times over the group's lifetime, and re-subscribing anonymous lambdas each
            // time would leak a Closing handler and, worse, a permanent App.MainWindow.SizeChanged
            // subscription that keeps this GridViewTileGroup alive for the rest of the app's lifetime.
            GroupDialog.Closing -= GroupDialog_Closing;
            GroupDialog.Closing += GroupDialog_Closing;

            // Configure the title of the GroupDialog
            GroupDialogTitleTextBox.Text = DisplayText;
            GroupDialogTitleTextBox.TextChanged += GroupDialogTitleTextBox_TextChanged;

            // Configure the size of the GroupDialog
            GroupDialogContent.Width = App.MainWindow.Width * 0.8;
            GroupDialogContent.Height = App.MainWindow.Height * 0.6;
            App.MainWindow.SizeChanged -= MainWindow_SizeChanged;
            App.MainWindow.SizeChanged += MainWindow_SizeChanged;

            // Search-locate reveal after the dialog opens. The wait is scoped to
            // THIS open and aborted in finally, so a late layout callback can
            // never survive into a later manual open of the same group.
            LayoutWaiter revealWait = null;
            TypedEventHandler<ContentDialog, ContentDialogOpenedEventArgs> onOpened = null;
            if (reveal != null)
            {
                onOpened = (_, _) => revealWait = RevealLocateChild(reveal, token);
                GroupDialog.Opened += onOpened;
            }

            // A stale locate (newer request or window close) hides a dialog it opened.
            CancellationTokenRegistration cancellation = default;
            if (token.CanBeCanceled)
                cancellation = token.Register(() =>
                {
                    try { GroupDialog.Hide(); } catch { /* teardown race */ }
                });

            try
            {
                await GroupDialog.ShowAsync();
            }
            finally
            {
                cancellation.Dispose();
                // Remove the LayoutUpdated subscription immediately, even when
                // the child container was never realized before close.
                revealWait?.Abort(token.IsCancellationRequested ? GateState.Cancelled : GateState.Invalid);
                if (onOpened != null) GroupDialog.Opened -= onOpened;
                if (locateHighlightedTile != null)
                {
                    locateHighlightedTile.UnhighlightControl();
                    locateHighlightedTile = null;
                }
            }
            UnhighlightControl();
        }

        // Event-driven reveal inside the group dialog: no fixed delay. The
        // returned waiter owns the LayoutUpdated subscription for this open.
        private LayoutWaiter RevealLocateChild(GridViewTile tile, CancellationToken token)
        {
            if (token.IsCancellationRequested || !Items.Contains(tile)) return null;
            ItemsGridView.UpdateLayout();
            ItemsGridView.ScrollIntoView(tile);
            tile.HighlightControl();
            locateHighlightedTile = tile;

            var waiter = new LayoutWaiter(
                subscribe: h => ItemsGridView.LayoutUpdated += h,
                unsubscribe: h => ItemsGridView.LayoutUpdated -= h,
                ready: () => ItemsGridView.ContainerFromItem(tile) is GridViewItem,
                invalid: () => !Items.Contains(tile),
                cancelled: () => token.IsCancellationRequested,
                onReady: () =>
                {
                    if (ItemsGridView.ContainerFromItem(tile) is GridViewItem container)
                        container.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });
                    tile.HighlightControl();
                });
            _ = waiter.StartAsync();
            ItemsGridView.UpdateLayout();
            // Re-assert after the dispatcher pass only while THIS open is still
            // waiting; after close/ready the old queued action must do nothing.
            DispatcherQueue.TryEnqueue(() =>
            {
                if (waiter.Finished || token.IsCancellationRequested || !Items.Contains(tile)) return;
                ItemsGridView.ScrollIntoView(tile);
            });
            return waiter;
        }

        private void MainWindow_SizeChanged(object sender, WindowSizeChangedEventArgs e)
        {
            GroupDialogContent.Width = App.MainWindow.Width * 0.8;
            GroupDialogContent.Height = App.MainWindow.Height * 0.6;
        }

        private void GroupDialog_Closing(ContentDialog sender, ContentDialogClosingEventArgs args)
        {
            GroupDialogTitleTextBox.TextChanged -= GroupDialogTitleTextBox_TextChanged;
            ItemsGridView.Items.VectorChanged -= ItemsGridViewItems_VectorChanged;
            App.MainWindow.SizeChanged -= MainWindow_SizeChanged;

            ItemsGridView.Items.Clear();

            // Unselect this item
            GridView parentGridView = this.Parent as GridView;
            if (parentGridView != null)
            {
                parentGridView.SelectedItem = null;
            }

            // Persist any rename (GroupDialogTitleTextBox_TextChanged) or item reorder
            // (ItemsGridViewItems_VectorChanged) made while this dialog was open
            App.MainWindow.SaveAllTabs();
        }

        // Only fires when the GroupDialog is open
        private void GroupDialogTitleTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            DisplayText = GroupDialogTitleTextBox.Text;
        }

        // Only fires when the GroupDialog is open
        private void ItemsGridViewItems_VectorChanged(Windows.Foundation.Collections.IObservableVector<object> sender, Windows.Foundation.Collections.IVectorChangedEventArgs @event)
        {
            // Update the ItemsProperty based on the items in the ItemsGridView
            Items.Clear();
            foreach (GridViewTile gridViewTile in ItemsGridView.Items)
            {
                Items.Add(gridViewTile);
            }
        }

        private void ItemsGridView_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
        {
            // Unhighlight all controls, just in case
            foreach (UserControl gridViewItem in ItemsGridView.Items)
            {
                if (gridViewItem is GridViewTile)
                {
                    GridViewTile gridViewTile = gridViewItem as GridViewTile;
                    gridViewTile.UnhighlightControl();
                }
            }
        }

        private void GroupPanel_RightTapped(object sender, Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs e)
        {
            MenuDissolve.IsEnabled = MenuRemoveOption.IsEnabled = App.MainWindow.CanMoveItems;
            MenuDissolve.Text = LocalizationManager.GetString("Group_Dissolve");
            MenuRemoveOption.Text = LocalizationManager.GetString("Group_Delete");
            e.Handled = true;
            MenuFlyout flyoutBase = (MenuFlyout)FlyoutBase.GetAttachedFlyout(GroupPanel);
            flyoutBase.ShowAt(GroupPanel, e.GetPosition(GroupPanel));
        }

        private async void MenuDissolve_Click(object sender, RoutedEventArgs e) =>
            await App.MainWindow.ChangeGroupAsync(this, delete: false);

        private async void MenuRemoveOption_Click(object sender, RoutedEventArgs e) =>
            await App.MainWindow.ChangeGroupAsync(this, delete: true);
    }
}


