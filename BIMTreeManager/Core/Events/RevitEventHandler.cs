using Autodesk.Revit.UI;
using System;

namespace BIMTreeManager.Core.Events
{
    public class RevitEventHandler : IExternalEventHandler
    {
        private Action<UIApplication> _currentAction;
        private readonly ExternalEvent _externalEvent;

        public RevitEventHandler()
        {
            // Đăng ký Event với Revit ngay khi khởi tạo
            _externalEvent = ExternalEvent.Create(this);
        }

        public void Execute(UIApplication app)
        {
            try
            {
                // Thực thi hành động được truyền vào
                _currentAction?.Invoke(app);
            }
            catch (Exception ex)
            {
                // TODO: Tích hợp Serilog (NFR-6) tại đây
                System.Diagnostics.Debug.WriteLine($"[Revit Event Error]: {ex.Message}");
            }
            finally
            {
                _currentAction = null; // Dọn dẹp sau khi chạy xong
            }
        }

        public string GetName() => "BIMTreeManager_ExternalEvent";

        /// <summary>
        /// Gọi hàm này từ ViewModel để đẩy lệnh vào Revit Main Thread
        /// </summary>
        public void Raise(Action<UIApplication> action)
        {
            _currentAction = action;
            _externalEvent.Raise();
        }
    }
}