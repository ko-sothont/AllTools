using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RebarDim.Models;
using System;

namespace RebarDim.ViewModels
{
    public partial class RebarDimViewModel : ObservableObject
    {
        private readonly UIDocument _uidoc;

        // Action để đóng/ẩn cửa sổ từ ViewModel
        public Action CloseAction { get; set; }
        public Action HideAction { get; set; }

        public RebarDimViewModel(UIDocument uidoc)
        {
            _uidoc = uidoc;
        }

        // ==========================================
        // COMMAND 1: DIM CỘT (Tương ứng nút 1)
        // ==========================================
        [RelayCommand]
        private void ExecuteColumnDim()
        {
            // Ẩn cửa sổ WPF để người dùng quét chuột trên Revit
            HideAction?.Invoke();

            // Gọi Logic riêng của Cột
            RebarDimLogic columnLogic = new RebarDimLogic();
            columnLogic.ExecuteAutoDim(_uidoc);

            // Đóng tool hoàn toàn sau khi chạy xong
            CloseAction?.Invoke();
        }

        // ==========================================
        // COMMAND 2: DIM DẦM/SÀN (Tương ứng nút 2)
        // ==========================================
        [RelayCommand]
        private void ExecuteBeamDim()
        {
            // Ẩn cửa sổ WPF để người dùng quét chuột trên Revit
            HideAction?.Invoke();

            // Gọi Logic riêng của Dầm/Sàn
            BeamRebarDimLogic beamLogic = new BeamRebarDimLogic();
            beamLogic.ExecuteLinearDim(_uidoc);

            // Đóng tool hoàn toàn sau khi chạy xong
            CloseAction?.Invoke();
        }
    }
}