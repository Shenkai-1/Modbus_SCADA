namespace PM5320Manager.Models
{
    public enum ProtocolType
    {
        ModbusTcp,
        BacnetIp
    }

    public class ProtocolConfig
    {
        public ProtocolType Protocol { get; set; }
        public string IpAddress { get; set; } = "192.168.1.51";
        public int Port { get; set; } = 502;
        public byte SlaveId { get; set; } = 255;
        public int Timeout { get; set; } = 5000;
        
        // BACnet specific
        public uint BacnetDeviceId { get; set; } = 1234;
        public int BacnetPort { get; set; } = 47808;
    }
} 