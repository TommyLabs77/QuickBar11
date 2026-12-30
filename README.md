# QuickBar 11 – Bring Back the Classic Windows 10 Taskbar Experience

Miss the Windows 10 taskbar? QuickBar 11 is a free, open-source alternative for users who prefer the flexibility and functionality of the classic Windows 10 taskbar over the redesigned Windows 11 taskbar.

Enjoy multiple rows of open windows, a dedicated Quick Launch toolbar, compact shortcut icons, customizable layout, and convenient system tray controls.

[Latest release](https://github.com/TommyLabs77/QuickBar11/releases/latest) · [Norsk](README-NO.md) · [Changelog](CHANGELOG.md) · [MIT license](LICENSE)

![Three rows of sample windows above a single shortcut row in QuickBar 11](docs/images/taskbar.png)

QuickBar 11 gives open windows **one to six rows** and keeps shortcuts in a single row at the bottom by default. It temporarily hides the Windows taskbar and restores it when you exit.

## Get started

Requires **Windows 11 x64** (build 22000 or later), Windows Explorer and the .NET Framework included with Windows 11. Run one copy at a time with standard user permissions.

| Download | How to use it |
| --- | --- |
| [QuickBar11-Setup.exe](https://github.com/TommyLabs77/QuickBar11/releases/latest/download/QuickBar11-Setup.exe) | Install for your Windows account. Choose English or Norwegian in the installer. |
| [QuickBar11-Portable.exe](https://github.com/TommyLabs77/QuickBar11/releases/latest/download/QuickBar11-Portable.exe) | Save the portable executable in a permanent location and run it directly. |
| [SHA256SUMS.txt](https://github.com/TommyLabs77/QuickBar11/releases/latest/download/SHA256SUMS.txt) | Compare the checksum for your filename with the entry for the same release. |

**The installer and portable executable are unsigned.** Windows SmartScreen may display a warning. Download from this repository's Releases page. Calculate the installer checksum in the download folder with `Get-FileHash .\QuickBar11-Setup.exe -Algorithm SHA256` in PowerShell.

Right-click Start or an empty part of the bar to open **QuickBar 11 settings** or exit. **Automatic** uses Norwegian Bokmål on Norwegian Windows, including Nynorsk, and English elsewhere. Select **Norsk** or **English** and click **Save** to override it. The installer language is independent of this setting.

## Windows and shortcuts

- Click the active window's button to minimize it. Click again to restore it. This also works for PowerShell running as administrator while QuickBar runs with standard permissions. Right-click for more window commands.
- Drag a window button over another to change their order. Drag down into an empty row to start using it. The order survives activation, minimization and settings changes while the windows and QuickBar stay open. Each window has its own button, even if two titles match.
- Rows normally fill from left to right. Buttons narrow when all rows fill up.
- Right-click a window button to open its menu. **Open file location** selects the program in Explorer. **Close window** closes only that window. Click the program name to activate it. **Shift + right-click** also offers activate, minimize, maximize and restore.
- **Window menu theme** follows the Windows system theme by default. Choose **Light** or **Dark** to override it. Some protected apps restrict access to their executable, which can disable **Open file location**.
- Drag programs, files, folders or shortcuts from Explorer onto the shortcut row. Drag icons to reorder them and use the mouse wheel to scroll. Right-click an icon to open its target location or remove the shortcut. Removal sends the managed shortcut to the Recycle Bin and leaves its target intact.
- Choose **Open shortcuts folder** to manage `.lnk`, `.url` and `.appref-ms` files in Explorer. Changes appear automatically.
- QuickBar shows active notification icons directly, including icons Windows normally puts in overflow. As icons come and go or the bar changes height, the small icons rearrange into compact rows. There is no overflow arrow or setting to turn on.
- Drag a tray icon onto another to swap positions, or drop it into an empty cell. QuickBar remembers the order after a restart.
- Click, double-click or right-click an app icon to use the app's own actions. Sound and network open Windows quick settings. Right-click for their individual menus. Bluetooth and QuickBar settings remain available beside the icons.
- The clock shows the time, weekday and date. The bell at the far right opens notifications. Right-click the bell for notification settings.
- Adjust icon size, height, background color and opacity. You can also enable progress indicators and startup at sign-in.

![Light window menu](docs/images/window-menu-en.png) ![English shortcut menu with file location, removal and taskbar controls](docs/images/shortcuts.png)

QuickBar keeps a separate button for each open window regardless of the Windows button combining preference. Three separate browser windows have three buttons. Tabs inside one browser window share a button.

## Multiple displays

QuickBar follows Windows taskbar settings automatically while running. Earlier QuickBar display choices no longer override Windows.

- When Windows shows the taskbar only on the main display, QuickBar brings all window buttons there, including windows minimized on other displays.
- With taskbars on all displays, QuickBar follows the Windows button placement setting. Buttons appear on all displays, on the main display plus the window's display, or only on the window's display.

[See multi-display test coverage](docs/testing-1.7.1.md).

## Adjust and lock the layout

Select **Unlock taskbar**. Drag the top edge up to add window rows or down to remove them. You can also set **Window rows** in settings. The default is two. QuickBar remembers the count and converts older saved heights to the nearest whole-row layout.

Dragging changes the row count while keeping button height, text and icon size constant. The shortcut row stays in place and Start stays centered. Choosing larger icons in settings can increase the row height to fit them.

Drag either vertical handle to adjust the corresponding edge. Hold **Shift** while dragging to move a narrowed area horizontally. Drag a handle into the other area to swap the window and shortcut areas. Double-click to restore full width.

**Lock taskbar** hides the handles and the divider beside Start. It prevents changes to size and position. You can still reorder window buttons and edit shortcuts. QuickBar saves the layout and lock state automatically.

![English language, appearance, layout and startup settings](docs/images/settings.png)

## Update, uninstall and recover

Exit QuickBar before updating. Run the new installer or replace the portable executable. Both editions share these locations, including after a language change.

| Location | Contents |
| --- | --- |
| `C:\QuickBar11-Snarveier` | Shortcut files. The original folder name is preserved in both languages. |
| `%LOCALAPPDATA%\QuickBar11\settings.xml` | Language, layout, shortcut order and preferences for your account. |
| `%LOCALAPPDATA%\QuickBar11\QuickBarRestore.exe` | Recovery helper extracted at startup. |

Back up the shortcut folder and settings file together. The shortcuts still need their original targets. The portable edition also writes these files. **Start at sign-in** uses the current user's Windows Run key.

To uninstall, exit QuickBar and remove it from **Settings → Apps → Installed apps**. For portable use, turn off **Start at sign-in**, exit and delete the executable. Settings and shortcuts remain available for a later installation.

While running, QuickBar requests left alignment for the Windows taskbar. The recovery helper restores the previous setting and shows the Windows taskbar if QuickBar closes unexpectedly. Avoid ending both processes at once. If the taskbar remains hidden, start QuickBar again and choose **Exit QuickBar 11**.

## Known limitations

- The bar stays at the bottom. Displays share a layout with margins limited to the space available. Mixed DPI, multiple monitors and exclusive full-screen games have limited testing.
- Tray integration depends on Explorer and the Windows build. Apps that do not register their icons again when QuickBar starts may need to be restarted. An elevated or protected app may block clicks. Run QuickBar as a standard user. Windows auto-hide can affect taskbar positioning.
- Progress indicators require a visible progress bar exposed through Windows UI Automation. QuickBar samples one window every three seconds. You can disable this feature.
- Explorer cannot drop files into an elevated QuickBar process. The shortcut folder must be writable by your account. Only add shortcuts you trust.
- Windows dialogs, application titles and filenames follow their own language settings.

## Build and verify

Use 64-bit Windows PowerShell on Windows 11 with the .NET Framework compiler and [Inno Setup 6](https://jrsoftware.org/isinfo.php) including the Norwegian translation. Version 6.7.3 was used for this release. From the repository root run

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Verify.ps1
powershell -NoProfile -STA -ExecutionPolicy Bypass -File .\tests\Windows.ps1
```

The build writes both executables and SHA-256 checksums to `dist`. Pass `-PortableOnly` to skip the installer or `-InnoCompiler` with the path to `ISCC.exe`. The checks cover languages, settings, display routing, button order and checksums. The last command briefly creates test windows and checks menu actions using a temporary shortcuts folder.

For an interactive tray test, run `powershell -NoProfile -STA -ExecutionPolicy Bypass -File .\tests\Tray.ps1` with QuickBar running under the same account and privilege level. Leave the mouse idle. The test creates temporary icons, clicks them and restores the pointer. [See v1.8.0 test results](docs/testing-1.8.0.md).

To contribute a translation, copy [Languages/en.txt](Languages/en.txt), preserve the keys and escaped line breaks, and register the language in [Localization.cs](Localization.cs), the settings selector in [QuickBar.cs](QuickBar.cs) and [setup.iss](setup.iss). The build embeds language files in the portable executable.

## License

QuickBar 11 is written by **TommyLabs77** and distributed under the [MIT License](LICENSE). The installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php) by Jordan Russell and Martijn Laan. Inno Setup and Windows components retain their respective licenses.
