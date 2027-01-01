# Upgrading to Tabbed Start 2.0.0.0 and moving your settings

**English** · [简体中文](README.zh-CN.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md) · [Download for Windows x64](https://github.com/Zhy54/Tabbed.Start/releases)

Already using Tabbed Start? Update the program as described below. If you use DeckZ, go to **Move from DeckZ** and keep the original profile folder as well as the exported backup.

## Upgrade from Tabbed Start Beta

Beta builds are early releases. They use your normal profile and perform real Windows actions. When you keep the same Windows account and profile, your tabs, groups and items carry over. **No import is needed.** Follow the regular update steps below and check these changes.

- **Beta 1.0 through 1.2** backups lack the full set of three key bindings, the theme library and managed shortcut files. Keep the original profile and note all three bindings, including disabled ones. An archive alone cannot recover files it never contained. Do not select a Tabbed Start folder as the original DeckZ profile.
- **Starting with Beta 1.3**, new backups include all three bindings and their disabled states, valid library themes and referenced `.lnk` files directly inside `Links`. On import, **Restore shortcuts** is off by default. Selecting it replaces all three bindings. An existing third binding now searches Tabbed Start items. To change or disable it, edit or clear that row under **Settings → Shortcuts** and choose **Apply**. **Win+S** still opens Windows Search.
- **Starting with Beta 1.5**, the launcher contains the integration identifier. Leave old `.flag` files with the old build. For Start button integration, first update Side Taskbar to 2.0.0.0 Beta 1.8 or later. In its **Settings → Desktop**, select the new top-level `Tabbed.Start.exe`, check both mouse actions and apply.

## Install a regular update and verify it

1. Save your batch edits, apply pending settings and use **Settings → Backup → Export...**. Exit from the tray. Keep the old program and a separate copy of the whole profile, normally `%LOCALAPPDATA%\Tabbed.Start`. An export leaves out backup history, profile bindings and external targets.
2. Extract the Windows x64 ZIP into an empty folder. Keep `Tabbed.Start.exe` and the adjacent `app` folder together. Avoid mixing releases. If you use a custom profile binding, check the paths below before launching.
3. Run the top-level executable. Check Home, hidden tabs, groups, icons and themes. Try an item with arguments or a working folder from both Home and search. Check all three shortcuts and the Win+X tab. If the program moved, update desktop shortcuts and sidebar paths and check **Settings → General → Start with Windows**. Exit from the tray and reopen to verify that your changes persist.

### Custom profile bindings and an empty Home tab

Only check this if `%LOCALAPPDATA%\Tabbed.Start\profile-binding.txt` exists. Back up that file and the actual profile. The first line is the absolute path to the program’s `app` folder. The second points to the profile folder containing `UserCache`. To keep the same paths, exit, rename the old installation folder for safekeeping and extract the new version into a fresh folder at the original location.

If Home looks empty after a move, exit before importing anything or overwriting your profile. A mismatch with the first line selects a separate profile. Restore the original program path and check that the second folder still contains `UserCache\userSettings.json` before reopening. There is no need to create a binding file for the default profile.

## Move from DeckZ

**Import replaces the current settings, tabs and launch items.** Export both profiles and note anything you need to add back by hand.

### Before importing

1. Save your edits in DeckZ. Note all three key bindings, including disabled ones. Export a `.slauncherbackup` from Settings → Backup, then exit DeckZ from the tray to release its hotkeys.
2. Copy the whole DeckZ profile. Keep the original in place until you finish checking the move. Look for the folder containing `UserCache`, usually `%LOCALAPPDATA%\DeckZ` or your custom location. It may also contain `Links`, `Themes`, `Backups` and `shortcuts.json`.
3. Save any pending edits in Tabbed Start, apply the settings and export a backup under **Settings → Backup → Export...**. Exit from the tray and copy the entire profile (normally `%LOCALAPPDATA%\Tabbed.Start`). If this is your first installation, skip this step.
4. Extract the new ZIP to its own empty folder. Keep the `app` folder alongside the top-level `Tabbed.Start.exe` and run that executable. If you use a custom binding, check the program path first.

### Import and verify

In Tabbed Start, choose Settings → Backup → Import... and select a trusted backup. The app backs up your saved configuration before restoring. **Leave Restore shortcuts unchecked to keep your current bindings.** Both options start unchecked.

- **DeckZ backup alone.** Restores the saved tabs, order, groups, layout, launch items, arguments, active theme and managed icons. If you enable shortcut restoration, only the recorded launcher key can be restored. The other two bindings stay as they are.
- **DeckZ backup and original profile.** Select “Include links and themes from the original DeckZ profile”, click Import and select the folder containing `UserCache`. Tabbed Start copies referenced `.lnk` files directly under `Links`, updates their paths and imports valid theme files from `Themes`. If you also restore shortcuts, it reads all three bindings using DeckZ defaults where the separate bindings file is missing. The profile may be newer than the backup.

Identical files with matching names are reused. Different files with matching names get separate copies. Choose Exit in the tray and reopen the app. Check tabs, groups, icons and actual launches, especially items with arguments, before removing any original files.

### Check local settings

- In Settings → Shortcuts, clear a field to disable it and click Apply. “Search Tabbed Start items” focuses the app search box. Press it again to replace the query or Esc to return to the previous tab. The Windows Search button and Win+S still work. Exit competing apps or change conflicting keys, then apply and check again after restarting. The Win+X binding is inactive when its page is disabled.
- Keep external programs, documents, icons and links outside the managed folder or in subfolders. A copied link retains its target, arguments and working folder. If the original folder moved or a file was missing, copy it and correct the item path in its editor. Check the link properties as well.
- With only an old backup, import saved theme JSON files individually under Settings → Layout → Edit theme → Import, then Save and apply. Keep `Backups` separately. Import individual archives as needed. History and lock markers do not transfer.
- Keep custom profile bindings separate. Once the move works, disable DeckZ startup and enable Settings → General → Start with Windows in Tabbed Start. Run one launcher at a time. Legacy desktop context commands may still point to DeckZ. You can make a shortcut to the new top-level executable.
- In Settings → General → Side Taskbar, click Open and select `Side.Taskbar.exe`. Shift-click Open to change the path. For Start button integration, upgrade to Side Taskbar 2.0.0.0 Beta 1.8 or later first. Extract Tabbed Start to a new folder, then choose the top-level `Tabbed.Start.exe` in Side Taskbar under Settings → Desktop.

### Convert existing shortcuts to direct launches

Existing items keep their launch method. While the original links are still available, press Ctrl+Shift+E, filter the list and choose Convert shortcuts to direct launches. Check the desired rows and count, convert to drafts, then review the target, arguments and Start in folder. Use Save row or Save all. Unchecked and filtered-out rows are excluded. Skipped items are listed with reasons. Test saved items before removing old links.

New ordinary program links use the target, arguments and working folder directly. Hold Shift when dropping files or select Import as shortcuts when adding files to keep copies. Links requiring special launch behavior also keep copies.

## Roll back

After a program update, exit the new version from the tray. Set the current profile aside, restore the complete pre-update profile and any binding file, then run the old version from its original location. Check login startup, desktop shortcuts and the sidebar path.

In Settings → Backup → Scheduled backups and history, select the “Before restore” entry, choose whether to restore bindings, confirm and click Restore selected. Or import your own Tabbed Start backup. Exit and reopen the app. Added themes and links remain in their folders.

To return to DeckZ, disable Tabbed Start startup and exit from the tray. Use the original DeckZ program and profile. Restore its startup and desktop entries as needed.

[Back to the Tabbed Start home page](https://github.com/Zhy54/Tabbed.Start/blob/main/README.md)
