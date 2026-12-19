using System.Collections.ObjectModel;

namespace KanbanBoard.Models;

/// <summary>Задача на Kanban-доске.</summary>
public sealed class TaskItem : ObservableObject
{
    private string _title = string.Empty;
    private string _description = string.Empty;
    private TaskStatus _status;
    private DateTime _createdAt = DateTime.Now;
    private int _priority = 1; // 0 — низкий, 1 — средний, 2 — высокий

    public Guid Id { get; init; } = Guid.NewGuid();

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Description
    {
        get => _description;
        set
        {
            if (SetProperty(ref _description, value))
                OnPropertyChanged(nameof(HasDescription));
        }
    }

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public TaskStatus Status
    {
        get => _status;
        set
        {
            if (SetProperty(ref _status, value))
            {
                OnPropertyChanged(nameof(StatusTitle));
                OnPropertyChanged(nameof(StatusColor));
            }
        }
    }

    public string StatusTitle => Status.Title();
    public string StatusColor => Status.AccentColor();

    public int Priority
    {
        get => _priority;
        set
        {
            if (SetProperty(ref _priority, Math.Clamp(value, 0, 2)))
            {
                OnPropertyChanged(nameof(PriorityText));
                OnPropertyChanged(nameof(PriorityColor));
            }
        }
    }

    public string PriorityText => Priority switch
    {
        2 => "Высокий",
        1 => "Средний",
        _ => "Низкий"
    };

    public string PriorityColor => Priority switch
    {
        2 => "#E05252",
        1 => "#E8A23D",
        _ => "#8A94A6"
    };

    public DateTime CreatedAt
    {
        get => _createdAt;
        set
        {
            if (SetProperty(ref _createdAt, value))
                OnPropertyChanged(nameof(CreatedText));
        }
    }

    public string CreatedText => CreatedAt.ToString("dd.MM.yyyy");

    /// <summary>Участники и их проценты. Проценты привязаны к задаче и не зависят от колонки.</summary>
    public ObservableCollection<Participant> Participants { get; } = new();

    public bool HasParticipants => Participants.Count > 0;

    private bool _isDragging;
    /// <summary>Флаг для визуального приглушения карточки-источника во время перетаскивания.</summary>
    public bool IsDragging
    {
        get => _isDragging;
        set => SetProperty(ref _isDragging, value);
    }

    private bool _isInsertBefore;
    /// <summary>Показывает индикатор вставки над этой карточкой (цель перетаскивания).</summary>
    public bool IsInsertBefore
    {
        get => _isInsertBefore;
        set => SetProperty(ref _isInsertBefore, value);
    }

    public TaskItem()
    {
        Participants.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasParticipants));
    }

    /// <summary>Глубокая копия задачи (включая участников с их процентами).</summary>
    public TaskItem Clone()
    {
        var copy = new TaskItem
        {
            Id = Id,
            Title = Title,
            Description = Description,
            Status = Status,
            CreatedAt = CreatedAt,
            Priority = Priority
        };
        foreach (var p in Participants)
            copy.Participants.Add(p.Clone());
        return copy;
    }
}
