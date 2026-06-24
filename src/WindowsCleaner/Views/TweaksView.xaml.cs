using System.Windows;
using System.Windows.Controls;

namespace WindowsCleaner.Views;

public partial class TweaksView : UserControl
{
    public TweaksView() => InitializeComponent();

    public static readonly DependencyProperty HeadingProperty =
        DependencyProperty.Register(nameof(Heading), typeof(string), typeof(TweaksView),
            new PropertyMetadata("", (d, e) => ((TweaksView)d).HeadingText.Text = (string)e.NewValue));

    public string Heading
    {
        get => (string)GetValue(HeadingProperty);
        set => SetValue(HeadingProperty, value);
    }

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(TweaksView),
            new PropertyMetadata("", (d, e) => ((TweaksView)d).SubText.Text = (string)e.NewValue));

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }
}
