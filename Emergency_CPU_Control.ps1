# Emergency_CPU_Control.ps1
# Script khẩn cấp để kiểm soát CPU 100%

param(
    [string]$AppPoolName = "PM5320ManagerPool",
    [int]$CPUThreshold = 80,
    [int]$CheckIntervalSeconds = 30
)

Write-Host "🚨 Emergency CPU Control Started" -ForegroundColor Red
Write-Host "Monitoring: $AppPoolName" -ForegroundColor Yellow
Write-Host "CPU Threshold: $CPUThreshold%" -ForegroundColor Yellow
Write-Host "Press Ctrl+C to stop" -ForegroundColor Yellow
Write-Host ""

# Import required modules
Import-Module WebAdministration -ErrorAction SilentlyContinue

$consecutiveHighCPU = 0
$maxConsecutiveHighCPU = 3

while ($true) {
    try {
        # Get w3wp processes for the app pool
        $processes = Get-WmiObject Win32_Process | Where-Object {$_.Name -eq "w3wp.exe"}
        
        foreach ($process in $processes) {
            $proc = Get-Process -Id $process.ProcessId -ErrorAction SilentlyContinue
            if ($proc) {
                $cpuUsage = [Math]::Round((Get-Counter "\Process($($proc.ProcessName))\% Processor Time").CounterSamples[0].CookedValue, 2)
                $memoryMB = [Math]::Round($proc.WorkingSet64 / 1MB, 2)
                
                $timestamp = Get-Date -Format "HH:mm:ss"
                Write-Host "[$timestamp] PID: $($proc.Id) | CPU: $cpuUsage% | Memory: ${memoryMB}MB" -ForegroundColor Cyan
                
                # Check if CPU is too high
                if ($cpuUsage -gt $CPUThreshold) {
                    $consecutiveHighCPU++
                    Write-Host "⚠️  HIGH CPU DETECTED! ($consecutiveHighCPU/$maxConsecutiveHighCPU)" -ForegroundColor Red
                    
                    if ($consecutiveHighCPU -ge $maxConsecutiveHighCPU) {
                        Write-Host "🔄 EMERGENCY ACTION: Restarting App Pool..." -ForegroundColor Red
                        
                        try {
                            # Stop app pool
                            Stop-WebAppPool -Name $AppPoolName -ErrorAction Stop
                            Start-Sleep -Seconds 5
                            
                            # Kill any remaining processes
                            Get-Process -Name "w3wp" -ErrorAction SilentlyContinue | Stop-Process -Force
                            Start-Sleep -Seconds 2
                            
                            # Start app pool
                            Start-WebAppPool -Name $AppPoolName -ErrorAction Stop
                            
                            Write-Host "✅ App Pool restarted successfully" -ForegroundColor Green
                            $consecutiveHighCPU = 0
                            
                            # Wait longer after restart
                            Start-Sleep -Seconds 60
                        }
                        catch {
                            Write-Host "❌ Failed to restart app pool: $($_.Exception.Message)" -ForegroundColor Red
                        }
                    }
                } else {
                    $consecutiveHighCPU = 0
                }
            }
        }
        
        # Memory pressure check
        $totalMemory = (Get-WmiObject Win32_ComputerSystem).TotalPhysicalMemory / 1GB
        $availableMemory = (Get-WmiObject Win32_OperatingSystem).FreePhysicalMemory / 1MB
        $memoryUsage = [Math]::Round((($totalMemory * 1024 - $availableMemory) / ($totalMemory * 1024)) * 100, 1)
        
        if ($memoryUsage -gt 90) {
            Write-Host "🧠 High system memory usage: $memoryUsage%" -ForegroundColor Yellow
        }
        
        Start-Sleep -Seconds $CheckIntervalSeconds
    }
    catch {
        Write-Host "❌ Error in monitoring: $($_.Exception.Message)" -ForegroundColor Red
        Start-Sleep -Seconds $CheckIntervalSeconds
    }
}
