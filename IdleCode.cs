using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Scheduling
{
    class IdleCode : Code
    {
        public IdleCode() : base()
        {
            // Line 0: yield (give up CPU)
            // Line 1: goto 0 (loop forever)
            m_lLines.Add("yield");
            m_lLines.Add("goto 0");
        }
    }
}
