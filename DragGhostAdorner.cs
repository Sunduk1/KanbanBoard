using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace KanbanBoard;

/// <summary>Полупрозрачная копия карточки, которая следует за курсором при перетаскивании.</summary>
internal sealed class DragGhostAdorner : Adorner
{
    private readonly VisualCollection _children;
    private readonly FrameworkElement _ghost;
    private readonly Point _grabOffset;

    public DragGhostAdorner(FrameworkElement card) : base(card)
    {
        _children = new VisualCollection(this) { CreateGhost(card) };
        _ghost = (FrameworkElement)_children[0];
        IsHitTestVisible = false;

        var mouse = Mouse.GetPosition(card);
        _grabOffset = new Point(mouse.X, mouse.Y);
    }

    private static FrameworkElement CreateGhost(FrameworkElement card)
    {
        var brush = new VisualBrush(card)
        {
            Stretch = Stretch.None,
            AlignmentX = AlignmentX.Left,
            AlignmentY = AlignmentY.Top,
            Opacity = 0.85
        };

        return new System.Windows.Shapes.Rectangle
        {
            Width = card.ActualWidth,
            Height = card.ActualHeight,
            Fill = brush,
            RadiusX = 8,
            RadiusY = 8,
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 18, ShadowDepth = 4, Opacity = 0.25, Color = Color.FromRgb(0x1E, 0x24, 0x33)
            }
        };
    }

    protected override int VisualChildrenCount => _children.Count;

    protected override Visual GetVisualChild(int index) => _children[index];

    protected override Size MeasureOverride(Size constraint)
    {
        _ghost.Measure(constraint);
        return _ghost.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _ghost.Arrange(new Rect(new Point(0, 0), _ghost.DesiredSize));
        return finalSize;
    }

    public override GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        var pos = Mouse.GetPosition(AdornedElement);
        var desired = new TranslateTransform(pos.X - _grabOffset.X, pos.Y - _grabOffset.Y);
        return new GeneralTransformGroup { Children = { base.GetDesiredTransform(transform), desired } };
    }
}
