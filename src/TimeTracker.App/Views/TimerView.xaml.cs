using System.Windows.Controls;
using System.Windows.Input;
using TimeTracker.App.ViewModels;

namespace TimeTracker.App.Views;

public partial class TimerView : UserControl
{
    public TimerView() => InitializeComponent();

    // Space toggles start/pause/resume; Esc stops. Ignored while typing a note.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (NotesBox.IsKeyboardFocusWithin) { base.OnPreviewKeyDown(e); return; }
        if (DataContext is not TimerViewModel vm) { base.OnPreviewKeyDown(e); return; }

        if (e.Key == Key.Space)
        {
            if (vm.PrimaryCommand.CanExecute(null)) vm.PrimaryCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (vm.StopCommand.CanExecute(null)) vm.StopCommand.Execute(null);
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }
}
