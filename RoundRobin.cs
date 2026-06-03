using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Scheduling
{
    class RoundRobin : SchedulingPolicy
    {
        private int m_iQuantum;
        private List<int> m_lProcesses;
        private int m_iCurrentIndex; // index of the process that last got the CPU

        public RoundRobin(int iQuantum)
        {
            m_iQuantum = iQuantum;
            m_lProcesses = new List<int>();
            m_iCurrentIndex = -1;
        }

        public override int NextProcess(Dictionary<int, ProcessTableEntry> dProcessTable)
        {
            if (m_lProcesses.Count == 0)
            {
                bool anyBlocked = dProcessTable.Values.Any(p => !p.Done && p.Blocked && p.ProcessId != 0);
                return anyBlocked ? 0 : -1;
            }

            // Try each slot once, starting after the last one that ran
            for (int i = 1; i <= m_lProcesses.Count; i++)
            {
                int idx = (m_iCurrentIndex + i) % m_lProcesses.Count;
                int pid = m_lProcesses[idx];
                if (!dProcessTable[pid].Done && !dProcessTable[pid].Blocked)
                {
                    m_iCurrentIndex = idx;
                    dProcessTable[pid].Quantum = m_iQuantum;
                    return pid;
                }
            }

            // All processes are done or blocked
            bool anyBlockedFallback = dProcessTable.Values.Any(p => !p.Done && p.Blocked && p.ProcessId != 0);
            return anyBlockedFallback ? 0 : -1;
        }

        public override void AddProcess(int iProcessId)
        {
            m_lProcesses.Add(iProcessId);
        }

        public override bool RescheduleAfterInterrupt()
        {
            // Preemptive: unblocked process joins the queue, next tick will pick it up
            return true;
        }
    }
}
