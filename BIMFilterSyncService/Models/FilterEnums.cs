using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BIMFilterSyncService.Models
{
    public enum SyncMode
    {
        ForceSync,
        SmartSync
    }

    public enum SyncAction
    {
        Add,
        Overwrite,
        Skip,
        Rename,
        Merge
    }

    public enum DiffStatus
    {
        New,
        Same,
        Different
    }
}
