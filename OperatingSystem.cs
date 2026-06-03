using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Scheduling
{
    class OperatingSystem
    {
        public Disk Disk { get; private set; }
        public CPU CPU { get; private set; }
        private Dictionary<int, ProcessTableEntry> m_dProcessTable;
        private List<ReadTokenRequest> m_lReadRequests;
        private int m_cProcesses;
        private SchedulingPolicy m_spPolicy;
        private static int IDLE_PROCESS_ID = 0;

        public OperatingSystem(CPU cpu, Disk disk, SchedulingPolicy sp)
        {
            CPU = cpu;
            Disk = disk;
            m_dProcessTable = new Dictionary<int, ProcessTableEntry>();
            m_lReadRequests = new List<ReadTokenRequest>();
            cpu.OperatingSystem = this;
            disk.OperatingSystem = this;
            m_spPolicy = sp;

            Code idleCode = new IdleCode();
            m_dProcessTable[IDLE_PROCESS_ID] = new ProcessTableEntry(IDLE_PROCESS_ID, "idle", idleCode);
            m_cProcesses = 1;
        }

        public void CreateProcess(string sCodeFileName)
        {
            Code code = new Code(sCodeFileName);
            m_dProcessTable[m_cProcesses] = new ProcessTableEntry(m_cProcesses, sCodeFileName, code);
            m_dProcessTable[m_cProcesses].StartTime = CPU.TickCount;
            m_dProcessTable[m_cProcesses].LastCPUTime = CPU.TickCount;
            m_spPolicy.AddProcess(m_cProcesses);
            m_cProcesses++;
        }

        public void CreateProcess(string sCodeFileName, int iPriority)
        {
            Code code = new Code(sCodeFileName);
            m_dProcessTable[m_cProcesses] = new ProcessTableEntry(m_cProcesses, sCodeFileName, code);
            m_dProcessTable[m_cProcesses].Priority = iPriority;
            m_dProcessTable[m_cProcesses].StartTime = CPU.TickCount;
            m_dProcessTable[m_cProcesses].LastCPUTime = CPU.TickCount;
            m_spPolicy.AddProcess(m_cProcesses);
            m_cProcesses++;
        }

        public void ProcessTerminated(Exception e)
        {
            if (e != null)
                Console.WriteLine("Process " + CPU.ActiveProcess + " terminated unexpectedly. " + e);

            m_dProcessTable[CPU.ActiveProcess].Done = true;
            m_dProcessTable[CPU.ActiveProcess].Console.Close();
            m_dProcessTable[CPU.ActiveProcess].EndTime = CPU.TickCount;

            ActivateScheduler();
        }

        public void TimeoutReached()
        {
            ActivateScheduler();
        }

        public void ReadToken(string sFileName, int iTokenNumber, int iProcessId, string sParameterName)
        {
            ReadTokenRequest request = new ReadTokenRequest();
            request.ProcessId = iProcessId;
            request.TokenNumber = iTokenNumber;
            request.TargetVariable = sParameterName;
            request.Token = null;
            request.FileName = sFileName;

            m_dProcessTable[iProcessId].Blocked = true;

            if (Disk.ActiveRequest == null)
                Disk.ActiveRequest = request;
            else
                m_lReadRequests.Add(request);

            CPU.ProgramCounter = CPU.ProgramCounter + 1;

            ActivateScheduler();
        }

        public void Interrupt(ReadTokenRequest rFinishedRequest)
        {
            ProcessTableEntry process = m_dProcessTable[rFinishedRequest.ProcessId];

            double value;

            if (rFinishedRequest.EndOfStreamReached || rFinishedRequest.Token == null)
                value = double.NaN;
            else if (!double.TryParse(
                rFinishedRequest.Token,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out value))
            {
                value = double.NaN;
            }

            process.AddressSpace[rFinishedRequest.TargetVariable] = value;
            process.Blocked = false;
            process.LastCPUTime = CPU.TickCount;

            if (m_lReadRequests.Count > 0)
            {
                Disk.ActiveRequest = m_lReadRequests[0];
                m_lReadRequests.RemoveAt(0);
            }

            if (m_spPolicy.RescheduleAfterInterrupt())
                ActivateScheduler();
        }

        private ProcessTableEntry ContextSwitch(int iEnteringProcessId)
        {
            ProcessTableEntry outgoing = null;

            if (CPU.ActiveProcess != -1 && m_dProcessTable.ContainsKey(CPU.ActiveProcess))
            {
                outgoing = m_dProcessTable[CPU.ActiveProcess];
                outgoing.ProgramCounter = CPU.ProgramCounter;
            }

            ProcessTableEntry incoming = m_dProcessTable[iEnteringProcessId];

            if (incoming.ProcessId != IDLE_PROCESS_ID &&
                (outgoing == null || outgoing.ProcessId != incoming.ProcessId))
            {
                int waiting = CPU.TickCount - incoming.LastCPUTime;

                if (waiting > incoming.MaxStarvation)
                    incoming.MaxStarvation = waiting;
            }

            if (outgoing != null &&
                outgoing.ProcessId != incoming.ProcessId &&
                outgoing.ProcessId != IDLE_PROCESS_ID &&
                !outgoing.Done &&
                !outgoing.Blocked)
            {
                outgoing.LastCPUTime = CPU.TickCount;
            }

            CPU.ActiveProcess = iEnteringProcessId;
            CPU.ActiveAddressSpace = incoming.AddressSpace;
            CPU.ActiveConsole = incoming.Console;
            CPU.ProgramCounter = incoming.ProgramCounter;

            incoming.LastCPUTime = CPU.TickCount;

            CPU.RemainingTime = incoming.Quantum > 0 ? incoming.Quantum : -1;

            return outgoing;
        }

        public void ActivateScheduler()
        {
            int iNextProcessId = m_spPolicy.NextProcess(m_dProcessTable);

            if (iNextProcessId == -1)
            {
                Console.WriteLine("All processes terminated.");
                CPU.Done = true;
                return;
            }

            bool onlyIdleAlive = true;

            foreach (ProcessTableEntry p in m_dProcessTable.Values)
            {
                if (p.ProcessId != IDLE_PROCESS_ID && !p.Done)
                {
                    onlyIdleAlive = false;
                    break;
                }
            }

            if (onlyIdleAlive)
            {
                Console.WriteLine("Only idle remains.");
                CPU.Done = true;
                return;
            }

            ContextSwitch(iNextProcessId);
        }

        public double AverageTurnaround()
        {
            int count = 0;
            double total = 0;

            foreach (ProcessTableEntry e in m_dProcessTable.Values)
            {
                if (e.ProcessId != IDLE_PROCESS_ID && e.Done)
                {
                    total += e.EndTime - e.StartTime;
                    count++;
                }
            }

            return count > 0 ? total / count : 0;
        }

        public int MaximalStarvation()
        {
            int max = 0;

            foreach (ProcessTableEntry e in m_dProcessTable.Values)
            {
                if (e.ProcessId != IDLE_PROCESS_ID)
                    max = Math.Max(max, e.MaxStarvation);
            }

            return max;
        }
    }
}
