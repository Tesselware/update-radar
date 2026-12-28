using System.Drawing;
using Forms = System.Windows.Forms;

namespace Tesselware.UpdateRadar;

public sealed class TrayNotificationService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;

    public TrayNotificationService()
    {
        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Information,
            Text = "Tesselware Update Radar",
            Visible = true
        };
    }

    public bool Enabled { get; set; } = true;

    public void Show(string title, string message)
    {
        if (!Enabled) return;
        _notifyIcon.BalloonTipTitle = title;
        _notifyIcon.BalloonTipText = message;
        _notifyIcon.BalloonTipIcon = Forms.ToolTipIcon.Info;
        _notifyIcon.ShowBalloonTip(4500);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
