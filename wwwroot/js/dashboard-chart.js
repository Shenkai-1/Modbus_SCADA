// Dashboard Chart JavaScript
let mainChart, deviceChart, voltageChart, powerChart;
let realTimeInterval;
let isRealTime = false;

// Khởi tạo biểu đồ chính
function initializeMainChart() {
    const ctx = document.getElementById('mainChart').getContext('2d');
    
    mainChart = new Chart(ctx, {
        type: 'line',
        data: {
            labels: [],
            datasets: [
                {
                    label: 'Điện áp (V)',
                    data: [],
                    borderColor: 'rgb(75, 192, 192)',
                    backgroundColor: 'rgba(75, 192, 192, 0.2)',
                    tension: 0.1
                },
                {
                    label: 'Dòng điện (A)',
                    data: [],
                    borderColor: 'rgb(255, 99, 132)',
                    backgroundColor: 'rgba(255, 99, 132, 0.2)',
                    tension: 0.1
                },
                {
                    label: 'Công suất (kW)',
                    data: [],
                    borderColor: 'rgb(255, 205, 86)',
                    backgroundColor: 'rgba(255, 205, 86, 0.2)',
                    tension: 0.1
                }
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                title: {
                    display: true,
                    text: 'Dữ liệu tổng hợp'
                }
            },
            scales: {
                y: {
                    beginAtZero: true
                }
            }
        }
    });
}

// Khởi tạo biểu đồ thiết bị
function initializeDeviceChart() {
    const ctx = document.getElementById('deviceChart').getContext('2d');
    
    deviceChart = new Chart(ctx, {
        type: 'doughnut',
        data: {
            labels: ['Thiết bị 1', 'Thiết bị 2', 'Thiết bị 3'],
            datasets: [{
                data: [30, 25, 45],
                backgroundColor: [
                    'rgb(255, 99, 132)',
                    'rgb(54, 162, 235)',
                    'rgb(255, 205, 86)'
                ]
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                title: {
                    display: true,
                    text: 'Phân bố thiết bị'
                }
            }
        }
    });
}

// Khởi tạo biểu đồ điện áp
function initializeVoltageChart() {
    const ctx = document.getElementById('voltageChart').getContext('2d');
    
    voltageChart = new Chart(ctx, {
        type: 'line',
        data: {
            labels: [],
            datasets: [{
                label: 'Điện áp (V)',
                data: [],
                borderColor: 'rgb(75, 192, 192)',
                backgroundColor: 'rgba(75, 192, 192, 0.2)',
                tension: 0.1
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                title: {
                    display: true,
                    text: 'Điện áp theo thời gian'
                }
            }
        }
    });
}

// Khởi tạo biểu đồ công suất
function initializePowerChart() {
    const ctx = document.getElementById('powerChart').getContext('2d');
    
    powerChart = new Chart(ctx, {
        type: 'line',
        data: {
            labels: [],
            datasets: [{
                label: 'Công suất (kW)',
                data: [],
                borderColor: 'rgb(255, 205, 86)',
                backgroundColor: 'rgba(255, 205, 86, 0.2)',
                tension: 0.1
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                title: {
                    display: true,
                    text: 'Công suất theo thời gian'
                }
            }
        }
    });
}

// Cập nhật thống kê
function updateStatistics(data) {
    document.getElementById('totalDevices').textContent = data.totalDevices || 0;
    document.getElementById('activeDevices').textContent = data.activeDevices || 0;
    document.getElementById('totalReadings').textContent = data.totalReadings || 0;
    document.getElementById('alarmCount').textContent = data.alarmCount || 0;
}

// Cập nhật bảng dữ liệu
function updateDeviceTable(devices) {
    const tbody = document.querySelector('#deviceTable tbody');
    tbody.innerHTML = '';
    
    devices.forEach(device => {
        const row = document.createElement('tr');
        row.innerHTML = `
            <td>${device.name || `Thiết bị ${device.id}`}</td>
            <td>${device.voltage ? device.voltage.toFixed(2) : '--'}</td>
            <td>${device.current ? device.current.toFixed(2) : '--'}</td>
            <td>${device.power ? device.power.toFixed(2) : '--'}</td>
            <td>${device.frequency ? device.frequency.toFixed(2) : '--'}</td>
            <td>${device.powerFactor ? device.powerFactor.toFixed(2) : '--'}</td>
            <td>${device.timestamp ? new Date(device.timestamp).toLocaleString() : '--'}</td>
            <td>
                <span class="badge badge-${device.status === 'online' ? 'success' : 'danger'}">
                    ${device.status === 'online' ? 'Online' : 'Offline'}
                </span>
            </td>
        `;
        tbody.appendChild(row);
    });
}

// Thêm dữ liệu vào biểu đồ
function addDataToCharts(data) {
    const now = new Date();
    const timeString = now.toLocaleTimeString();
    
    // Giới hạn số điểm dữ liệu
    const maxPoints = 20;
    
    // Cập nhật biểu đồ chính
    if (mainChart.data.labels.length > maxPoints) {
        mainChart.data.labels.shift();
        mainChart.data.datasets.forEach(dataset => {
            dataset.data.shift();
        });
    }
    
    mainChart.data.labels.push(timeString);
    if (data.voltage !== undefined) mainChart.data.datasets[0].data.push(data.voltage);
    if (data.current !== undefined) mainChart.data.datasets[1].data.push(data.current);
    if (data.power !== undefined) mainChart.data.datasets[2].data.push(data.power);
    
    // Cập nhật biểu đồ điện áp
    if (voltageChart.data.labels.length > maxPoints) {
        voltageChart.data.labels.shift();
        voltageChart.data.datasets[0].data.shift();
    }
    voltageChart.data.labels.push(timeString);
    if (data.voltage !== undefined) voltageChart.data.datasets[0].data.push(data.voltage);
    
    // Cập nhật biểu đồ công suất
    if (powerChart.data.labels.length > maxPoints) {
        powerChart.data.labels.shift();
        powerChart.data.datasets[0].data.shift();
    }
    powerChart.data.labels.push(timeString);
    if (data.power !== undefined) powerChart.data.datasets[0].data.push(data.power);
    
    // Cập nhật biểu đồ
    mainChart.update('none');
    voltageChart.update('none');
    powerChart.update('none');
}

// Mô phỏng dữ liệu real-time
function simulateRealTimeData() {
    const data = {
        voltage: 220 + Math.random() * 20 - 10,
        current: 10 + Math.random() * 5 - 2.5,
        power: 2 + Math.random() * 1 - 0.5,
        frequency: 50 + Math.random() * 0.2 - 0.1
    };
    
    addDataToCharts(data);
}

// Bắt đầu real-time
function startRealTime() {
    if (isRealTime) return;
    
    isRealTime = true;
    document.getElementById('startRealTime').disabled = true;
    document.getElementById('stopRealTime').disabled = false;
    
    realTimeInterval = setInterval(() => {
        simulateRealTimeData();
    }, 2000);
    
    console.log('Bắt đầu real-time');
}

// Dừng real-time
function stopRealTime() {
    if (!isRealTime) return;
    
    isRealTime = false;
    document.getElementById('startRealTime').disabled = false;
    document.getElementById('stopRealTime').disabled = true;
    
    if (realTimeInterval) {
        clearInterval(realTimeInterval);
        realTimeInterval = null;
    }
    
    console.log('Dừng real-time');
}

// Làm mới tất cả dữ liệu
async function refreshAllData() {
    try {
        // Làm mới thống kê
        const statsResponse = await fetch('/api/devicechart/dashboard/statistics');
        if (statsResponse.ok) {
            const stats = await statsResponse.json();
            updateStatistics(stats);
        }
        
        // Làm mới dữ liệu thiết bị
        const devicesResponse = await fetch('/api/devicechart/devices');
        if (devicesResponse.ok) {
            const devices = await devicesResponse.json();
            updateDeviceTable(devices);
        }
        
        console.log('Đã làm mới dữ liệu');
    } catch (error) {
        console.error('Lỗi làm mới dữ liệu:', error);
    }
}

// Tải dữ liệu ban đầu
async function loadInitialData() {
    try {
        // Tải thống kê
        const statsResponse = await fetch('/api/devicechart/dashboard/statistics');
        if (statsResponse.ok) {
            const stats = await statsResponse.json();
            updateStatistics(stats);
        }
        
        // Tải danh sách thiết bị
        const devicesResponse = await fetch('/api/devicechart/devices');
        if (devicesResponse.ok) {
            const devices = await devicesResponse.json();
            updateDeviceTable(devices);
        }
        
        // Cập nhật biểu đồ thiết bị
        if (devicesResponse.ok) {
            const devices = await devicesResponse.json();
            updateDeviceChart(devices);
        }
        
    } catch (error) {
        console.error('Lỗi tải dữ liệu ban đầu:', error);
    }
}

// Cập nhật biểu đồ thiết bị
function updateDeviceChart(devices) {
    if (!deviceChart) return;
    
    const labels = devices.map(d => d.name || `Thiết bị ${d.id}`);
    const data = devices.map(d => d.power || 0);
    
    deviceChart.data.labels = labels;
    deviceChart.data.datasets[0].data = data;
    deviceChart.update();
}

// Khởi tạo trang
document.addEventListener('DOMContentLoaded', function() {
    // Khởi tạo các biểu đồ
    initializeMainChart();
    initializeDeviceChart();
    initializeVoltageChart();
    initializePowerChart();
    
    // Gắn sự kiện cho các nút
    document.getElementById('refreshAll').addEventListener('click', refreshAllData);
    document.getElementById('startRealTime').addEventListener('click', startRealTime);
    document.getElementById('stopRealTime').addEventListener('click', stopRealTime);
    
    // Tải dữ liệu ban đầu
    loadInitialData();
    
    console.log('Dashboard đã sẵn sàng');
}); 