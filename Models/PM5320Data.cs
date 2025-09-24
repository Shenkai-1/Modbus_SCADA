namespace PM5320Manager.Models
{
    public class PM5320Data
    {
        // Voltage parameters (từ documentation)
        public float VoltageL1N { get; set; }           // Register 3001
        public float VoltageL2N { get; set; }           // Register 3003  
        public float VoltageL3N { get; set; }           // Register 3009
        public float VoltageL1L2 { get; set; }          // Register 3011
        public float VoltageL2L3 { get; set; }          // Register 3013
        public float VoltageL3L1 { get; set; }          // Register 3015
        public float VoltageLLAvg { get; set; }         // Register 3017
        public float VoltageLNAvg { get; set; }         // Register 3019
        public float VoltageL1N1s { get; set; }         // Register 3021
        public float VoltageL2N1s { get; set; }         // Register 3023
        public float VoltageL3N1s { get; set; }         // Register 3025
        public float VoltageL1L2_1s { get; set; }       // Register 3027
        public float VoltageL2L3_1s { get; set; }       // Register 3029
        public float VoltageL3L1_1s { get; set; }       // Register 3031
        public float VoltageLNAvg1s { get; set; }       // Register 3035
        
        // Current parameters (từ documentation)
        public float CurrentA { get; set; }             // Register 3037
        public float CurrentB { get; set; }             // Register 3039
        public float CurrentC { get; set; }             // Register 3041
        public float CurrentN { get; set; }             // Register 3043
        public float CurrentAvg { get; set; }           // Register 3045
        public float CurrentA1s { get; set; }           // Register 3047
        public float CurrentB1s { get; set; }           // Register 3049
        public float CurrentC1s { get; set; }           // Register 3051
        
        // Power parameters (từ documentation)
        public float ActivePowerA { get; set; }         // Register 3051
        public float ActivePowerB { get; set; }         // Register 3053
        public float ActivePowerC { get; set; }         // Register 3055
        public float ActivePowerTotal { get; set; }     // Register 3057
        
        // Reactive Power parameters
        public float ReactivePowerA { get; set; }       // Register 3059
        public float ReactivePowerB { get; set; }       // Register 3061
        public float ReactivePowerC { get; set; }       // Register 3063
        public float ReactivePowerTotal { get; set; }   // Register 3065
        
        // Apparent Power parameters
        public float ApparentPowerA { get; set; }       // Register 3067
        public float ApparentPowerB { get; set; }       // Register 3069
        public float ApparentPowerC { get; set; }       // Register 3071
        public float ApparentPowerTotal { get; set; }   // Register 3073
        
        // Power Factor parameters
        public float PowerFactorA { get; set; }         // Register 3075
        public float PowerFactorB { get; set; }         // Register 3077
        public float PowerFactorC { get; set; }         // Register 3079
        public float PowerFactorTotal { get; set; }     // Register 3081
        
        // Frequency parameters
        public float Frequency { get; set; }            // Register 3087
        public float Frequency1s { get; set; }          // Register 3089
        
        // Energy parameters
        public float ActiveEnergyImport { get; set; }   // Register 3091
        public float ActiveEnergyExport { get; set; }   // Register 3093
        public float ReactiveEnergyImport { get; set; } // Register 3095
        public float ReactiveEnergyExport { get; set; } // Register 3097
        
        // Additional parameters that can be mapped from extended registers
        public Dictionary<string, float> ExtendedData { get; set; } = new();
        
        // --- Thông số mở rộng mapping từ DataSeeder/Modbus.py ---
        public long ApparentEnergyDelivered { get; set; } // Register 3236 (Int64)
        public long ReactiveEnergyDelivered { get; set; } // Register 3220 (Int64)
        public long ActiveEnergyTotal { get; set; } // Register 3212 (Int64)
        public float CurrentG { get; set; } // Register 3007 (Float32)
        
        // System information
        public DateTime LastUpdate { get; set; }
        public bool IsConnected { get; set; }
        public string? ErrorMessage { get; set; }
    }
} 