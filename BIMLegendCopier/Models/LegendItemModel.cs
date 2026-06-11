using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB;

namespace BIMLegendCopier.Models
{
    public class LegendItemModel
    {
        public string Name { get; set; }
        public ElementId ViewId { get; set; }
    }
}