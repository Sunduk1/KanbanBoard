using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using KanbanBoard.Models;

namespace KanbanBoard.ViewModels;

public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);
}

/// <summary>Главная ViewModel доски.</summary>
public sealed class BoardViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public ObservableCollection<BoardColumn> Columns { get; } = new();

    private string _statusMessage = "Перетащите карточку в другую колонку — статус изменится, проценты участников сохранятся.";
    public string StatusMessage
    {
        get => _statusMessage;
        private set { _statusMessage = value; OnPropertyChanged(); }
    }

    public ICommand AddTaskCommand { get; }
    public ICommand DeleteTaskCommand { get; }

    public BoardViewModel()
    {
        foreach (TaskStatus status in Enum.GetValues<TaskStatus>())
            Columns.Add(new BoardColumn(status));

        AddTaskCommand = new RelayCommand(p => AddTask(p as BoardColumn ?? Columns[0]));
        DeleteTaskCommand = new RelayCommand(p => DeleteTask(p as TaskItem));

        SeedDemoData();
    }

    /// <summary>Добавляет заранее созданную задачу (например, из диалога «Новая задача») в начало колонки.</summary>
    public void AddTask(BoardColumn column, TaskItem task)
    {
        task.Status = column.Status;
        column.Tasks.Insert(0, task);
        StatusMessage = $"Задача «{task.Title}» добавлена в колонку «{column.Title}».";
    }

    public BoardColumn ColumnOf(TaskStatus status) => Columns.First(c => c.Status == status);

    public void AddTask(BoardColumn column)
    {
        var task = new TaskItem
        {
            Title = "Новая задача",
            Status = column.Status
        };
        column.Tasks.Insert(0, task);
        StatusMessage = $"Задача «{task.Title}» добавлена в колонку «{column.Title}».";
    }

    /// <summary>Сообщает в строке состояния о сохранении изменений задачи (без смены колонки).</summary>
    public void NotifyTaskUpdated(TaskItem task)
    {
        StatusMessage = $"Задача «{task.Title}» сохранена.";
    }

    public void DeleteTask(TaskItem? task)
    {
        if (task is null) return;
        var column = Columns.FirstOrDefault(c => c.Tasks.Remove(task));
        if (column is not null)
            StatusMessage = $"Задача «{task.Title}» удалена из колонки «{column.Title}».";
    }

    /// <summary>
    /// Перемещает задачу в колонку назначения. Меняется только статус задачи:
    /// участники и их проценты остаются нетронутыми.
    /// </summary>
    /// <returns>true, если задача действительно сменила колонку.</returns>
    public bool MoveTask(TaskItem task, BoardColumn targetColumn, int insertIndex = -1)
    {
        var sourceColumn = Columns.FirstOrDefault(c => c.Tasks.Contains(task));
        if (sourceColumn is null)
        {
            // Карточка могла быть только что вставлена DragDrop-обработчиком — синхронизируем статус.
            task.Status = targetColumn.Status;
            return false;
        }

        var sourceIndex = sourceColumn.Tasks.IndexOf(task);
        var sameColumn = ReferenceEquals(sourceColumn, targetColumn);

        if (sameColumn)
        {
            // Индекс вставки посчитан до извлечения карточки: если она перемещается вниз,
            // после удаления все следующие элементы сдвигаются на одну позицию вверх.
            if (insertIndex > sourceIndex)
                insertIndex--;
            else if (insertIndex < 0)
                insertIndex = targetColumn.Tasks.Count - 1; // -1 означает «в конец»

            // Карточка остаётся на том же месте — ничего не меняем.
            if (insertIndex == sourceIndex)
                return false;
        }

        var oldStatus = sourceColumn.Status;
        var oldColumnTitle = sourceColumn.Title;

        // Сохраняем снимок процентов, чтобы гарантировать их неизменность.
        var percentsBefore = task.Participants.Select(p => p.Percent).ToArray();

        sourceColumn.Tasks.Remove(task);

        if (insertIndex < 0 || insertIndex > targetColumn.Tasks.Count)
            targetColumn.Tasks.Add(task);
        else
            targetColumn.Tasks.Insert(insertIndex, task);

        task.Status = targetColumn.Status;

        // Проценты участников не должны измениться при перемещении.
        for (var i = 0; i < percentsBefore.Length; i++)
            System.Diagnostics.Debug.Assert(task.Participants[i].Percent == percentsBefore[i],
                "Проценты участников изменились при перемещении задачи!");

        if (oldStatus != targetColumn.Status)
        {
            var participants = task.Participants.Count == 0
                ? "участников нет"
                : "проценты сохранены: " + string.Join(", ", task.Participants.Select(p => $"{p.Name} {p.Percent}%"));
            StatusMessage = $"«{task.Title}»: {oldColumnTitle} → {targetColumn.Title} ({participants}).";
            return true;
        }

        StatusMessage = $"«{task.Title}» перемещена внутри колонки «{targetColumn.Title}».";
        return false;
    }

    private void SeedDemoData()
    {
        AddSeed(TaskStatus.Backlog, "Продумать архитектуру приложения",
            "Разбить систему на модули и описать взаимодействие.", 1,
            ("Анна Смирнова", 30), ("Игорь Волков", 20));

        AddSeed(TaskStatus.Backlog, "Собрать требования заказчика",
            "Интервью с ключевыми пользователями.", 0,
            ("Мария Козлова", 50));

        AddSeed(TaskStatus.Backlog, "Настроить CI/CD",
            "Сборка, тесты и автодеплой на стенд.", 1,
            ("Дмитрий Орлов", 40));

        AddSeed(TaskStatus.InProgress, "Экран Kanban-доски",
            "Колонки, карточки задач и drag-and-drop.", 2,
            ("Анна Смирнова", 70), ("Павел Егоров", 55));

        AddSeed(TaskStatus.InProgress, "API для задач",
            "CRUD-эндпоинты и смена статуса.", 2,
            ("Игорь Волков", 80), ("Мария Козлова", 25));

        AddSeed(TaskStatus.Review, "Форма редактирования задачи",
            "Проверка валидации и сохранения участников.", 1,
            ("Дмитрий Орлов", 60), ("Анна Смирнова", 40));

        AddSeed(TaskStatus.Review, "Авторизация",
            "Ревью безопасности и обработки ошибок.", 1,
            ("Павел Егоров", 90));

        AddSeed(TaskStatus.Done, "Инициализация проекта",
            "Репозиторий, линтеры, базовые зависимости.", 0,
            ("Игорь Волков", 100));

        AddSeed(TaskStatus.Done, "Дизайн-макет доски",
            "Утверждён заказчиком.", 1,
            ("Мария Козлова", 100), ("Анна Смирнова", 100));
    }

    private void AddSeed(TaskStatus status, string title, string description, int priority,
        params (string Name, int Percent)[] participants)
    {
        var task = new TaskItem
        {
            Title = title,
            Description = description,
            Status = status,
            Priority = priority,
            CreatedAt = DateTime.Today.AddDays(-Random.Shared.Next(1, 14))
        };
        foreach (var (name, percent) in participants)
            task.Participants.Add(new Participant { Name = name, Percent = percent });

        ColumnOf(status).Tasks.Add(task);
    }
}
