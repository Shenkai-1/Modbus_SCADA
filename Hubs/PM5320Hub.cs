using Microsoft.AspNetCore.SignalR;
using PM5320Manager.Models.DTOs;

namespace PM5320Manager.Hubs
{
    public class PM5320Hub : Hub
    {
        private readonly ILogger<PM5320Hub> _logger;

        public PM5320Hub(ILogger<PM5320Hub> logger)
        {
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            _logger.LogInformation($"Client connected: {Context.ConnectionId}");
            await Groups.AddToGroupAsync(Context.ConnectionId, "PM5320Clients");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            _logger.LogInformation($"Client disconnected: {Context.ConnectionId}");
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "PM5320Clients");
            await base.OnDisconnectedAsync(exception);
        }

        // Method để client subscribe to specific device
        public async Task JoinDeviceGroup(int deviceId)
        {
            var groupName = $"Device_{deviceId}";
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
            _logger.LogInformation($"Client {Context.ConnectionId} joined group {groupName}");
        }

        // Method để client unsubscribe from specific device
        public async Task LeaveDeviceGroup(int deviceId)
        {
            var groupName = $"Device_{deviceId}";
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
            _logger.LogInformation($"Client {Context.ConnectionId} left group {groupName}");
        }

        // Method để client request current data
        public async Task RequestCurrentData()
        {
            await Clients.Caller.SendAsync("RequestReceived", "Current data request received");
        }
    }

    // Extension methods để dễ dàng broadcast data
    public static class PM5320HubExtensions
    {
        public static async Task BroadcastDeviceData(this IHubContext<PM5320Hub> hubContext, 
            int deviceId, DeviceCurrentValuesDto deviceData)
        {
            await hubContext.Clients.Group($"Device_{deviceId}")
                .SendAsync("DeviceDataUpdated", deviceData);
        }

        public static async Task BroadcastAllDevicesData(this IHubContext<PM5320Hub> hubContext, 
            IEnumerable<DeviceCurrentValuesDto> devicesData)
        {
            await hubContext.Clients.Group("PM5320Clients")
                .SendAsync("AllDevicesDataUpdated", devicesData);
        }

        public static async Task BroadcastConnectionStatus(this IHubContext<PM5320Hub> hubContext, 
            int deviceId, bool isConnected, string? errorMessage = null)
        {
            await hubContext.Clients.Group($"Device_{deviceId}")
                .SendAsync("ConnectionStatusChanged", new { deviceId, isConnected, errorMessage });
        }

        public static async Task BroadcastAlert(this IHubContext<PM5320Hub> hubContext, 
            string alertType, string message, int? deviceId = null)
        {
            var target = deviceId.HasValue ? 
                hubContext.Clients.Group($"Device_{deviceId}") : 
                hubContext.Clients.Group("PM5320Clients");
            
            await target.SendAsync("AlertReceived", new { alertType, message, deviceId });
        }
    }
} 