using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace DeckZ
{
    /// <summary>
    /// Drag and drop functionality partial class for MainWindow
    /// </summary>
    public sealed partial class MainWindow
    {
        // List to track items to remove after drag-drop operations
   List<UserControl> GridViewItemsToRemove = new List<UserControl>();

        /// <summary>
        /// Method that tries to show the DragDropInterface, if the data dragged in is valid
        /// </summary>
        /// <param name="e">The DragEventArgs from the event handler</param>
        public void TryShowDragDropInterface(DragEventArgs e)
        {
    if (CanMoveItems && (e.DataView.Contains("FileDrop") || e.DataView.Contains(StandardDataFormats.StorageItems) || e.DataView.Contains(StandardDataFormats.WebLink)))
            {
           // User is dragging files/folders/websites into DeckZ
          DragDropInterface.Visibility = Visibility.Visible;
    }
            else
            {
                DragDropInterface.Visibility = Visibility.Collapsed;
          }
        }

        // Item reordering drag-drop events
        
        private void ItemsGridView_DragItemsStarting(object sender, DragItemsStartingEventArgs e)
  {
       if (!CanMoveItems) { e.Cancel = true; return; }
       if (e.Items[0] is GridViewTile)
            {
          e.Data.Properties.Add("DraggedControl", (e.Items[0] as GridViewTile));
    }
            else if (e.Items[0] is GridViewTileGroup)
  {
         e.Data.Properties.Add("DraggedControl", (e.Items[0] as GridViewTileGroup));
  }
        }

        // GridViewTile drag events - for creating groups
        
        private void GridViewTile_DragEnter(object sender, DragEventArgs e)
        {
            if (showingBoard) return;
 if (e.Data != null && e.Data.Properties["DraggedControl"] != null && e.Data.Properties["DraggedControl"] is GridViewTile)
 {
       GridViewTile DraggedTile = e.Data.Properties["DraggedControl"] as GridViewTile;
      GridViewTile DraggedOverTile = sender as GridViewTile;

                if (DraggedTile.UniqueId != DraggedOverTile.UniqueId)
         {
   // Show some indication that a group can be formed
           DraggedOverTile.ShowCreateGroupIndicator();
          }
    }
        }

        private void GridViewTile_DragLeave(object sender, DragEventArgs e)
        {
            if (showingBoard) return;
            if (e.Data != null && e.Data.Properties["DraggedControl"] != null && e.Data.Properties["DraggedControl"] is GridViewTile)
        {
      GridViewTile DraggedTile = e.Data.Properties["DraggedControl"] as GridViewTile;
        GridViewTile DraggedOverTile = sender as GridViewTile;

       if (DraggedTile.UniqueId != DraggedOverTile.UniqueId)
       {
 // Hide the create group indicator
         DraggedOverTile.HideCreateGroupIndicator();
                }
            }
        }

        private void GridViewTile_Drop(object sender, DragEventArgs e)
        {
            if (showingBoard) return;
     if (!CanMoveItems) return;
     if (e.Data != null && e.Data.Properties["DraggedControl"] != null && e.Data.Properties["DraggedControl"] is GridViewTile)
     {
  GridViewTile DroppedOnTile = sender as GridViewTile;
       GridViewTile DraggedTile = e.Data.Properties["DraggedControl"] as GridViewTile;
     DroppedOnTile.HideCreateGroupIndicator();
      DraggedTile.UnhighlightControl();

  if (DroppedOnTile.UniqueId == DraggedTile.UniqueId)
    {
           return;
          }

                // Create a new group when a GridViewTile is dropped over a GridViewTile
                GridViewTileGroup newGridViewTileGroup = new GridViewTileGroup();
      newGridViewTileGroup.Size = UserSettingsClass.GridScale;
  newGridViewTileGroup.DisplayText = LocalizationManager.GetString("Group_DefaultName");
        newGridViewTileGroup.DragEnter += GridViewTileGroup_DragEnter;
  newGridViewTileGroup.DragLeave += GridViewTileGroup_DragLeave;
         newGridViewTileGroup.Drop += GridViewTileGroup_Drop;

                // Add GridViewTiles
     DraggedTile.AssociateGroup(newGridViewTileGroup);
       DroppedOnTile.AssociateGroup(newGridViewTileGroup);
    newGridViewTileGroup.Items.Add(DraggedTile);
       newGridViewTileGroup.Items.Add(DroppedOnTile);

                // Add the GridViewTileGroup
       int index = ItemsGridView.Items.IndexOf(DroppedOnTile);
              ItemsGridView.Items.Insert(index, newGridViewTileGroup);

       // Mark the old GridViewTile objects for deletion
       GridViewItemsToRemove.Add(DroppedOnTile);
                GridViewItemsToRemove.Add(DraggedTile);
            }
        }

        // GridViewTileGroup drag events - for adding to existing groups
        
        private void GridViewTileGroup_DragEnter(object sender, DragEventArgs e)
        {
            if (showingBoard) return;
  if (e.Data != null && e.Data.Properties["DraggedControl"] != null && e.Data.Properties["DraggedControl"] is GridViewTile)
     {
      GridViewTileGroup DraggedOverTileGroup = sender as GridViewTileGroup;

     // Show some indication that a item can be added to the group
         DraggedOverTileGroup.ShowAddItemIndicator();
            }
        }

        private void GridViewTileGroup_DragLeave(object sender, DragEventArgs e)
        {
            if (showingBoard) return;
     if (e.Data != null && e.Data.Properties["DraggedControl"] != null && e.Data.Properties["DraggedControl"] is GridViewTile)
         {
GridViewTileGroup DraggedOverTileGroup = sender as GridViewTileGroup;

      // Show some indication that a item can be added to the group
    DraggedOverTileGroup.HideAddItemIndicator();
            }
     }

        private void GridViewTileGroup_Drop(object sender, DragEventArgs e)
   {
            if (showingBoard) return;
     if (!CanMoveItems) return;
     if (e.Data != null && e.Data.Properties["DraggedControl"] != null && e.Data.Properties["DraggedControl"] is GridViewTile)
            {
              GridViewTileGroup existingGridViewTileGroup = sender as GridViewTileGroup;
              GridViewTile DraggedTile = e.Data.Properties["DraggedControl"] as GridViewTile;
    DraggedTile.UnhighlightControl();

      // Add the DraggedTile to the existingGridViewTileGroup
          existingGridViewTileGroup.HideAddItemIndicator();
      DraggedTile.AssociateGroup(existingGridViewTileGroup);
        existingGridViewTileGroup.Items.Add(DraggedTile);

  // Mark objects for deletion
          GridViewItemsToRemove.Add(DraggedTile);
         }
  }

     private void ItemsGridView_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args)
   {
   FinishTransfer();
   // Remove the old GridView items if applicable
    foreach (UserControl control in GridViewItemsToRemove)
            {
   ItemsGridView.Items.Remove(control);
            }
     GridViewItemsToRemove.Clear();

      // Unhighlight all controls, just in case
         foreach (UserControl gridViewItem in ItemsGridView.Items)
            {
      if (gridViewItem is GridViewTile)
              {
         GridViewTile gridViewTile = gridViewItem as GridViewTile;
  gridViewTile.UnhighlightControl();
          }
     else if (gridViewItem is GridViewTileGroup)
     {
             GridViewTileGroup gridViewTileGroup = gridViewItem as GridViewTileGroup;
          gridViewTileGroup.UnhighlightControl();
     }
}

            // Save items - covers both plain reordering and group creation/merging via drag-drop
            SaveAllTabs();
      }

        // External drag-drop events (files/folders/websites from outside)
    
    private void DragDropParent_DragEnter(object sender, DragEventArgs e)
    {
    TryShowDragDropInterface(e);
        }

        private void DragDropParent_DragOver(object sender, DragEventArgs e)
        {
  TryShowDragDropInterface(e);
 }

        private void DragDropParent_DragLeave(object sender, DragEventArgs e)
      {
   DragDropInterface.Visibility = Visibility.Collapsed;
        }

        private static bool KeepDroppedLinks =>
            System.Windows.Forms.Control.ModifierKeys.HasFlag(System.Windows.Forms.Keys.Shift);

        private void DragDropInterface_DragEnter(object sender, DragEventArgs e) => DragDropInterface_DragOver(sender,e);

        private void DragDropInterface_DragOver(object sender, DragEventArgs e)
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            if (e.DragUIOverride == null) return;
            e.DragUIOverride.Caption = LocalizationManager.GetString(
                e.DataView.Contains("FileDrop") ? (KeepDroppedLinks ? "LinkKeep" : "LinkDrag") : "DragDrop_AddToDeckZ");
            e.DragUIOverride.IsContentVisible = true;
        }

        private async void DragDropInterface_Drop(object sender, DragEventArgs e)
        {
            DragDropInterface.Visibility = Visibility.Collapsed;
            if (!CanMoveItems) return;
            var page = CurrentPage;
            var deferral = e.GetDeferral();
            bool keep = KeepDroppedLinks;
            e.AcceptedOperation = DataPackageOperation.Copy;
            try
            {
                var view = e.DataView;
                if (view.Contains(StandardDataFormats.WebLink))
                {
                    string url = (await view.GetWebLinkAsync()).ToString();
                    if (page != CurrentPage || !CanMoveItems) return;
                    Recent.Clear();
                    AddGridViewTile(url, "", url, IconHelpers.GetWebsiteIcon(url));
                    SaveAllTabs();
                    return;
                }
                var paths = await DropPaths(view);
                if (page != CurrentPage || !CanMoveItems) return;
                if (paths.Length == 0) throw new InvalidOperationException(LocalizationManager.GetString("LinkDropError"));
                await ImportFilesAsync(paths.Select(path => new FileImport(path, System.IO.Path.GetFileName(path), "", null)), keep);
            }
            catch (Exception ex) { Notice(LocalizationManager.GetString("LinkDropError"), ex.Message); }
            finally { deferral.Complete(); }
        }
    }
}
