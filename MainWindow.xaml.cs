using System.Windows;
using KanbanBoard.ViewModels;

namespace KanbanBoard;

/// <summary>День 18: только отображение доски — колонки и задачи в них.</summary>
public partial class MainWindow : Window
{
    private readonly BoardViewModel _vm = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
    }
}
