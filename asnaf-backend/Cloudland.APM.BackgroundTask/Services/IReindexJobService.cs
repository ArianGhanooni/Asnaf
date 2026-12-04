using System.Threading.Tasks;

namespace Cloudland.APM.BackgroundTask.Services;

public interface IReindexJobService
{
    Task ExecuteReindexAllJobAsync();
    Task ExecuteReindexByViewJobAsync(string viewName);
}

