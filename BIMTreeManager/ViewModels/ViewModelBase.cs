using CommunityToolkit.Mvvm.ComponentModel;

namespace BIMTreeManager.ViewModels
{
    /// <summary>
    /// Lớp cơ sở cho tất cả các ViewModel trong ứng dụng.
    /// Kế thừa ObservableObject để hỗ trợ cơ chế DataBinding của WPF (INotifyPropertyChanged).
    /// </summary>
    public class ViewModelBase : ObservableObject
    {
        // Có thể bổ sung các property chung như IsLoading, StatusMessage tại đây nếu cần
    }
}