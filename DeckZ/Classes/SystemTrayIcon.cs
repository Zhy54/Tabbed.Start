using System;
using System.Drawing;
using System.Threading;
using Forms = System.Windows.Forms;
using System.Runtime.InteropServices;

namespace DeckZ.Classes
{
    /// <summary>
    /// Simple system tray icon helper using Win32 API
    /// </summary>
    public class SystemTrayIcon : IDisposable
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool Shell_NotifyIcon(NotifyIconAction dwMessage, ref NOTIFYICONDATA lpData);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll")]
        private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        private const int GWL_WNDPROC = -4;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONUP = 0x0205;
        private const uint WM_USER = 0x0400;
        private const uint WM_TRAYICON = WM_USER + 1;
        private const uint WM_COMMAND = 0x0111;

        // Menu IDs
        private const uint MENU_OPEN = 1000;
        private const uint MENU_SETTINGS = 1001;
        private const uint MENU_EXIT = 1002;

        private bool menuOpen;

        private NOTIFYICONDATA _iconData;
        private IntPtr _windowHandle;
        private Action _onLeftClick;
        private Action _onOpenMenu;
        private Action _onSettingsMenu;
        private Action _onExitMenu;
        private IntPtr _oldWndProc;
        private WndProcDelegate _newWndProc;

        // Delegate for window procedure
        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        public SystemTrayIcon(IntPtr windowHandle, string iconPath, string tooltip)
        {
            _windowHandle = windowHandle;

            _iconData = new NOTIFYICONDATA();
            _iconData.cbSize = Marshal.SizeOf(_iconData);
            _iconData.hWnd = windowHandle;
            _iconData.uID = 1;
            _iconData.uFlags = NotifyIconFlags.NIF_ICON | NotifyIconFlags.NIF_MESSAGE | NotifyIconFlags.NIF_TIP;
            _iconData.uCallbackMessage = WM_TRAYICON;

            // Load icon
            _iconData.hIcon = LoadIcon(iconPath);

            // Set tooltip
            _iconData.szTip = tooltip;

            // Subclass the window to receive tray icon messages
            _newWndProc = new WndProcDelegate(WndProc);
            _oldWndProc = SetWindowLongPtr(windowHandle, GWL_WNDPROC, Marshal.GetFunctionPointerForDelegate(_newWndProc));

            // Add tray icon
            Shell_NotifyIcon(NotifyIconAction.NIM_ADD, ref _iconData);
        }

        private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == WM_TRAYICON)
            {
                switch ((int)lParam)
                {
                    case WM_LBUTTONUP:
                        _onLeftClick?.Invoke();
                        break;
                    case WM_RBUTTONUP:
                        ShowContextMenu();
                        break;
                }
            }
            else if (msg == WM_COMMAND)
            {
                RunMenuCommand((uint)(wParam.ToInt64() & 0xFFFF));
            }

            // Call the original window procedure
            return CallWindowProc(_oldWndProc, hWnd, msg, wParam, lParam);
        }

        private void ShowContextMenu()
        {
            if (menuOpen || disposed) return;
            var ui = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            var click = Forms.Cursor.Position;
            var labels = new[] { LocalizationManager.GetString("PagesOpen"),
                LocalizationManager.GetString("SettingsTitle"), LocalizationManager.GetString("TrayMenuExit") };
            // Give the dropdown its own Forms message loop for dismissal and keyboard
            // navigation, even while the WinUI launcher is hidden in the tray.
            var thread = new Thread(() =>
            {
                uint command = 0;
                try { command = TrackMenu(click, labels); }
                catch (Exception e) { System.Diagnostics.Debug.WriteLine(e); }
                finally
                {
                    ui.TryEnqueue(() =>
                    {
                        menuOpen = false;
                        if (!disposed) RunMenuCommand(command);
                    });
                }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            menuOpen = true;
        }

        private static uint TrackMenu(Point click, string[] labels)
        {
            // Keep the transient owner above Explorer's overflow panel without
            // bringing the launcher forward or adding another taskbar button.
            using var owner = new Forms.Form
            {
                FormBorderStyle = Forms.FormBorderStyle.None, ShowInTaskbar = false,
                StartPosition = Forms.FormStartPosition.Manual, Location = click,
                Size = new Size(1, 1), Opacity = 0, TopMost = true
            };
            using var font = new Font("Microsoft YaHei UI", 12, FontStyle.Regular, GraphicsUnit.Point);
            using var menu = new Forms.ContextMenuStrip { Font = font };
            uint command = 0;
            void Add(string label, uint id)
            {
                var item = menu.Items.Add(label, null, (_, _) => command = id);
                item.Font = font;
                item.Padding = new Forms.Padding(3, 3, 4, 3);
            }
            Add(labels[0], MENU_OPEN);
            Add(labels[1], MENU_SETTINGS);
            menu.Items.Add(new Forms.ToolStripSeparator());
            Add(labels[2], MENU_EXIT);
            var bounds = Forms.Screen.FromPoint(click).Bounds;
            void Position()
            {
                if (menu.IsDisposed || !menu.Visible) return;
                int x = click.X + menu.Width <= bounds.Right ? click.X : click.X - menu.Width;
                int y = click.Y + menu.Height <= bounds.Bottom ? click.Y : click.Y - menu.Height;
                menu.Location = new Point(Math.Max(bounds.Left, Math.Min(x, bounds.Right - menu.Width)),
                    Math.Max(bounds.Top, Math.Min(y, bounds.Bottom - menu.Height)));
            }
            menu.Opened += (_, _) => { Position(); menu.BeginInvoke((Action)Position); };
            menu.Closed += (_, _) => owner.BeginInvoke((Action)owner.Close);
            owner.Shown += (_, _) => { SetForegroundWindow(owner.Handle); menu.Show(click); };
            Forms.Application.Run(owner);
            return command;
        }

        private void RunMenuCommand(uint command)
        {
            switch (command)
            {
                case MENU_OPEN: _onOpenMenu?.Invoke(); break;
                case MENU_SETTINGS: _onSettingsMenu?.Invoke(); break;
                case MENU_EXIT: _onExitMenu?.Invoke(); break;
            }
        }

        private IntPtr LoadIcon(string iconPath)
        {
            try
            {
                if (System.IO.File.Exists(iconPath))
                {
                    return LoadImage(IntPtr.Zero, iconPath, 1, 0, 0, 0x00000010);
                }
            }
            catch { }

            // Return default application icon if file not found
            return LoadIcon(IntPtr.Zero, new IntPtr(32512)); // IDI_APPLICATION
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr LoadImage(IntPtr hinst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

        /// <summary>
        /// Update the tray icon's tooltip text (e.g. after the display language changes)
        /// </summary>
        public void UpdateTooltip(string tooltip)
        {
            _iconData.szTip = tooltip;
            Shell_NotifyIcon(NotifyIconAction.NIM_MODIFY, ref _iconData);
        }

        public void SetOnLeftClick(Action action)
        {
            _onLeftClick = action;
        }

        public void SetOnOpenMenu(Action action)
        {
            _onOpenMenu = action;
        }

        public void SetOnSettingsMenu(Action action)
        {
            _onSettingsMenu = action;
        }

        public void SetOnExitMenu(Action action)
        {
            _onExitMenu = action;
        }

        private bool disposed;
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // Restore original window procedure
            if (_oldWndProc != IntPtr.Zero && _windowHandle != IntPtr.Zero)
            {
                SetWindowLongPtr(_windowHandle, GWL_WNDPROC, _oldWndProc);
            }

            Shell_NotifyIcon(NotifyIconAction.NIM_DELETE, ref _iconData);

            if (_iconData.hIcon != IntPtr.Zero)
            {
                DestroyIcon(_iconData.hIcon);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private enum NotifyIconAction
        {
            NIM_ADD = 0x00000000,
            NIM_MODIFY = 0x00000001,
            NIM_DELETE = 0x00000002,
        }

        [Flags]
        private enum NotifyIconFlags
        {
            NIF_MESSAGE = 0x00000001,
            NIF_ICON = 0x00000002,
            NIF_TIP = 0x00000004,
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NOTIFYICONDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public int uID;
            public NotifyIconFlags uFlags;
            public uint uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szTip;
        }
    }
}
