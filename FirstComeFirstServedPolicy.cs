using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Scheduling
{
    class FirstComeFirstServedPolicy : SchedulingPolicy
    {
        private List<int> m_lArrivalOrder;
        private int m_iCurrentIndex;

        public FirstComeFirstServedPolicy()
        {
            m_lArrivalOrder = new List<int>();
            m_iCurrentIndex = -1;
        }

        public override int NextProcess(Dictionary<int, ProcessTableEntry> dProcessTable)
        {
            if (m_lArrivalOrder.Count == 0)
            {
                bool anyBlocked = dProcessTable.Values.Any(p => !p.Done && p.Blocked && p.ProcessId != 0);
                return anyBlocked ? 0 : -1;
            }

            for (int i = 1; i <= m_lArrivalOrder.Count; i++)
            {
                int idx = (m_iCurrentIndex + i) % m_lArrivalOrder.Count;
                int pid = m_lArrivalOrder[idx];

                if (!dProcessTable[pid].Done && !dProcessTable[pid].Blocked)
                {
                    m_iCurrentIndex = idx;
                    dProcessTable[pid].Quantum = -1;
                    return pid;
                }
            }

            bool anyBlockedFallback = dProcessTable.Values.Any(p => !p.Done && p.Blocked && p.ProcessId != 0);
            return anyBlockedFallback ? 0 : -1;
        }

        public override void AddProcess(int iProcessId)
        {
            m_lArrivalOrder.Add(iProcessId);
        }

        public override bool RescheduleAfterInterrupt()
        {
            return false;
        }
    }
}