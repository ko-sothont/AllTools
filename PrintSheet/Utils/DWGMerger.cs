using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Autodesk.AutoCAD.Interop;
using Autodesk.AutoCAD.Interop.Common;

namespace PrintSheet.Utils
{
    public class DWGMerger
    {
        public static void MergeFiles(List<string> sourceFiles, string outputFile)
        {
            AcadApplication acadApp = null;
            try
            {
                // 1. Khởi tạo AutoCAD ngầm
                Type type = Type.GetTypeFromProgID("AutoCAD.Application.24.3");
                acadApp = (AcadApplication)Activator.CreateInstance(type, true);

                // Đợi 2 giây cho AutoCAD khởi động xong các module cốt lõi
                Thread.Sleep(2000);

                AcadDocument hostDoc = null;

                // 2. Tạo file Host (Dùng hàm Retry để đảm bảo AutoCAD không bị bận)
                RetryCOM(() => { hostDoc = acadApp.Documents.Add("acadiso.dwt"); }); // Đảm bảo dùng Template hệ Mét

                if (hostDoc == null) throw new Exception("Không thể tạo file gộp trong AutoCAD.");

                // Đặt biến hệ thống INSUNITS về 4 (Millimeters) để khóa tỷ lệ, không cho AutoCAD tự phóng to
                RetryCOM(() => { hostDoc.SetVariable("INSUNITS", 4); });

                foreach (string file in sourceFiles)
                {
                    if (!File.Exists(file)) continue;

                    string layoutName = Path.GetFileNameWithoutExtension(file);
                    AcadLayout newLayout = null;

                    // 3. Tạo Layout mới
                    RetryCOM(() => { newLayout = hostDoc.Layouts.Add(layoutName); });

                    // 4. Kích hoạt Layout
                    RetryCOM(() => { hostDoc.ActiveLayout = newLayout; });

                    double[] insertionPoint = new double[] { 0, 0, 0 };

                    // 5. Chèn file rời vào Layout (Lệnh này hay bị busy nhất nên phải Retry)
                    RetryCOM(() => {
                        hostDoc.PaperSpace.InsertBlock(insertionPoint, file, 1.0, 1.0, 1.0, 0);
                    });

                  
                }

                // Xóa Layout1 mặc định (Bỏ trong try-catch để lỡ không có Layout1 thì cũng không lỗi)
                try { RetryCOM(() => { hostDoc.Layouts.Item("Layout1").Delete(); }); } catch { }

                // 6. Lưu file và Đóng
                if (File.Exists(outputFile)) File.Delete(outputFile);

                RetryCOM(() => { hostDoc.SaveAs(outputFile); });
                RetryCOM(() => { hostDoc.Close(false); });
            }
            finally
            {
                // 7. Thoát AutoCAD sạch sẽ khỏi Task Manager
                if (acadApp != null)
                {
                    try { RetryCOM(() => { acadApp.Quit(); }); } catch { }
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(acadApp);
                }
            }
        }

        // =========================================================================
        // HÀM BẢO VỆ (SHIELD): Tự động thử lại nếu AutoCAD báo bận (Lỗi 0x8001010A)
        // =========================================================================
        private static void RetryCOM(Action action, int maxRetries = 10, int delayMs = 1000)
        {
            for (int i = 0; i < maxRetries; i++)
            {
                try
                {
                    action(); // Thực thi lệnh
                    return;   // Nếu thành công thì thoát vòng lặp ngay
                }
                catch (System.Runtime.InteropServices.COMException ex)
                {
                    // Mã lỗi 0x8001010A chính là RPC_E_SERVERCALL_RETRYLATER (App is busy)
                    if (ex.ErrorCode == unchecked((int)0x8001010A) || ex.Message.ToLower().Contains("busy"))
                    {
                        if (i == maxRetries - 1) throw; // Đã thử 10 lần (10 giây) mà vẫn bận thì bó tay, văng lỗi
                        Thread.Sleep(delayMs);          // Nghỉ 1 giây rồi thử lại
                    }
                    else
                    {
                        throw; // Gặp lỗi khác (không phải busy) thì văng lỗi luôn
                    }
                }
            }
        }
    }
}