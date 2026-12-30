using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

// Distances from the edges of the space between Start and the status panel, in DIP.
public class AreaPlacement
{
    public int Left, Right;
}

public partial class Config
{
    internal const int VerticalInset = 3, MaxWindowRows = 6;
    public int WindowRows;

    // The row pitch depends on the chosen icon size, never on the taskbar height.
    internal int RowHeight { get { return Math.Max(28, Size + 6); } }

    internal int HeightForRows(int rows)
    {
        return 2 * VerticalInset + (rows + 1) * RowHeight;
    }

    internal void InitializeRows()
    {
        Size = Math.Max(14, Math.Min(44, Size));
        // Before 1.6, only the total height (including the shortcut row) was stored.
        if (WindowRows == 0)
            WindowRows = (int)Math.Round((Height - 2.0 * VerticalInset) / RowHeight) - 1;
        SetWindowRows(WindowRows);
        LayoutVersion = 2;
    }

    internal void SetWindowRows(int rows)
    {
        WindowRows = Math.Max(1, Math.Min(MaxWindowRows, rows));
        Height = HeightForRows(WindowRows);
    }

    internal int RowsAfterDrag(double distanceDip)
    {
        int delta = (int)Math.Round(distanceDip / RowHeight, MidpointRounding.AwayFromZero);
        return Math.Max(1, Math.Min(MaxWindowRows, WindowRows + delta));
    }
}

partial class Bar
{
    const int MinAreaWidth = 120;
    static Action syncLayoutSettings;
    readonly Grid areas = new Grid();
    readonly Border startDivider =
        new Border { Width = 1, Background = Paint("#384152"), Margin = new Thickness(2, 6, 0, 6) };
    readonly DockPanel windowRow = new DockPanel(), shortcutRow = new DockPanel();
    readonly List<Thumb> grips = new List<Thumb>();

    static void ToggleLock()
    {
        c.Locked = !c.Locked;
        if (syncLayoutSettings != null)
            syncLayoutSettings();
        foreach (var bar in bars)
            bar.ShowGrips();
        Changed();
    }
    void ShowGrips()
    {
        // Keep the same hit-free space when locked so the icons stay exactly in place.
        var visibility = c.Locked ? Visibility.Hidden : Visibility.Visible;
        startDivider.Visibility = visibility;
        foreach (var grip in grips)
            grip.Visibility = visibility;
    }
    void FitTasks()
    {
        int columns = Math.Max(1, (int)(tasks.ActualWidth / 202));
        taskColumns = Math.Max(columns, (windows.Count + taskRows - 1) / taskRows);
        while (tasks.ColumnDefinitions.Count < taskColumns)
            tasks.ColumnDefinitions.Add(new ColumnDefinition());
        while (tasks.ColumnDefinitions.Count > taskColumns)
            tasks.ColumnDefinitions.RemoveAt(taskColumns);
        PositionTasks();
    }
    void BuildLayout(DockPanel root, ScrollViewer scroll)
    {
        var surface = new Grid();
        Content = surface;
        surface.Children.Add(root);
        root.Children.Add(areas);
        areas.RowDefinitions.Add(new RowDefinition());
        areas.RowDefinitions.Add(new RowDefinition());
        AddRow(windowRow, tasks, c.WindowsArea, T("WindowsArea"));
        AddRow(shortcutRow, scroll, c.ShortcutsArea, T("ShortcutsArea"));
        tasks.SizeChanged += delegate
        {
            FitTasks();
        };
        areas.SizeChanged += delegate
        {
            ArrangeRows();
        };
        DisplayRows(c.WindowRows);
        surface.Children.Add(HeightGrip());
        ShowGrips();
    }
    void AddRow(DockPanel row, UIElement content, AreaPlacement position, string name)
    {
        areas.Children.Add(row);
        row.Children.Add(EdgeGrip(row, position, name, true));
        row.Children.Add(EdgeGrip(row, position, name, false));
        row.Children.Add(content);
    }
    int Space
    {
        get {
            return Math.Max(0, (int)areas.ActualWidth - MinAreaWidth);
        }
    }
    static int Clamp(int n, int max)
    {
        return Math.Max(0, Math.Min(n, max));
    }
    Thickness Margins(AreaPlacement position)
    {
        // Clamp only the displayed margins on narrower monitors, never the saved ones.
        int left = Clamp(position.Left, Space);
        return new Thickness(left, 0, Clamp(position.Right, Space - left), 0);
    }
    void ArrangeRows()
    {
        int top = c.ShortcutsOnTop ? 1 : 0;
        Grid.SetRow(windowRow, top);
        Grid.SetRow(shortcutRow, 1 - top);
        areas.RowDefinitions[top].Height = new GridLength(taskRows * c.RowHeight);
        areas.RowDefinitions[1 - top].Height = new GridLength(c.RowHeight);
        windowRow.Margin = Margins(c.WindowsArea);
        shortcutRow.Margin = Margins(c.ShortcutsArea);
    }
    void DisplayRows(int rows)
    {
        taskRows = rows;
        while (tasks.RowDefinitions.Count < rows)
            tasks.RowDefinitions.Add(new RowDefinition());
        while (tasks.RowDefinitions.Count > rows)
            tasks.RowDefinitions.RemoveAt(rows);
        ArrangeRows();
        FitTasks();
        int inner = c.HeightForRows(rows) - 2 * Config.VerticalInset;
        startContent.Height = inner - 2;
        labels.Height = Math.Min(84, inner) - 2;
        FitTray(inner);
    }
    static void CommitLayout()
    {
        foreach (var bar in bars)
            bar.ArrangeRows();
        Save();
    }
    bool Cancelled(DragCompletedEventArgs e)
    {
        // WPF can lose capture on the last MouseMove when the button is already up.
        // In that case use the release point, even if Thumb missed the final DragDelta.
        return c.Locked || retiring || (e.Canceled && Mouse.LeftButton == MouseButtonState.Pressed);
    }
    Thumb Grip(string name, string tip, bool vertical)
    {
        var hit = new FrameworkElementFactory(typeof(Border));
        hit.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        var line = new FrameworkElementFactory(typeof(Border), "line");
        line.SetValue(Border.CornerRadiusProperty, new CornerRadius(1));
        if (vertical)
        {
            line.SetValue(WidthProperty, 2.0);
            line.SetValue(MaxHeightProperty, 34.0);
            line.SetValue(MarginProperty, new Thickness(0, 5, 0, 5));
            line.SetValue(Border.BackgroundProperty, Paint("#637187"));
        }
        hit.AppendChild(line);
        var template = new ControlTemplate(typeof(Thumb)) { VisualTree = hit };
        foreach (var property in new[] { IsMouseOverProperty, Thumb.IsDraggingProperty })
        {
            var trigger = new Trigger { Property = property, Value = true };
            trigger.Setters.Add(new Setter(Border.BackgroundProperty, Paint("#77DAFF"), "line"));
            template.Triggers.Add(trigger);
        }
        var grip = new Thumb { Template = template, Focusable = false, ToolTip = tip,
                               Cursor = vertical ? Cursors.SizeWE : Cursors.SizeNS };
        AutomationProperties.SetName(grip, name);
        grips.Add(grip);
        return grip;
    }
    Thumb EdgeGrip(DockPanel row, AreaPlacement position, string name, bool left)
    {
        string label = name + (left ? T("LeftEdge") : T("RightEdge"));
        var grip = Grip(label, label + "\n" + T("GripHelp"), true);
        grip.Width = 10;
        DockPanel.SetDock(grip, left ? Dock.Left : Dock.Right);
        Point startPoint = new Point();
        int l = 0, r = 0;
        bool move = false;
        grip.PreviewMouseLeftButtonDown += (o, e) =>
        {
            if (c.Locked || e.ClickCount != 2)
                return;
            e.Handled = true;
            position.Left = position.Right = 0;
            CommitLayout();
        };
        grip.DragStarted += delegate
        {
            startPoint = Mouse.GetPosition(areas);
            l = (int)row.Margin.Left;
            r = (int)row.Margin.Right;
            move = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        };
        Func<int, Thickness> adjust = dx =>
        {
            if (move)
                dx = Math.Max(-l, Math.Min(dx, r));
            return new Thickness(left || move ? Clamp(l + dx, Space - r) : l, 0,
                                 !left || move ? Clamp(r - dx, Space - l) : r, 0);
        };
        grip.DragDelta += delegate
        {
            if (!c.Locked)
                row.Margin = adjust((int)Math.Round(Mouse.GetPosition(areas).X - startPoint.X));
        };
        grip.DragCompleted += (o, e) =>
        {
            if (Cancelled(e))
            {
                ArrangeRows();
                return;
            }
            Point end = Mouse.GetPosition(areas);
            Vector delta = end - startPoint;
            if (!move && Math.Abs(delta.Y) > Math.Max(12, Math.Abs(delta.X)) &&
                (end.Y < areas.RowDefinitions[0].ActualHeight) != (Grid.GetRow(row) == 0))
                c.ShortcutsOnTop = !c.ShortcutsOnTop;
            else
            {
                var final = adjust((int)Math.Round(delta.X));
                if (final.Left == l && final.Right == r)
                {
                    ArrangeRows();
                    return;
                }
                position.Left = (int) final.Left;
                position.Right = (int) final.Right;
            }
            CommitLayout();
        };
        return grip;
    }
    Thumb HeightGrip()
    {
        var grip = Grip(T("HeightGrip"), T("ResizeHeight"), false);
        grip.VerticalAlignment = VerticalAlignment.Top;
        grip.Height = 4;
        // Use screen coordinates because the window itself moves during the drag.
        int startY = 0;
        grip.DragStarted += delegate
        {
            startY = System.Windows.Forms.Cursor.Position.Y;
        };
        Func<int> draggedRows = () => c.RowsAfterDrag((startY - System.Windows.Forms.Cursor.Position.Y) / scale);
        grip.DragDelta += delegate
        {
            if (c.Locked)
                return;
            int rows = draggedRows();
            if (rows == taskRows)
                return;
            // Preview locally without changing the saved rows or recreating any buttons.
            DisplayRows(rows);
            Place();
        };
        grip.DragCompleted += (o, e) =>
        {
            if (retiring)
                return;
            int rows = Cancelled(e) ? c.WindowRows : draggedRows();
            if (rows == c.WindowRows)
            {
                if (taskRows != rows)
                {
                    DisplayRows(rows);
                    Place();
                }
                return;
            }
            c.SetWindowRows(rows);
            foreach (var bar in bars)
            {
                bar.DisplayRows(rows);
                bar.Place();
            }
            Save();
            if (syncLayoutSettings != null)
                syncLayoutSettings();
        };
        return grip;
    }
}
