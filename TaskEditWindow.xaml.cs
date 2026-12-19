using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using KanbanBoard.Models;

namespace KanbanBoard;

public partial class TaskEditWindow : Window
{
    private readonly TaskItem _draft;
    public TaskItem Result => _draft;

    public ObservableCollection<Participant> Participants { get; }

    public TaskEditWindow(TaskItem task, bool isNew = false)
    {
        InitializeComponent();
        _draft = task;

        if (isNew)
        {
            Title = "Новая задача";
            SaveButton.Content = "Создать";
        }

        // Копируем участников, чтобы правки в окне не влияли на карточку до сохранения.
        Participants = new ObservableCollection<Participant>(task.Participants.Select(p => p.Clone()));
        ParticipantsList.ItemsSource = Participants;

        TitleBox.Text = task.Title;
        DescriptionBox.Text = task.Description;

        foreach (TaskStatus status in Enum.GetValues<TaskStatus>())
            StatusBox.Items.Add(new ComboBoxItem { Content = status.Title(), Tag = status });
        StatusBox.SelectedItem = StatusBox.Items.Cast<ComboBoxItem>().First(i => (TaskStatus)i.Tag == task.Status);

        PriorityBox.SelectedIndex = Math.Clamp(task.Priority, 0, 2);

        Loaded += (_, _) =>
        {
            TitleBox.Focus();
            TitleBox.SelectAll();
        };
    }

    private void AddParticipant_Click(object sender, RoutedEventArgs e)
    {
        Participants.Add(new Participant { Name = "Новый участник", Percent = 0 });
    }

    private void RemoveParticipant_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is Participant p)
            Participants.Remove(p);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var title = TitleBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            MessageBox.Show(this, "Введите название задачи.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            TitleBox.Focus();
            return;
        }

        _draft.Title = title;
        _draft.Description = DescriptionBox.Text.Trim();
        _draft.Priority = PriorityBox.SelectedIndex;

        if (StatusBox.SelectedItem is ComboBoxItem statusItem && statusItem.Tag is TaskStatus status)
            _draft.Status = status;

        _draft.Participants.Clear();
        foreach (var p in Participants)
            _draft.Participants.Add(new Participant
            {
                Name = string.IsNullOrWhiteSpace(p.Name) ? "Без имени" : p.Name.Trim(),
                Percent = p.Percent
            });

        DialogResult = true;
    }
}
