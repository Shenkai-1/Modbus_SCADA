# Hướng dẫn cấu hình IIS cho PM5320Manager Production

## 🎯 Giải quyết vấn đề RAM 99% trên VPS

### 1. Cấu hình Application Pool

```xml
<!-- Trong IIS Manager -> Application Pools -> [YourAppPool] -> Advanced Settings -->
<applicationPool>
    <!-- Giới hạn memory -->
    <processModel>
        <privateMemoryLimit>512000</privateMemoryLimit> <!-- 512MB -->
        <virtualMemoryLimit>1048576</virtualMemoryLimit> <!-- 1GB -->
        <recycleRequests>10000</recycleRequests>
        <recycleTime>02:00:00</recycleTime> <!-- Recycle mỗi 2 giờ -->
        <idleTimeout>00:15:00</idleTimeout> <!-- Timeout sau 15 phút không hoạt động -->
        <cpuLimit>80</cpuLimit> <!-- Giới hạn CPU 80% -->
        <cpuAction>KillW3wp</cpuAction>
    </processModel>
    
    <!-- Giới hạn request -->
    <limits>
        <maxProcesses>1</maxProcesses>
        <requestQueueLimit>1000</requestQueueLimit>
    </limits>
</applicationPool>
```

### 2. Cấu hình web.config tối ưu

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      
      <!-- ASP.NET Core Module Config -->
      <aspNetCore 
        processPath="dotnet" 
        arguments=".\PM5320Manager.dll" 
        stdoutLogEnabled="true" 
        stdoutLogFile=".\logs\stdout" 
        hostingModel="inprocess"
        requestTimeout="00:20:00"
        shutdownTimeLimit="10"
        startupTimeLimit="120">
        
        <!-- Environment Variables -->
        <environmentVariables>
          <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
          <environmentVariable name="DOTNET_gcServer" value="1" />
          <environmentVariable name="DOTNET_gcConcurrent" value="1" />
          <environmentVariable name="COMPlus_gcServer" value="1" />
        </environmentVariables>
      </aspNetCore>
      
      <!-- Security Settings -->
      <security>
        <requestFiltering>
          <requestLimits 
            maxAllowedContentLength="52428800" 
            maxQueryString="8192"
            maxUrl="4096" />
        </requestFiltering>
      </security>
      
      <!-- Compression -->
      <httpCompression directory="%SystemDrive%\inetpub\temp\IIS Temporary Compressed Files">
        <scheme name="gzip" dll="%Windir%\system32\inetsrv\gzip.dll" />
        <dynamicTypes>
          <add mimeType="text/*" enabled="true" />
          <add mimeType="application/javascript" enabled="true" />
          <add mimeType="application/json" enabled="true" />
        </dynamicTypes>
      </httpCompression>
      
      <!-- Static Content Caching -->
      <staticContent>
        <clientCache cacheControlMode="UseMaxAge" cacheControlMaxAge="30.00:00:00" />
      </staticContent>
      
      <!-- HTTP Errors -->
      <httpErrors errorMode="Custom" defaultResponseMode="ExecuteURL">
        <remove statusCode="500" subStatusCode="-1" />
        <error statusCode="500" responseMode="ExecuteURL" path="/Error" />
      </httpErrors>
    </system.webServer>
  </location>
</configuration>
```

### 3. PowerShell Script cấu hình IIS

```powershell
# IIS_Setup.ps1
Import-Module WebAdministration

$siteName = "PM5320Manager"
$appPoolName = "PM5320ManagerPool"
$physicalPath = "C:\inetpub\wwwroot\PM5320Manager"

# Tạo Application Pool
New-WebAppPool -Name $appPoolName -Force
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "managedRuntimeVersion" -Value ""
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "processModel.identityType" -Value "ApplicationPoolIdentity"

# Cấu hình giới hạn memory
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "recycling.periodicRestart.privateMemory" -Value 512000
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "recycling.periodicRestart.virtualMemory" -Value 1048576
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "recycling.periodicRestart.requests" -Value 10000
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "recycling.periodicRestart.time" -Value "02:00:00"

# Cấu hình CPU limit
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "cpu.limit" -Value 80000
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "cpu.action" -Value "KillW3wp"

# Cấu hình idle timeout
Set-ItemProperty -Path "IIS:\AppPools\$appPoolName" -Name "processModel.idleTimeout" -Value "00:15:00"

# Tạo Website
New-Website -Name $siteName -ApplicationPool $appPoolName -PhysicalPath $physicalPath -Port 80

Write-Host "IIS setup completed successfully!"
```

### 4. Monitoring Script

```powershell
# Monitor_Memory.ps1
$appPoolName = "PM5320ManagerPool"

while ($true) {
    $process = Get-Process -Name "w3wp" -ErrorAction SilentlyContinue | Where-Object {$_.ProcessName -eq "w3wp"}
    
    if ($process) {
        $memoryMB = [math]::Round($process.WorkingSet64 / 1MB, 2)
        $cpuPercent = [math]::Round($process.CPU, 2)
        
        Write-Host "$(Get-Date): Memory: ${memoryMB}MB, CPU: ${cpuPercent}%"
        
        # Restart nếu memory > 600MB
        if ($memoryMB -gt 600) {
            Write-Warning "High memory usage detected! Restarting app pool..."
            Restart-WebAppPool -Name $appPoolName
        }
    }
    
    Start-Sleep -Seconds 30
}
```

### 5. Scheduled Task dọn dẹp

```batch
@echo off
REM Cleanup_Task.bat
echo Starting cleanup at %date% %time%

REM Dọn dẹp log files cũ
forfiles /p "C:\inetpub\wwwroot\PM5320Manager\logs" /s /m *.log /d -7 /c "cmd /c del @path"

REM Dọn dẹp temp files
del /f /s /q "%TEMP%\*.*"

REM Force garbage collection (nếu có script .NET)
dotnet exec PM5320Manager.dll --cleanup

echo Cleanup completed at %date% %time%
```

### 6. Registry tweaks (Tùy chọn)

```reg
Windows Registry Editor Version 5.00

[HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\HTTP\Parameters]
"MaxRequestBytes"=dword:00100000

[HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management]
"LargeSystemCache"=dword:00000000
"SystemPages"=dword:00000000
```

### 7. Kiểm tra và giám sát

#### Performance Counters quan trọng:
- `Process(w3wp)\Private Bytes`
- `Process(w3wp)\Working Set`
- `ASP.NET Applications\Requests/Sec`
- `.NET CLR Memory\# Gen 2 Collections`

#### Log files cần theo dõi:
- `C:\inetpub\wwwroot\PM5320Manager\logs\stdout*.log`
- Windows Event Logs -> Application
- IIS Logs trong `C:\inetpub\logs\LogFiles`

### 8. Troubleshooting nhanh

```powershell
# Kiểm tra memory usage
Get-Counter "\Process(w3wp*)\Working Set - Private"

# Restart app pool khi cần
Restart-WebAppPool -Name "PM5320ManagerPool"

# Xem log realtime
Get-Content "C:\inetpub\wwwroot\PM5320Manager\logs\stdout*.log" -Wait

# Kill process nếu hang
Get-Process w3wp | Stop-Process -Force
```

### 9. Khuyến nghị cho VPS

1. **RAM tối thiểu**: 2GB (khuyến nghị 4GB)
2. **CPU**: 2 cores trở lên
3. **Disk**: SSD cho database
4. **Network**: Ổn định, latency thấp cho Modbus TCP

### 10. Backup và Recovery

```batch
REM Backup database
copy "C:\inetpub\wwwroot\PM5320Manager\PM5320Manager.db" "C:\Backup\PM5320Manager_%date%.db"

REM Backup config
xcopy "C:\inetpub\wwwroot\PM5320Manager\*.json" "C:\Backup\Config\" /Y
```

---

## ✅ Checklist triển khai

- [ ] Cấu hình Application Pool với giới hạn memory
- [ ] Update web.config với settings tối ưu
- [ ] Deploy file appsettings.Production.json
- [ ] Thiết lập scheduled task cleanup
- [ ] Cấu hình monitoring
- [ ] Test load và memory usage
- [ ] Thiết lập backup tự động

Sau khi áp dụng các cấu hình này, RAM usage sẽ được kiểm soát dưới 500MB và không còn tình trạng 99%.
