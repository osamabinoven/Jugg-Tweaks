using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace JuggTweaks.Core;

public class NotifyIconService : IDisposable
{
    private NotifyIcon? _icon;
    private readonly System.Windows.Window _target;

    public NotifyIconService(System.Windows.Window target)
    {
        _target = target;
    }

    public void Show()
    {
        _icon = new NotifyIcon
        {
            Text = "Jugg Tweaks",
            Visible = true
        };

        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream("JuggTweaks.Assets.Images.Logo.png");
        if (stream != null)
        {
            using var bmp = new Bitmap(stream);
            var hIcon = bmp.GetHicon();
            _icon.Icon = Icon.FromHandle(hIcon);
        }
        else
        {
            _icon.Icon = SystemIcons.Application;
        }

        _icon.DoubleClick += (_, _) => RestoreWindow();

        var menu = new ContextMenuStrip();
        menu.Items.Add("Show", null, (_, _) => RestoreWindow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Close", null, (_, _) =>
        {
            _icon.Visible = false;
            System.Windows.Application.Current.Shutdown();
        });
        _icon.ContextMenuStrip = menu;

        _target.StateChanged += (_, _) =>
        {
            if (_target.WindowState == System.Windows.WindowState.Minimized)
                _target.Hide();
        };
    }

    private void RestoreWindow()
    {
        _target.Show();
        _target.WindowState = System.Windows.WindowState.Normal;
        _target.Activate();
    }

    public void Dispose()
    {
        if (_icon != null)
        {
            _icon.Visible = false;
            _icon.Dispose();
            _icon = null;
        }
    }
}
