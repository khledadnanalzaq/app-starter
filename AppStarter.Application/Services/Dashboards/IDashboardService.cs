using AppStarter.Application.Dtos.Dashboard;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Services.Dashboards
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetData();
    }
}
