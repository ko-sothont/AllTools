using System;
using Autodesk.Revit.UI;

namespace RebarSplitter.Utils;

public class RevitEventWrapper : IExternalEventHandler
{
    private Action _currentAction;
    private readonly ExternalEvent _externalEvent;

    public RevitEventWrapper()
    {
        // Đăng ký Event với Revit
        _externalEvent = ExternalEvent.Create(this);
    }

    // Hàm này được WPF gọi để gửi lệnh sang Revit
    public void Raise(Action action)
    {
        _currentAction = action;
        _externalEvent.Raise();
    }

    // Hàm này do Revit tự động gọi khi rảnh rỗi (An toàn 100%)
    public void Execute(UIApplication app)
    {
        try { _currentAction?.Invoke(); } catch { }
    }

    public string GetName() => "RevitEventWrapper";
}