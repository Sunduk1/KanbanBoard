namespace KanbanBoard.Models;

/// <summary>Статусы задачи. Порядок совпадает с порядком колонок на доске.</summary>
public enum TaskStatus
{
    Backlog = 0,
    InProgress = 1,
    Review = 2,
    Done = 3
}

public static class TaskStatusInfo
{
    public static string Title(this TaskStatus status) => status switch
    {
        TaskStatus.Backlog => "Бэклог",
        TaskStatus.InProgress => "В работе",
        TaskStatus.Review => "На проверке",
        TaskStatus.Done => "Готово",
        _ => status.ToString()
    };

    public static string AccentColor(this TaskStatus status) => status switch
    {
        TaskStatus.Backlog => "#8A94A6",
        TaskStatus.InProgress => "#4F6EF7",
        TaskStatus.Review => "#E8A23D",
        TaskStatus.Done => "#2FA36B",
        _ => "#8A94A6"
    };

    /// <summary>Цвет для индикатора загрузки участника.</summary>
    public static string LoadColor(int percent) => percent switch
    {
        >= 100 => "#E05252",
        >= 70 => "#E8A23D",
        > 0 => "#2FA36B",
        _ => "#C3CAD8"
    };
}
