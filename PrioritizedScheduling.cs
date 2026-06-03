using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Scheduling
{
    class PrioritizedScheduling : SchedulingPolicy
    {
        private int m_iQuantum;
        private List<int> m_lProcesses;
        private int m_iCurrentIndex;

        public PrioritizedScheduling(int iQuantum)
        {
            m_iQuantum = iQuantum;
            m_lProcesses = new List<int>();
            m_iCurrentIndex = -1;
        }

        public override int NextProcess(Dictionary<int, ProcessTableEntry> dProcessTable)
        {
            if (m_lProcesses.Count == 0)
                return -1;

            int bestPriority = int.MinValue;
            bool foundReadyProcess = false;

            foreach (int pid in m_lProcesses)
            {
                ProcessTableEntry p = dProcessTable[pid];

                if (!p.Done && !p.Blocked && p.ProcessId != 0)
                {
                    foundReadyProcess = true;
                    if (p.Priority > bestPriority)
                        bestPriority = p.Priority;
                }
            }

            if (!foundReadyProcess)
            {
                bool anyBlocked = dProcessTable.Values.Any(p => !p.Done && p.Blocked && p.ProcessId != 0);
                return anyBlocked ? 0 : -1;
            }

            for (int i = 1; i <= m_lProcesses.Count; i++)
            {
                int idx = (m_iCurrentIndex + i) % m_lProcesses.Count;
                int pid = m_lProcesses[idx];
                ProcessTableEntry p = dProcessTable[pid];

                if (!p.Done && !p.Blocked && p.ProcessId != 0 && p.Priority == bestPriority)
                {
                    m_iCurrentIndex = idx;
                    p.Quantum = m_iQuantum;
                    return pid;
                }
            }

            return 0;
        }

        public override void AddProcess(int iProcessId)
        {
            m_lProcesses.Add(iProcessId);
        }

        public override bool RescheduleAfterInterrupt()
        {
            return true;
        }
    }
}
