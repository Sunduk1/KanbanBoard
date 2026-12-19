using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using KanbanBoard.Models;
using KanbanBoard.ViewModels;

namespace KanbanBoard;

public partial class MainWindow : Window
{
    private const string DragFormat = "KanbanBoard.TaskItem";
    private readonly BoardViewModel _vm = new();

    private Point _dragStartPoint;
    private TaskItem? _dragCandidate;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    // ---------- Создание задачи ----------

    private void NewTask_Click(object sender, RoutedEventArgs e)
    {
        var draft = new TaskItem { Status = _vm.Columns[0].Status };
        var editor = new TaskEditWindow(draft, isNew: true) { Owner = this };
        if (editor.ShowDialog() != true) return;

        _vm.AddTask(_vm.ColumnOf(editor.Result.Status), editor.Result);
        _dragCandidate = null;
    }

    // ---------- Начало перетаскивания ----------

    private void Card_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not TaskItem task) return;
        if (e.ClickCount == 2)
        {
            _dragCandidate = null;
            OpenEditor(task);
            e.Handled = true;
            return;
        }
        _dragCandidate = task;
        _dragStartPoint = e.GetPosition(this);
    }

    private void Card_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragCandidate is null || e.LeftButton != MouseButtonState.Pressed) return;

        var pos = e.GetPosition(this);
        if (Math.Abs(pos.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(pos.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        if (sender is not FrameworkElement card) { _dragCandidate = null; return; }

        var task = _dragCandidate;
        _dragCandidate = null;
        task.IsDragging = true;

        // «Призрак» карточки, который следует за курсором.
        var adornerLayer = AdornerLayer.GetAdornerLayer(card);
        DragGhostAdorner? ghost = null;
        if (adornerLayer is not null)
        {
            ghost = new DragGhostAdorner(card);
            adornerLayer.Add(ghost);
        }

        var data = new DataObject(DragFormat, task);
        try
        {
            DragDrop.DoDragDrop(card, data, DragDropEffects.Move);
        }
        finally
        {
            if (ghost is not null && adornerLayer is not null)
                adornerLayer.Remove(ghost);
            task.IsDragging = false;
            ClearDropIndicator();
        }
    }

    private void Card_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _dragCandidate = null;
    }

    // ---------- Колонки как цели drop ----------

    private static BoardColumn? ColumnFromSender(object sender)
        => (sender as FrameworkElement)?.Tag as BoardColumn;

    private void Column_DragOver(object sender, DragEventArgs e)
    {
        var column = ColumnFromSender(sender);
        if (column is null) return;

        if (!e.Data.GetDataPresent(DragFormat))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        e.Effects = DragDropEffects.Move;
        e.Handled = true;

        var task = e.Data.GetData(DragFormat) as TaskItem;
        var dropPoint = e.GetPosition((IInputElement)sender);
        var index = ComputeInsertIndex((FrameworkElement)sender, column, dropPoint.Y);
        ShowDropIndicator(column, task, index);
    }

    private void Column_DragLeave(object sender, DragEventArgs e)
    {
        // DragLeave срабатывает и при переходе на дочерний элемент — игнорируем такие случаи.
        if (sender is FrameworkElement fe)
        {
            var pos = e.GetPosition(fe);
            if (pos.X >= 0 && pos.Y >= 0 && pos.X <= fe.ActualWidth && pos.Y <= fe.ActualHeight) return;
        }
        ClearDropIndicator();
    }

    private void Column_Drop(object sender, DragEventArgs e)
    {
        ClearDropIndicator();

        var targetColumn = ColumnFromSender(sender);
        if (targetColumn is null || e.Data.GetData(DragFormat) is not TaskItem task) return;

        var dropPoint = e.GetPosition((IInputElement)sender);
        var insertIndex = ComputeInsertIndex((FrameworkElement)sender, targetColumn, dropPoint.Y);
        _vm.MoveTask(task, targetColumn, insertIndex);
        e.Handled = true;
    }

    /// <summary>Вычисляет, на какой индекс вставить карточку в зависимости от позиции курсора.</summary>
    private static int ComputeInsertIndex(FrameworkElement columnElement, BoardColumn column, double y)
    {
        // Карточки, чей центр находится ниже курсора, сдвигаются вниз — вставляем перед первой из них.
        for (var i = 0; i < column.Tasks.Count; i++)
        {
            var task = column.Tasks[i];
            var container = FindVisualChild<Border>(columnElement,
                b => b.Name == "Card" && ReferenceEquals(b.DataContext, task));
            if (container is null) continue;

            var centerY = container.TranslatePoint(new Point(0, container.ActualHeight / 2), columnElement).Y;
            if (y < centerY) return i;
        }
        return column.Tasks.Count;
    }

    private static T? FindVisualChild<T>(DependencyObject parent, Func<T, bool> predicate) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed && predicate(typed)) return typed;
            var found = FindVisualChild(child, predicate);
            if (found is not null) return found;
        }
        return null;
    }

    /// <summary>Подсвечивает колонку-цель и показывает полоску места вставки.</summary>
    private void ShowDropIndicator(BoardColumn targetColumn, TaskItem? draggedTask, int insertIndex)
    {
        foreach (var c in _vm.Columns)
            c.IsDropTarget = ReferenceEquals(c, targetColumn);

        for (var i = 0; i < targetColumn.Tasks.Count; i++)
        {
            var t = targetColumn.Tasks[i];
            // Своя же карточка не должна показывать индикатор «перед собой».
            t.IsInsertBefore = ReferenceEquals(t, draggedTask) ? false : i == insertIndex;
        }
    }

    private void ClearDropIndicator()
    {
        foreach (var c in _vm.Columns)
        {
            c.IsDropTarget = false;
            foreach (var t in c.Tasks)
                t.IsInsertBefore = false;
        }
    }

    // ---------- Контекстное меню ----------

    private void Card_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not TaskItem task) return;

        var menu = new ContextMenu();

        var edit = new MenuItem { Header = "Редактировать…" };
        edit.Click += (_, _) => OpenEditor(task);
        menu.Items.Add(edit);

        var moveMenu = new MenuItem { Header = "Переместить в" };
        foreach (var column in _vm.Columns)
        {
            if (column.Status == task.Status) continue;
            var item = new MenuItem { Header = column.Title };
            var target = column;
            item.Click += (_, _) => _vm.MoveTask(task, target);
            moveMenu.Items.Add(item);
        }
        moveMenu.IsEnabled = moveMenu.Items.Count > 0;
        menu.Items.Add(moveMenu);

        menu.Items.Add(new Separator());

        var delete = new MenuItem { Header = "Удалить" };
        delete.Click += (_, _) => _vm.DeleteTask(task);
        menu.Items.Add(delete);

        menu.PlacementTarget = fe;
        menu.IsOpen = true;
        e.Handled = true;
    }

    // ---------- Редактирование ----------

    private void OpenEditor(TaskItem task)
    {
        var editor = new TaskEditWindow(task.Clone()) { Owner = this };
        if (editor.ShowDialog() != true) return;

        task.Title = editor.Result.Title;
        task.Description = editor.Result.Description;
        task.Priority = editor.Result.Priority;

        task.Participants.Clear();
        foreach (var p in editor.Result.Participants)
            task.Participants.Add(p);

        // Если статус изменили в редакторе — переносим карточку в соответствующую колонку.
        var currentColumn = _vm.Columns.FirstOrDefault(c => c.Tasks.Contains(task));
        var statusColumn = _vm.ColumnOf(editor.Result.Status);
        if (currentColumn is not null && !ReferenceEquals(currentColumn, statusColumn))
            _vm.MoveTask(task, statusColumn, 0);
        else
            _vm.NotifyTaskUpdated(task);
    }
}
