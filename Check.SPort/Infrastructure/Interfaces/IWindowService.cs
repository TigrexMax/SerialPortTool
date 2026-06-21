using System.Threading.Tasks;

namespace Check.SPort.Infrastructure.Interfaces
{
    public interface IWindowService
    {
        Task CloseAsync(object window);
        void ToggleMaximize(object window);
        void Minimize(object window);
    }
}
