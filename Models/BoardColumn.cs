using System.Collections.ObjectModel;

namespace KanbanBoard.Models;

/// <summary>Колонка Kanban-доски, соответствующая одному статусу.</summary>
public sealed class BoardColumn : ObservableObject
{
    public TaskStatus Status { get; }

    public string Title => Status.Title();
    public string AccentColor => Status.AccentColor();
    public ObservableCollection<TaskItem> Tasks { get; } = new();

    public BoardColumn(TaskStatus status)
    {
        Status = status;
        Tasks.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(Count));
            OnPropertyChanged(nameof(IsEmpty));
        };
    }

    public int Count => Tasks.Count;
    public bool IsEmpty => Tasks.Count == 0;

    private bool _isDropTarget;
    /// <summary>Колонка — текущая цель перетаскивания (для подсветки рамки).</summary>
    public bool IsDropTarget
    {
        get => _isDropTarget;
        set => SetProperty(ref _isDropTarget, value);
    }
}
