# Changelog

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
