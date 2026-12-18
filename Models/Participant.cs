namespace KanbanBoard.Models;

/// <summary>Участник задачи и его процент загрузки (0–100).</summary>
public sealed class Participant : ObservableObject
{
    private string _name = string.Empty;
    private int _percent;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public int Percent
    {
        get => _percent;
        set
        {
            var clamped = Math.Clamp(value, 0, 100);
            if (SetProperty(ref _percent, clamped))
            {
                OnPropertyChanged(nameof(PercentText));
                OnPropertyChanged(nameof(LoadColor));
            }
        }
    }

    public string PercentText => $"{Percent}%";

    /// <summary>Цвет индикатора: зелёный — есть загрузка, жёлтый — высокая, красный — перегрузка.</summary>
    public string LoadColor => TaskStatusInfo.LoadColor(Percent);

    public string Initials
    {
        get
        {
            var parts = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            return parts.Length == 1
                ? parts[0][..1].ToUpperInvariant()
                : (parts[0][..1] + parts[1][..1]).ToUpperInvariant();
        }
    }

    public Participant Clone() => new() { Name = Name, Percent = Percent };
}
