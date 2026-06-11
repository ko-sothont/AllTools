using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace RebarSplitter.Utils;

public class WarningSwallower : IFailuresPreprocessor
{
    public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
    {
        IList<FailureMessageAccessor> failures = failuresAccessor.GetFailureMessages();

        foreach (FailureMessageAccessor failure in failures)
        {
            // Xóa SẠCH mọi rào cản: Cả Warning lẫn Error (như lỗi nằm ngoài Host)
            failuresAccessor.DeleteWarning(failure);
        }

        // Ép Revit tiếp tục thực hiện lệnh (Không được Rollback)
        return FailureProcessingResult.Continue;
    }
}