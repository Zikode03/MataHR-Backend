using MataHR.Attendance;
using MataHR.Auditing;
using MataHR.Employees;
using MataHR.Leave;
using MataHR.Payroll;
using MataHR.Common;
using MataHR.Dashboard.Contracts;
using MataHR.Payroll.Contracts;
using MataHR.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;

namespace MataHR.Dashboard;

// Compute the summary from the caller’s visible workforce so dashboard totals respect the same scope as the records.
public class DashboardAppService(IRepository<Employee, Guid> workers, IRepository<WorkforceAudit, Guid> audits, IRepository<WorkSession, Guid> sessions, IRepository<LeaveRequest, Guid> leave, IRepository<TimeRequest, Guid> timeRequests, IRepository<PayRun, Guid> runs) : WorkforceService(workers, audits), IDashboardAppService
{
    [Authorize(WorkforcePermissions.Dashboard)]
    public virtual async Task<DashboardDto> GetAsync(DateOnly from, DateOnly to)
    {
        Require(from <= to && to.DayNumber - from.DayNumber <= 366, "Invalid dashboard period.");
        var people = await Queries.ToListAsync(await Visible());
        var ids = people.Select(x => x.Id).ToArray();
        var ss = await sessions.GetListAsync(x => ids.Contains(x.EmployeeId) && x.Date >= from && x.Date <= to);
        var ls = await leave.GetListAsync(x => ids.Contains(x.EmployeeId) && x.Start <= to && x.End >= from);
        var ts = await timeRequests.GetListAsync(x => ids.Contains(x.EmployeeId) && x.Date >= from && x.Date <= to);
        decimal? payroll = null;
        decimal? benefits = null;
        if (Hr)
        {
            var run = await runs.FindAsync(x => x.Period == to.ToString("yyyy-MM"));
            if (run != null)
            {
                var prepared = System.Text.Json.JsonSerializer.Deserialize<List<PayrollRow>>(run.Snapshot)!;
                payroll = prepared.Sum(row => row.Basic + row.Allowance + row.OvertimePay + row.EmployerBenefits);
                benefits = prepared.Sum(row => row.EmployerBenefits);
            }
        }

        var active = people.Where(employee => Active(employee, to)).ToList();
        var types = active.GroupBy(employee => employee.ContractType, StringComparer.OrdinalIgnoreCase)
            .Select(group => new EmploymentTypeCount(group.Key, group.Count()))
            .OrderByDescending(group => group.Count).ThenBy(group => group.Name).ToList();
        var recordedToday = ss.Where(row => row.Date == Today && row.Status != "Rejected")
            .Select(row => row.EmployeeId).Distinct().Count();
        var onLeaveToday = ls.Where(row => (row.Status is "Approved" or "Cancellation pending") &&
                row.WorkingDates.Contains(Today))
            .Select(row => row.EmployeeId).Distinct().Count();

        return new(from, to, active.Count, people.Count(row => row.Started >= from && row.Started <= to),
            recordedToday, onLeaveToday, ls.Count(row => row.Status is "Pending" or "Cancellation pending"),
            ss.Count(row => row.Status == "Pending review"), ts.Count(row => row.Status == "Pending"),
            payroll, people.Count(row => row.Exited >= from && row.Exited <= to), types, benefits);
    }
}
