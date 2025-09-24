using PM5320Manager.Models;

namespace PM5320Manager.Services
{
    public interface IPM5320Service
    {
        Task<PM5320Data> ReadDataAsync();
        Task<bool> TestConnectionAsync();
        void UpdateConfig(ProtocolConfig config);
        ProtocolConfig GetCurrentConfig();
    }
} 