using Hrms.Modules.Attendance;
using Hrms.Modules.Employee;
using Hrms.Modules.Identity;
using Hrms.Modules.Organization;
using Hrms.Modules.Payroll;
using Hrms.Modules.Ticketing;

namespace Hrms.Api;

public static class ModuleRegistration
{
    public static IServiceCollection AddHrmsModules(this IServiceCollection services)
    {
        services.AddIdentityModule();
        services.AddOrganizationModule();
        services.AddEmployeeModule();
        services.AddAttendanceModule();
        services.AddTicketingModule();
        services.AddPayrollModule();
        return services;
    }
}
