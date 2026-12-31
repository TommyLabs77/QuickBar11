# Changelog

## 1.8.6 — 2026-12-31

- Keep focus on the current window while clicking its task button so repeated clicks can minimize and restore it reliably.
- Update task titles, tooltips and active states when Windows reports a change, including when switching tabs in Brave.
- Send Winamp's own quit command to the player window when closing it from the task menu.

## 1.8.5 — 2026-12-30

- Drag tray icons onto each other to swap positions or drop them into an empty cell. QuickBar remembers the order across restarts.
- Show a single dark blue Bluetooth icon with a white symbol. Refresh the network, volume and settings icons.
- Improve startup icon detection for Windows Security and NVIDIA Settings. Match the clock weight to the date and remove the tray divider.

## 1.8.0 — 2026-12-30

- Show active notification icons directly in QuickBar. Compact rows adjust to icon count and bar height on each display.
- Route clicks, double-clicks and context menus to their original applications. Use Windows controls for quick settings and system menus.
- Keep the time, weekday and date together, with notifications at the far right.
- Remove the temporary Windows taskbar reveal, overflow arrow and optional native tray cutout. Restore the Windows taskbar on exit.

## 1.7.5 — 2026-12-30

- Right-click a shortcut to rename it without changing its target or position.
- Hovering and renaming show the shortcut name without the folder path, description or recognized file extensions such as .exe.

## 1.7.4 — 2026-12-30

- Explicitly disable hover tooltips for all shortcut icons, including shortcuts with descriptions.

## 1.7.3 — 2026-12-30

- Removed hover tooltips from shortcut icons. Screen readers can still identify each shortcut.

## 1.7.2 — 2026-12-30

- Keep the normal arrow pointer while dragging window buttons, including between rows.

## 1.7.1 — 2026-12-30

- QuickBar now follows Windows taskbar display settings automatically. Removed the display selector and retired saved overrides. A single taskbar shows all windows.
- Fixed a filter that hid independently minimizable windows owned by another visible window. QuickBar keeps one button per window even when Windows combines buttons.
- Removed **Pin to taskbar** from the window menu. Existing shortcuts and drag-and-drop remain available.
- Verified three same-title windows from one process on the installed bar. See [test results and remaining physical display checks](docs/testing-1.7.1.md).

## 1.7.0 — 2026-12-30

- Follow Windows taskbar and window-button settings or choose the main display, all displays or selected displays. A single QuickBar always includes windows from every display.
- Keep windows on excluded displays reachable. Fall back to the main display when all selected displays disconnect.
- Detect more top-level windows, including main windows with a hidden owner, untitled application windows and minimized windows. Each window has its own button, even when titles match.
- Drag buttons left, right or between rows, including empty rows, while the layout is locked or unlocked. The order lasts for the QuickBar session while the windows remain open.
- Right-click a window to pin its app to the shortcut row, open its file location or close that window. Shift + right-click includes the other window commands. The compact menu follows Windows or a light or dark preference.
- Updated English and Norwegian settings, guides and tests. See the [VM results and outstanding multi-display checks](docs/testing-1.7.0.md).

## 1.6.1 — 2026-12-30

- Minimize and restore PowerShell windows running as administrator while QuickBar runs with standard permissions.
- Use the window active at the time of the click when switching quickly between tasks.

## 1.6.0 — 2026-12-30

- Drag the unlocked top edge to add or remove whole window rows. Choose one to six rows, with two by default.
- Keep window buttons, text and icons compact as the bar grows. Windows fill each row from left to right.
- Keep shortcuts on one row and Start vertically centered during resizing.
- Save the row count across restarts and convert previous height settings to the closest row count.
- Added a row selector in English and Norwegian. Locking the taskbar disables both resizing controls.

## 1.5.0 — 2026-12-30

First public release of QuickBar 11 under the MIT license.

The portable download is now named `QuickBar11-Portable.exe`. The installer remains `QuickBar11-Setup.exe`. Both files retain their original 1.5.0 checksums.

- Added English and Norwegian menus, settings, tooltips, messages and installer text.
- Added Automatic, Norsk and English to settings. Automatic follows the Windows display language and defaults to English outside Norwegian locales.
- Preserved shortcut folders, shortcut order and saved layout when changing language or upgrading.
- Embedded separate UTF-8 language resources in the portable executable.
- Added bilingual documentation, automated checks and SHA-256 checksums.

## 1.4.1

- Hid the divider next to Start when the taskbar is locked.

## 1.4.0

- Added resizing, horizontal positioning, row swapping and persistent layout locking.
- Kept shortcut editing available while locked.

## 1.3.x

- Added a managed shortcuts folder, migration, folder monitoring and file location commands.

## 1.2.x

- Improved Start menu detection, toggling and restoration of the Windows alignment setting.
