<img src="images/Tabbed.Start.png" width="64" alt="">

# Tabbed Start

**English** · [简体中文](README.zh-CN.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md) · [Download for Windows x64](https://github.com/Zhy54/Tabbed.Start/releases)

Tabbed Start is a Windows launcher for apps, files, folders and websites. Keep everyday tools on Home, put project folders under Work and save articles for Reading. Search across all your tabs to open an item or find where you put it.

![Home in icon grid view with a Travel kit group and colored tabs for Work, Reading and Games](images/home-en-US.png)

## Add your first items

Extract the entire Windows x64 ZIP to a local drive. Run the top-level `Tabbed.Start.exe` and keep the `app` folder next to it. Use the tray icon to open the launcher again. To start it when you sign in, turn on **Settings → General → Start with Windows**.

Drag several items from the desktop or File Explorer at once, or use the three buttons at the bottom left to add a file, folder or URL. Right-click an item to change its name, icon, description or arguments.

- For ordinary program shortcuts (`.lnk`), Tabbed Start reads the target, arguments and working folder and launches the program directly. Once you’ve checked that it opens correctly, you can move the desktop shortcut.
- To keep a copy of the shortcut, hold **Shift** while dropping it or select **Import as shortcuts** when adding files. Tabbed Start also tries to keep a copy when a link needs special handling. Keep the target app or file in place.

## Search across tabs and find the original

Press **Ctrl+F** and type `trip` to find the checklist in a group on Home, the budget under Work and the guide under Reading. Search includes hidden tabs.

![Trip checklist, budget and guide with the tab and group shown beside each result](images/search-en-US.png)

Click **Trip checklist** or select it and press **Enter** to open it. Click **Home** on the right to open Travel kit and highlight the checklist instead. Press **Esc** to return to your previous tab.

Search ignores case and checks names, descriptions, URLs, paths, arguments, groups and tab names. Separate terms with spaces to require all of them, or try a regular expression such as `/^trip/` to match text starting with “trip”.

## Organize tabs and groups

- **Tabs.** Click **+** to add a tab, drag to reorder tabs or right-click a regular tab and choose **Set as home**. Under **Settings → Tabs and home**, choose a scrolling row or multiple rows. Give tabs distinct colors and icons.
- **Hide and restore.** **Close** hides a tab and keeps its contents and position. Bring it back from **Directory**. If Directory is hidden too, open **Settings → Tabs and home → Show and restore tabs**.
- **Groups.** Drag items together in the icon grid or list. Right-click a group and choose **Ungroup** to put its items back in place, in order. **Delete group** shows the name and item count before removing the group and its entries. Files on disk stay intact.
- **Totals.** The bottom bar counts all tabs, including hidden tabs and an existing Win+X tab. Travel kit counts as one group and three links.

## Choose a layout and launch behavior

Under **Settings → Tab views**, choose **Icon grid**, **List** or **Free placement**. The list fits columns to the window. Adjust column width, font, text size, icon size and alignment. Free placement remembers where you drop items and groups, even after switching views.

Resize the window to snap to full rows and columns. Save up to five sizes at the bottom or lock the current size. Enter `1.25` or `125%` at the bottom right to zoom. Under **Layout**, customize the account name and picture, edit themes and export them to share.

Under **Advanced**, choose whether to hide the window after launching an item and which account, Windows settings, search and power controls to show. Enable per-tab settings to vary the view and launch behavior by tab. You can also override launch behavior for an individual item.

## Edit several items together

Press **Ctrl+Shift+E** or open batch editing from **Settings → Editing**. Filter items to update paths, icons, arguments and descriptions. To change existing links, choose **Convert shortcuts to direct launches**, select the rows and check the target and working folder in each draft. Skipped items come with an explanation.

Undo, redo or revert draft edits. **Save row** saves one item. **Ctrl+S saves all drafts, including changes hidden by the current filter.**

## Keep Windows tools on the Win+X tab

Enable the tab in **Settings → Win+X**. Move Terminal, Device Manager and Task Scheduler into a convenient order. Edit or remove entries and add your own. **Restore default items and order** keeps your additions at the end.

![Three columns of Windows tools, including standard and administrator terminals](images/winx-en-US.png)

## Open the launcher with a shortcut or the Start button

Use **Settings → Shortcuts** to assign separate keys for the launcher, the Win+X tab and item search. Pick a preset or type a combination, then choose **Apply**. Leave a row blank to disable it. All three are off in this example. Closing the Win+X tab also releases its shortcut.

![Three independent shortcuts with their current states and suggested combinations](images/keys-en-US.png)

The search shortcut puts the cursor in the search box so you can type immediately. The Windows search button and **Win+S** still open Windows Search.

With [Side Taskbar](https://github.com/Zhy54/Side.Taskbar) 2.0.0.0 Beta 1.8 or later, you can open Home with a left-click on its Start button and Win+X with a right-click. In Side Taskbar, go to **Settings → Desktop**, select the top-level `Tabbed.Start.exe`, assign both actions and apply. If the Win+X tab is off, right-clicking still opens the Windows menu. To launch the sidebar from Tabbed Start, choose **Settings → General → Side Taskbar → Open**. Shift-click **Open** to change the path.

## Exit and back up your setup

Right-click the tray icon to open Tabbed Start, go to settings or exit. **Exit** at the top of the power menu closes the launcher and discards unapplied settings and unsaved edits. If you chose **Don’t remind me again**, turn **Remind me before exiting** back on in **Settings → General** and apply. Below the divider, lock, sign out, sleep, hibernate, shut down and restart act on Windows itself.

Under **Settings → Backup**, schedule backups, lock important versions or export a `.slauncherbackup` file. Back up first because importing replaces the current configuration. When moving to another PC, bring the target programs and files separately.

## Project history and license

Zhy54 maintains Tabbed Start as the successor to DeckZ.

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → [DeckZ](https://github.com/Zhy54/DeckZ) → **Tabbed Start**

[MIT license](LICENSE) · [Third-party notices](NOTICE.txt)

[Upgrade and migrate from DeckZ, Tabbed Start Beta or an earlier release →](https://github.com/Zhy54/Tabbed.Start/blob/update/migration/README.md)
