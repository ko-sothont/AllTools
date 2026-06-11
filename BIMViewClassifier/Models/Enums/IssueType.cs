using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BIMViewClassifier.Models.Enums
{
    /// <summary>
    /// Định nghĩa các loại lỗi phân loại view có thể gặp phải.
    /// </summary>
    public enum IssueType
    {
        /// <summary>Sai naming convention so với rule</summary>
        WrongName,

        /// <summary>Sai discipline so với rule</summary>
        WrongDiscipline,

        /// <summary>Nằm sai thư mục trên Project Browser</summary>
        WrongFolder,

        /// <summary>Thiếu parameter cần thiết để phân loại</summary>
        MissingParam
    }
}
