# Deploy_Production.ps1
# Script deploy PM5320Manager lên IIS Production

param(
    [string]$IISPath = "C:\inetpub\wwwroot\PM5320Manager",
    [string]$AppPoolName = "PM5320ManagerPool",
    [string]$SiteName = "PM5320Manager",
    [int]$Port = 80
)

Write-Host "🚀 Bắt đầu deploy PM5320Manager Production..." -ForegroundColor Green

# 1. Build project
Write-Host "📦 Building project..." -ForegroundColor Yellow
dotnet publish -c Release -o publish
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed!"
    exit 1
}

# 2. Dừng IIS App Pool nếu tồn tại
Write-Host "⏹️ Stopping IIS App Pool..." -ForegroundColor Yellow
Import-Module WebAdministration -ErrorAction SilentlyContinue
if (Get-WebAppPool -Name $AppPoolName -ErrorAction SilentlyContinue) {
    Stop-WebAppPool -Name $AppPoolName
    Start-Sleep -Seconds 5
}

# 3. Backup database nếu tồn tại
if (Test-Path "$IISPath\PM5320Manager.db") {
    Write-Host "💾 Backing up database..." -ForegroundColor Yellow
    $backupName = "PM5320Manager_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss').db"
    Copy-Item "$IISPath\PM5320Manager.db" ".\$backupName"
    Write-Host "Database backed up to: $backupName" -ForegroundColor Green
}

# 4. Tạo thư mục IIS nếu chưa có
if (!(Test-Path $IISPath)) {
    New-Item -ItemType Directory -Path $IISPath -Force
    Write-Host "Created IIS directory: $IISPath" -ForegroundColor Green
}

# 5. Copy files
Write-Host "📂 Copying files to IIS..." -ForegroundColor Yellow
Copy-Item "publish\*" -Destination $IISPath -Recurse -Force

# 6. Tạo thư mục logs
$logsPath = "$IISPath\logs"
if (!(Test-Path $logsPath)) {
    New-Item -ItemType Directory -Path $logsPath -Force
}

# 7. Cấu hình Application Pool
Write-Host "⚙️ Configuring IIS Application Pool..." -ForegroundColor Yellow

# Tạo App Pool nếu chưa có
if (!(Get-WebAppPool -Name $AppPoolName -ErrorAction SilentlyContinue)) {
    New-WebAppPool -Name $AppPoolName
    Write-Host "Created Application Pool: $AppPoolName" -ForegroundColor Green
}

# Cấu hình App Pool
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "managedRuntimeVersion" -Value ""
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "processModel.identityType" -Value "ApplicationPoolIdentity"

# Giới hạn memory và resources
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "recycling.periodicRestart.privateMemory" -Value 512000  # 512MB
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "recycling.periodicRestart.virtualMemory" -Value 1048576 # 1GB
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "recycling.periodicRestart.requests" -Value 10000
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "recycling.periodicRestart.time" -Value "02:00:00"
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "processModel.idleTimeout" -Value "00:15:00"
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "cpu.limit" -Value 80000
Set-ItemProperty -Path "IIS:\AppPools\$AppPoolName" -Name "cpu.action" -Value "KillW3wp"

Write-Host "Application Pool configured with memory limits" -ForegroundColor Green

# 8. Tạo Website nếu chưa có
if (!(Get-Website -Name $SiteName -ErrorAction SilentlyContinue)) {
    New-Website -Name $SiteName -ApplicationPool $AppPoolName -PhysicalPath $IISPath -Port $Port
    Write-Host "Created Website: $SiteName on port $Port" -ForegroundColor Green
} else {
    Set-ItemProperty -Path "IIS:\Sites\$SiteName" -Name "applicationPool" -Value $AppPoolName
    Set-ItemProperty -Path "IIS:\Sites\$SiteName" -Name "physicalPath" -Value $IISPath
    Write-Host "Updated existing website: $SiteName" -ForegroundColor Green
}

# 9. Set permissions
Write-Host "🔒 Setting permissions..." -ForegroundColor Yellow
$acl = Get-Acl $IISPath
$accessRule = New-Object System.Security.AccessControl.FileSystemAccessRule("IIS_IUSRS","FullControl","ContainerInherit,ObjectInherit","None","Allow")
$acl.SetAccessRule($accessRule)
$accessRule2 = New-Object System.Security.AccessControl.FileSystemAccessRule("IUSR","ReadAndExecute","ContainerInherit,ObjectInherit","None","Allow")
$acl.SetAccessRule($accessRule2)
Set-Acl $IISPath $acl

# 10. Start App Pool và Website
Write-Host "▶️ Starting IIS App Pool and Website..." -ForegroundColor Yellow
Start-WebAppPool -Name $AppPoolName
Start-Website -Name $SiteName

# 11. Test deployment
Start-Sleep -Seconds 10
Write-Host "🧪 Testing deployment..." -ForegroundColor Yellow

try {
    $response = Invoke-WebRequest -Uri "http://localhost:$Port" -UseBasicParsing -TimeoutSec 30
    if ($response.StatusCode -eq 200) {
        Write-Host "✅ Website is responding correctly!" -ForegroundColor Green
    } else {
        Write-Warning "Website returned status code: $($response.StatusCode)"
    }
} catch {
    Write-Warning "Could not test website: $($_.Exception.Message)"
    Write-Host "Check IIS logs at: $logsPath" -ForegroundColor Yellow
}

# 12. Hiển thị thông tin
Write-Host ""
Write-Host "🎉 DEPLOY COMPLETED!" -ForegroundColor Green
Write-Host "===================" -ForegroundColor Green
Write-Host "Website URL: http://localhost:$Port" -ForegroundColor Cyan
Write-Host "Physical Path: $IISPath" -ForegroundColor Cyan
Write-Host "App Pool: $AppPoolName" -ForegroundColor Cyan
Write-Host "Logs Path: $logsPath" -ForegroundColor Cyan
Write-Host ""
Write-Host "📊 Memory Monitoring Commands:" -ForegroundColor Yellow
Write-Host "Get-Counter '\Process(w3wp*)\Working Set - Private'" -ForegroundColor Gray
Write-Host "Get-Counter '\Process(w3wp*)\Private Bytes'" -ForegroundColor Gray
Write-Host ""
Write-Host "🔧 Useful Commands:" -ForegroundColor Yellow
Write-Host "Restart-WebAppPool -Name '$AppPoolName'" -ForegroundColor Gray
Write-Host "Get-WebAppPool '$AppPoolName' | Select-Object state" -ForegroundColor Gray
Write-Host "Get-Content '$logsPath\stdout*.log' -Wait" -ForegroundColor Gray

Write-Host ""
Write-Host "⚠️ IMPORTANT: Monitor memory usage closely after deployment!" -ForegroundColor Red
Write-Host "The app pool will auto-restart if memory exceeds 512MB" -ForegroundColor Red
